import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

export type TipoLancamentoDePontos = 'Credito' | 'Correcao' | 'Pendencia';

export interface TipoDoResiduoDoExtrato {
  id: string;
  codigo: string;
  nome: string;
  unidade: string;
}

export interface LancamentoDoExtrato {
  id: string;
  tipo: TipoLancamentoDePontos;
  pontos: number;
  fator: number;
  ocorridoEmUtc: string;
  motivo: string | null;
  organizacaoId: string;
  registroVolumeId: string;
  quantidade: number | null;
  tipoResiduo: TipoDoResiduoDoExtrato | null;
}

export interface NivelDoCidadao {
  nome: string;
  pontosMinimos: number;
}

export interface ExtratoDePontos {
  itens: LancamentoDoExtrato[];
  pagina: number;
  tamanhoPagina: number;
  total: number;
  saldo: number;
  pontosAcumulados: number;
  nivel: NivelDoCidadao | null;
  proximoNivel: NivelDoCidadao | null;
  pontosParaProximoNivel: number | null;
}

export interface CodigoDoCidadao {
  codigo: string;
  geradoEmUtc: string;
}

@Injectable({ providedIn: 'root' })
export class PontosDoCidadaoService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/pontos`;

  obterExtrato(pagina: number, tamanhoPagina: number): Observable<ExtratoDePontos> {
    return this.http.get<ExtratoDePontos>(`${this.base}/extrato`, {
      params: new HttpParams().set('pagina', pagina).set('tamanhoPagina', tamanhoPagina),
    });
  }
}

@Injectable({ providedIn: 'root' })
export class CodigoDoCidadaoService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/cidadania/codigo`;

  obter(): Observable<CodigoDoCidadao> {
    return this.http.get<CodigoDoCidadao>(this.base);
  }

  regenerar(): Observable<CodigoDoCidadao> {
    return this.http.post<CodigoDoCidadao>(`${this.base}/regenerar`, {});
  }
}
