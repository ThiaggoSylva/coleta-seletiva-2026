import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/configuracao-api';

export interface FotoDePonto {
  id: string;
  pontoColetaId: string;
  estado: string;
  tipoConteudo: string;
  tamanhoBytes: number;
  largura: number;
  altura: number;
  criadoEmUtc: string;
  decididoEmUtc: string | null;
  motivo: string | null;
}

@Injectable({ providedIn: 'root' })
export class FotosDoPontoService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/pontos`;

  listar(pontoId: string): Observable<FotoDePonto[]> {
    return this.http.get<FotoDePonto[]>(`${this.base}/${pontoId}/fotos`);
  }

  enviar(pontoId: string, arquivo: File): Observable<FotoDePonto> {
    const form = new FormData();
    form.append('arquivo', arquivo, arquivo.name);
    return this.http.post<FotoDePonto>(`${this.base}/${pontoId}/fotos`, form);
  }

  aprovar(pontoId: string, fotoId: string): Observable<FotoDePonto> {
    return this.http.post<FotoDePonto>(`${this.base}/${pontoId}/fotos/${fotoId}/aprovar`, {});
  }

  rejeitar(pontoId: string, fotoId: string, motivo: string): Observable<FotoDePonto> {
    return this.http.post<FotoDePonto>(`${this.base}/${pontoId}/fotos/${fotoId}/rejeitar`, {
      motivo,
    });
  }

  remover(pontoId: string, fotoId: string, motivo: string): Observable<FotoDePonto> {
    return this.http.post<FotoDePonto>(`${this.base}/${pontoId}/fotos/${fotoId}/remover`, {
      motivo,
    });
  }

  listarPublicas(pontoId: string): Observable<FotoDePonto[]> {
    return this.http.get<FotoDePonto[]>(`${API_BASE}/publico/pontos/${pontoId}/fotos`);
  }

  urlPublica(pontoId: string, fotoId: string): string {
    return `${API_BASE}/publico/pontos/${pontoId}/fotos/${fotoId}`;
  }
}

// Aliases for naming variations
export { FotosDoPontoService as FotosDePontoService };
export { FotosDoPontoService as FotosPontoService };
