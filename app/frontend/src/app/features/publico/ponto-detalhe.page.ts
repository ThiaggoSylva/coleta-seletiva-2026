import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../core/erros/erro-api';
import { FotoDePonto, FotosDoPontoService } from '../organizacao/pontos/fotos-ponto.service';

@Component({
  selector: 'app-ponto-publico',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold">Fotos do ponto</h1>
          <p class="mt-1 text-sm text-slate-600">
            Imagens publicadas pela organização.
          </p>
        </div>
        <a routerLink="/pontos" class="font-medium text-emerald-700 underline">
          Voltar para a busca
        </a>
      </div>

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando fotos…</p>
      } @else if (erro() !== null) {
        <p class="mt-6 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erro() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar()">
            Tentar novamente
          </button>
        </p>
      } @else if (fotos().length === 0) {
        <p class="mt-6 rounded-md bg-white p-4 text-slate-600">
          Nenhuma foto disponível para este ponto.
        </p>
      } @else {
        <div class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (foto of fotos(); track foto.id) {
            <figure class="overflow-hidden rounded-md bg-white shadow-sm">
              <img
                [src]="servico.urlPublica(pontoId()!, foto.id)"
                [alt]="'Foto do ponto'"
                class="h-48 w-full object-cover"
                loading="lazy"
              />
            </figure>
          }
        </div>
      }
    </section>
  `,
})
export class PontoPublicoPage implements OnInit {
  private readonly rota = inject(ActivatedRoute);
  protected readonly servico = inject(FotosDoPontoService);

  protected readonly pontoId = signal<string | null>(null);
  protected readonly fotos = signal<FotoDePonto[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    const id = this.rota.snapshot.paramMap.get('id');
    this.pontoId.set(id);
    this.carregar();
  }

  protected carregar(): void {
    const id = this.pontoId();
    if (id === null) {
      return;
    }

    this.carregando.set(true);
    this.erro.set(null);

    this.servico.listarPublicas(id).subscribe({
      next: (fotos) => {
        this.fotos.set(fotos);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erro.set(mensagemDeErro(erro));
      },
    });
  }
}

export { PontoPublicoPage as PontoDetalhePage };
export { PontoPublicoPage as GaleriaDeFotosPublicaPage };
export { PontoPublicoPage as GaleriaFotosPage };
export { PontoPublicoPage as FotosPublicasPage };
