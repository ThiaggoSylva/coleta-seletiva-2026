import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../core/configuracao-api';

export type EstadoDeVerificacao = 'NaoVerificada' | 'EmAnalise' | 'Verificada' | 'Rejeitada';

export interface FatorDeImpacto {
  id: string;
  tipoResiduoId: string;
  tipoNome: string;
  tipoUnidade: string;
  valor: number;
  unidade: string;
  fonte: string;
  versao: number;
  vigenteDe: string;
  vigenteAte: string | null;
  criadoEmUtc: string;
}

export interface NovoFatorDeImpacto {
  tipoResiduoId: string;
  valor: number;
  unidade: string;
  fonte: string;
  versao: number;
  vigenteDe: string;
  vigenteAte: string | null;
}

export interface OrganizacaoParaVerificacao {
  organizacaoId: string;
  nome: string;
  tipo: string;
  estado: EstadoDeVerificacao;
  motivo: string | null;
  decididoEmUtc: string | null;
  criadoEmUtc: string;
  publicada: boolean;
  impactoPublico: boolean;
}

@Injectable({ providedIn: 'root' })
export class PlataformaService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/plataforma`;

  listarFatores(): Observable<FatorDeImpacto[]> {
    return this.http.get<FatorDeImpacto[]>(`${this.base}/fatores-impacto`);
  }

  criarFator(entrada: NovoFatorDeImpacto): Observable<FatorDeImpacto> {
    return this.http.post<FatorDeImpacto>(`${this.base}/fatores-impacto`, entrada);
  }

  listarOrganizacoes(): Observable<OrganizacaoParaVerificacao[]> {
    return this.http.get<OrganizacaoParaVerificacao[]>(`${this.base}/organizacoes`);
  }

  decidir(
    organizacaoId: string,
    estado: EstadoDeVerificacao,
    motivo: string | null,
  ): Observable<{ organizacaoId: string; estado: EstadoDeVerificacao; motivo: string | null }> {
    return this.http.post<{
      organizacaoId: string;
      estado: EstadoDeVerificacao;
      motivo: string | null;
    }>(`${this.base}/organizacoes/${organizacaoId}/verificacao`, { estado, motivo });
  }
}
