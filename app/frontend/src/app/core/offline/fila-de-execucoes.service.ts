import { Injectable, computed, inject, signal } from '@angular/core';
import { ArmazenamentoLocalCifrado } from './armazenamento-local.service';
import { RotaOfflineService } from './rota-offline.service';

const CHAVE_DA_FILA = 'fila-de-execucoes';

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

/**
 * Fila local de execuções registradas sem conexão. Cada execução nasce com a
 * chave de sincronização antes da gravação, e a retirada precisa pertencer à
 * rota baixada (RF-15; RN-07; CA-06; DT-29).
 */
@Injectable({ providedIn: 'root' })
export class FilaDeExecucoesService {
  private readonly armazenamento = inject(ArmazenamentoLocalCifrado);
  private readonly rotaOffline = inject(RotaOfflineService);
  private readonly fila = signal<ExecucaoOffline[]>([]);

  readonly execucoes = this.fila.asReadonly();
  readonly pendentes = computed(() => this.fila().length);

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
}
