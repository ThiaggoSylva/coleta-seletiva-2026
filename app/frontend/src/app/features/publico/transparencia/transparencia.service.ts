import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

export interface OrganizacaoPublica {
  id: string;
  nome: string;
  tipo: string;
  verificada: boolean;
  transparenciaDeImpacto: boolean;
}

export interface ItemDeImpacto {
  tipoResiduoId: string;
  tipoNome: string;
  unidade: string;
  quantidade: number;
  fator: number;
  impacto: number;
  fonte: string;
  versao: number;
}

export interface TotalDeImpacto {
  unidade: string;
  impacto: number;
}

export interface RelatorioDeImpacto {
  de: string;
  ate: string;
  itens: ItemDeImpacto[];
  totais: TotalDeImpacto[];
  tiposSemFator: string[];
  aviso: string;
}

export interface TransparenciaDaOrganizacao {
  organizacaoId: string;
  nome: string;
  verificada: boolean;
  impacto: RelatorioDeImpacto;
}

@Injectable({ providedIn: 'root' })
export class TransparenciaService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/publico/organizacoes`;

  listarOrganizacoes(): Observable<OrganizacaoPublica[]> {
    return this.http.get<OrganizacaoPublica[]>(this.base);
  }

  obter(organizacaoId: string, de: string, ate: string): Observable<TransparenciaDaOrganizacao> {
    const parametros = new HttpParams().set('de', de).set('ate', ate);

    return this.http.get<TransparenciaDaOrganizacao>(
      `${this.base}/${organizacaoId}/transparencia`,
      {
        params: parametros,
      },
    );
  }
}
