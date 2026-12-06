import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

/** Resposta mínima da identificação por código, sem dado pessoal (RF-06; DT-47). */
export interface CodigoIdentificado {
  cidadaoId: string;
  codigo: string;
}

@Injectable({ providedIn: 'root' })
export class OperacaoService {
  private readonly http = inject(HttpClient);

  identificar(codigo: string): Observable<CodigoIdentificado> {
    return this.http.post<CodigoIdentificado>(
      `${API_BASE}/operacao/codigos/${encodeURIComponent(codigo.trim())}/identificar`,
      {},
    );
  }
}
