import { Component, OnDestroy, inject, signal } from '@angular/core';
import { FilaDeExecucoesService } from '../../../core/offline/fila-de-execucoes.service';
import { RotaBaixada, RotaOfflineService } from '../../../core/offline/rota-offline.service';

/**
 * Área do coletor com a rota baixada, o estado online/offline e o contador de
 * pendências (RF-14; RF-15; RNF-08; CA-11).
 */
@Component({
  selector: 'app-rota-do-coletor',
  template: `
    <section class="mx-auto max-w-3xl px-6 py-8">
      <header class="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 class="text-2xl font-semibold tracking-tight text-emerald-900">Rota do coletor</h1>
          @if (rota(); as carregada) {
            <p class="mt-1 text-sm text-slate-600">
              {{ carregada.data }} · {{ carregada.periodo }} · {{ carregada.itens.length }} paradas
            </p>
          }
        </div>

        <p
          role="status"
          aria-live="polite"
          class="etiqueta"
          [class]="online() ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-900'"
        >
          {{ online() ? 'Online' : 'Offline' }}
        </p>
      </header>

      <p class="mt-4 text-sm text-slate-700">
        Pendências de sincronização: <strong>{{ pendentes() }}</strong>
      </p>

      <button type="button" class="botao-secundario mt-4 min-h-11" (click)="atualizar()">
        Atualizar rota
      </button>

      @if (rota(); as carregada) {
        <ol class="mt-6 space-y-3">
          @for (item of carregada.itens; track item.solicitacaoDeRetiradaId) {
            <li class="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
              <p class="text-xs font-semibold uppercase tracking-wide text-emerald-800">
                Parada {{ item.ordem }}
              </p>
              <p class="mt-1 text-base font-semibold text-slate-900">
                {{ item.nomeCidadao ?? 'Cidadão sem nome' }}
              </p>
              <p class="text-sm text-slate-600">
                {{ item.rua }}, {{ item.numero }} · {{ item.bairro }} · {{ item.municipioNome }}
              </p>
              @if (item.telefoneCidadao) {
                <a
                  class="mt-2 inline-flex min-h-11 items-center text-sm font-medium text-emerald-800 underline"
                  [href]="'tel:' + item.telefoneCidadao"
                >
                  Ligar para {{ item.telefoneCidadao }}
                </a>
              }
            </li>
          }
        </ol>
      } @else {
        <p class="mt-6 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
          Nenhuma rota baixada neste dispositivo. Baixe a rota com conexão para usá-la na rua.
        </p>
      }
    </section>
  `,
})
export class RotaDoColetorPage implements OnDestroy {
  private readonly rotaOffline = inject(RotaOfflineService);
  private readonly fila = inject(FilaDeExecucoesService);

  protected readonly rota = signal<RotaBaixada | null>(null);
  protected readonly online = signal(true);
  protected readonly pendentes = this.fila.pendentes;

  private readonly aoFicarOnline = (): void => this.online.set(true);
  private readonly aoFicarOffline = (): void => this.online.set(false);

  constructor() {
    window.addEventListener('online', this.aoFicarOnline);
    window.addEventListener('offline', this.aoFicarOffline);
    void this.atualizar();
  }

  ngOnDestroy(): void {
    window.removeEventListener('online', this.aoFicarOnline);
    window.removeEventListener('offline', this.aoFicarOffline);
  }

  protected async atualizar(): Promise<void> {
    await this.fila.carregar();
    this.rota.set(await this.rotaOffline.obterRotaBaixada());
  }
}
