import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

export interface FatorDePontos {
  id: string;
  tipoResiduoId: string;
  tipoCodigo: string;
  tipoNome: string;
  unidade: string;
  fator: number;
  vigenteDe: string;
  vigenteAte: string | null;
}

export interface NovoFatorDePontos {
  tipoResiduoId: string;
  fator: number;
  vigenteDe: string;
}

@Injectable({ providedIn: 'root' })
export class FatoresDePontosService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/organizacao/fatores-pontos`;

  listar(): Observable<FatorDePontos[]> {
    return this.http.get<FatorDePontos[]>(this.base);
  }

  definir(fatores: NovoFatorDePontos[]): Observable<FatorDePontos[]> {
    return this.http.put<FatorDePontos[]>(this.base, { fatores });
  }
}
