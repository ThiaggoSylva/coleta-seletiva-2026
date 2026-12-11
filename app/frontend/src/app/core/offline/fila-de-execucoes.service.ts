import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, from, switchMap } from 'rxjs';
import { API_BASE } from '../configuracao-api';
import { ArmazenamentoLocalCifrado } from './armazenamento-local.service';
import { RotaOfflineService } from './rota-offline.service';

const CHAVE_DA_FILA = 'fila-de-execucoes';

export type SituacaoDaExecucao = 'pendente' | 'conflito' | 'erro';

export interface QuantidadePorTipo {
  tipoResiduoId: string;
  quantidade: number;
}

export interface ExecucaoOffline {
  chaveSincronizacao: string;
  rotaId: string;
  versaoDaRota: string;
  solicitacaoDeRetiradaId: string;
  quantidades: QuantidadePorTipo[];
  instanteLocal: string;
  situacao: SituacaoDaExecucao;
  motivo: string | null;
}

export interface EntradaDeExecucao {
  solicitacaoDeRetiradaId: string;
  quantidades: QuantidadePorTipo[];
  /** Reaproveitada entre tentativas da mesma operação (RN-07; DT-29). */
  chaveSincronizacao?: string;
}

export type ResultadoDoRegistro =
  | { situacao: 'pendente'; execucao: ExecucaoOffline }
  | { situacao: 'fora-da-rota' }
  | { situacao: 'sem-rota' };

export interface ResultadoDaSincronizacao {
  chaveSincronizacao: string;
  situacao: string;
  motivo: string | null;
}

export interface RespostaDaSincronizacao {
  resultados: ResultadoDaSincronizacao[];
}

/**
 * Fila local de execuções registradas sem conexão. Cada execução nasce com a
 * chave de sincronização antes da gravação, e a retirada precisa pertencer à
 * rota baixada (RF-15; RN-07; CA-06; DT-29). O envio em lote devolve o
 * resultado por item e mantém conflitos no dispositivo (RF-16; RN-08).
 */
@Injectable({ providedIn: 'root' })
export class FilaDeExecucoesService {
  private readonly http = inject(HttpClient);
  private readonly armazenamento = inject(ArmazenamentoLocalCifrado);
  private readonly rotaOffline = inject(RotaOfflineService);
  private readonly fila = signal<ExecucaoOffline[]>([]);

  readonly execucoes = this.fila.asReadonly();
  readonly pendentes = computed(
    () => this.fila().filter((execucao) => execucao.situacao === 'pendente').length,
  );
  readonly conflitos = computed(
    () => this.fila().filter((execucao) => execucao.situacao === 'conflito').length,
  );

  async carregar(): Promise<void> {
    const salvas = await this.armazenamento.obterDado<ExecucaoOffline[]>(CHAVE_DA_FILA);
    this.fila.set(salvas ?? []);
  }

  async registrarExecucao(entrada: EntradaDeExecucao): Promise<ResultadoDoRegistro> {
    const rota = await this.rotaOffline.obterRotaBaixada();
    if (rota === null) {
      return { situacao: 'sem-rota' };
    }

    const item = rota.itens.find(
      (candidato) => candidato.solicitacaoDeRetiradaId === entrada.solicitacaoDeRetiradaId,
    );
    if (item === undefined || !item.ativa) {
      return { situacao: 'fora-da-rota' };
    }

    const execucao: ExecucaoOffline = {
      chaveSincronizacao: entrada.chaveSincronizacao ?? crypto.randomUUID(),
      rotaId: rota.id,
      versaoDaRota: rota.versao,
      solicitacaoDeRetiradaId: entrada.solicitacaoDeRetiradaId,
      quantidades: entrada.quantidades,
      instanteLocal: new Date().toISOString(),
      situacao: 'pendente',
      motivo: null,
    };

    await this.carregar();
    const semRepeticao = this.fila().filter(
      (salva) => salva.chaveSincronizacao !== execucao.chaveSincronizacao,
    );
    const atualizada = [...semRepeticao, execucao];

    await this.armazenamento.salvarDado(CHAVE_DA_FILA, atualizada);
    this.fila.set(atualizada);

    return { situacao: 'pendente', execucao };
  }

  /** Envia a fila em lote; itens aplicados saem, conflitos e erros ficam. */
  sincronizar(): Observable<RespostaDaSincronizacao> {
    const envio = this.fila().map((execucao) => ({
      chaveSincronizacao: execucao.chaveSincronizacao,
      rotaId: execucao.rotaId,
      versaoDaRota: execucao.versaoDaRota,
      solicitacaoDeRetiradaId: execucao.solicitacaoDeRetiradaId,
      quantidades: execucao.quantidades,
      instanteLocal: execucao.instanteLocal,
    }));

    return this.http
      .post<RespostaDaSincronizacao>(`${API_BASE}/coletor/sincronizacoes`, {
        execucoes: envio,
      })
      .pipe(switchMap((resposta) => from(this.aplicarResultados(resposta).then(() => resposta))));
  }

  private async aplicarResultados(resposta: RespostaDaSincronizacao): Promise<void> {
    const porChave = new Map(
      resposta.resultados.map((resultado) => [
        resultado.chaveSincronizacao.toLowerCase(),
        resultado,
      ]),
    );

    const restantes: ExecucaoOffline[] = [];
    for (const execucao of this.fila()) {
      const resultado = porChave.get(execucao.chaveSincronizacao.toLowerCase());

      if (resultado === undefined) {
        restantes.push(execucao);
        continue;
      }

      if (resultado.situacao === 'aplicado') {
        continue;
      }

      restantes.push({
        ...execucao,
        situacao: resultado.situacao === 'conflito' ? 'conflito' : 'erro',
        motivo: resultado.motivo,
      });
    }

    await this.armazenamento.salvarDado(CHAVE_DA_FILA, restantes);
    this.fila.set(restantes);
  }
}
