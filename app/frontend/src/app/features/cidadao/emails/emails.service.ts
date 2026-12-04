import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

export type TipoDeEmail =
  | 'RetiradaAgendada'
  | 'RetiradaReagendada'
  | 'RetiradaRecusada'
  | 'RetiradaColetada'
  | 'RetiradaNaoRealizada';

export interface PreferenciaDeEmail {
  tipo: TipoDeEmail;
  ativo: boolean;
}

export interface PreferenciasDeEmail {
  email: string;
  emailConfirmado: boolean;
  preferencias: PreferenciaDeEmail[];
}

/** Preferências de e-mail do cidadão (RF-03). */
@Injectable({ providedIn: 'root' })
export class EmailsService {
  private readonly http = inject(HttpClient);

  obterPreferencias(): Observable<PreferenciasDeEmail> {
    return this.http.get<PreferenciasDeEmail>(`${API_BASE}/emails/preferencias`);
  }

  salvarPreferencias(preferencias: PreferenciaDeEmail[]): Observable<PreferenciasDeEmail> {
    return this.http.put<PreferenciasDeEmail>(`${API_BASE}/emails/preferencias`, { preferencias });
  }

  reenviarConfirmacao(): Observable<void> {
    return this.http.post<void>(`${API_BASE}/emails/reenviar-confirmacao`, {});
  }

  confirmar(token: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/emails/confirmar`, { token });
  }

  descadastrar(token: string): Observable<void> {
    return this.http.get<void>(`${API_BASE}/emails/descadastrar`, {
      params: new HttpParams().set('token', token),
    });
  }
}
