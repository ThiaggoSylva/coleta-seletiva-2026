import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, from, map, of, switchMap } from 'rxjs';
import { API_BASE } from '../configuracao-api';
import { ArmazenamentoLocalCifrado } from './armazenamento-local.service';

export interface ItemDaRotaBaixada {
  solicitacaoDeRetiradaId: string;
  ordem: number;
  origemDaOrdem: string;
  ativa: boolean;
  nomeCidadao: string | null;
  telefoneCidadao: string | null;
  municipioNome: string;
  bairro: string;
  rua: string;
  numero: string;
}

export interface TipoDaRota {
  id: string;
  nome: string;
  unidade: string;
}

export interface RotaBaixada {
  id: string;
  data: string;
  periodo: string;
  coletorUsuarioId: string | null;
  estado: string;
  versao: string;
  itens: ItemDaRotaBaixada[];
  baixadaEm: string;
  /** Tipos de resíduo guardados junto da rota para executar sem rede. */
  tipos?: TipoDaRota[];
}

/**
 * Baixa a rota atribuída e a mantém cifrada no dispositivo para uso sem rede.
 * Os dados só existem localmente enquanto a sessão durar (RF-14; RNF-05; DT-27).
 */
@Injectable({ providedIn: 'root' })
export class RotaOfflineService {
  private readonly http = inject(HttpClient);
  private readonly armazenamento = inject(ArmazenamentoLocalCifrado);

  baixarRota(rotaId: string): Observable<RotaBaixada> {
    return this.http.get<Omit<RotaBaixada, 'baixadaEm'>>(`${API_BASE}/rotas/${rotaId}`).pipe(
      switchMap((rota) => {
        const baixada: RotaBaixada = { ...rota, baixadaEm: new Date().toISOString() };
        return from(this.armazenamento.salvarRota(baixada).then(() => baixada));
      }),
    );
  }

  /**
   * Baixa a rota atribuída ao coletor na data local e guarda os tipos de resíduo
   * para a execução continuar disponível sem rede (RF-14; RNF-05).
   */
  baixarRotaDoColetor(): Observable<RotaBaixada | null> {
    return this.http
      .get<Omit<RotaBaixada, 'baixadaEm' | 'tipos'>[]>(`${API_BASE}/coletor/rotas`)
      .pipe(
        switchMap((rotas) => {
          const rota = rotas.find((item) => item.estado !== 'Cancelada') ?? rotas[0];

          return rota === undefined
            ? of(null)
            : this.http.get<Omit<RotaBaixada, 'baixadaEm' | 'tipos'>>(
                `${API_BASE}/coletor/rotas/${rota.id}`,
              );
        }),
        switchMap((rota) =>
          rota === null
            ? of(null)
            : this.http
                .get<{ id: string; nome: string; unidade: string }[]>(`${API_BASE}/publico/tipos`)
                .pipe(
                  map((tipos): Omit<RotaBaixada, 'baixadaEm'> => ({
                    ...rota,
                    tipos: tipos.map((tipo) => ({
                      id: tipo.id,
                      nome: tipo.nome,
                      unidade: tipo.unidade,
                    })),
                  })),
                ),
        ),
        switchMap((rota) => {
          if (rota === null) {
            return of(null);
          }

          const baixada: RotaBaixada = { ...rota, baixadaEm: new Date().toISOString() };
          return from(this.armazenamento.salvarRota(baixada).then(() => baixada));
        }),
      );
  }

  obterRotaBaixada(): Promise<RotaBaixada | null> {
    return this.armazenamento.obterRota<RotaBaixada>();
  }

  limparDadosLocais(): Promise<void> {
    return this.armazenamento.limparTudo();
  }
}
