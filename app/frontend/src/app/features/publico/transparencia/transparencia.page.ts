import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { OrganizacaoPublica, TransparenciaService } from './transparencia.service';

@Component({
  selector: 'app-transparencia',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-4xl px-6 py-10">
      <h1 class="text-2xl font-semibold">Transparência e impacto</h1>
      <p class="mt-1 text-sm text-slate-600">
        Organizações verificadas aparecem primeiro. A estimativa de impacto só é exibida quando a
        organização autoriza, sempre com a fonte e a versão dos fatores.
      </p>

      @if (erro() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">{{ erro() }}</p>
      }

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando organizações…</p>
      } @else {
        <ul class="mt-6 space-y-3">
          @for (organizacao of organizacoes(); track organizacao.id) {
            <li class="rounded-md bg-white p-4 shadow-sm">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <span class="flex items-center gap-2 font-medium">
                  {{ organizacao.nome }}
                  @if (organizacao.verificada) {
                    <span
                      class="rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-semibold text-emerald-900"
                    >
                      Verificada
                    </span>
                  } @else {
                    <span class="rounded-full bg-slate-100 px-2 py-0.5 text-xs text-slate-600">
                      Não verificada
                    </span>
                  }
                </span>
                @if (organizacao.transparenciaDeImpacto) {
                  <a
                    [routerLink]="['/transparencia', organizacao.id]"
                    class="text-sm font-medium text-emerald-800 underline"
                  >
                    Ver estimativa
                  </a>
                }
              </div>
            </li>
          } @empty {
            <li class="rounded-md bg-white p-4 text-slate-600 shadow-sm">
              Nenhuma organização publicada.
            </li>
          }
        </ul>
      }
    </section>
  `,
})
export class TransparenciaPage implements OnInit {
  private readonly servico = inject(TransparenciaService);

  protected readonly organizacoes = signal<OrganizacaoPublica[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    this.servico.listarOrganizacoes().subscribe({
      next: (organizacoes) => {
        this.organizacoes.set(organizacoes);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erro.set(mensagemDeErro(erro));
      },
    });
  }
}
