import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { TransparenciaDaOrganizacao, TransparenciaService } from './transparencia.service';

@Component({
  selector: 'app-transparencia-detalhe',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-4xl px-6 py-10">
      <a routerLink="/transparencia" class="text-sm font-medium text-emerald-800 underline">
        Voltar para organizações
      </a>

      @if (erro() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">{{ erro() }}</p>
      }

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando estimativa…</p>
      } @else if (dados() !== null) {
        <div class="mt-6 rounded-md bg-white p-5 shadow-sm">
          <div class="flex flex-wrap items-center gap-2">
            <h1 class="text-2xl font-semibold">{{ dados()!.nome }}</h1>
            @if (dados()!.verificada) {
              <span
                class="rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-semibold text-emerald-900"
              >
                Verificada
              </span>
            }
          </div>

          <p class="mt-1 text-sm text-slate-600">
            Período: {{ dados()!.impacto.de }} a {{ dados()!.impacto.ate }}.
          </p>

          <p class="mt-3 rounded-md bg-amber-50 p-3 text-xs text-amber-900">
            {{ dados()!.impacto.aviso }}
          </p>

          <div class="mt-5 grid gap-3 sm:grid-cols-2">
            @for (total of dados()!.impacto.totais; track total.unidade) {
              <div class="rounded-md border border-slate-200 p-4">
                <span class="block text-xs uppercase tracking-wide text-slate-500">Estimativa</span>
                <span class="mt-1 block text-2xl font-semibold">{{ total.impacto }}</span>
                <span class="block text-sm text-slate-600">{{ total.unidade }}</span>
              </div>
            } @empty {
              <p class="text-slate-600">Nenhum volume com fator no período.</p>
            }
          </div>

          @if (dados()!.impacto.itens.length > 0) {
            <table class="mt-6 min-w-full text-left text-sm">
              <thead class="border-b border-slate-200 text-slate-500">
                <tr>
                  <th class="py-2 font-medium">Tipo</th>
                  <th class="py-2 font-medium">Quantidade</th>
                  <th class="py-2 font-medium">Impacto</th>
                  <th class="py-2 font-medium">Fonte e versão</th>
                </tr>
              </thead>
              <tbody>
                @for (
                  item of dados()!.impacto.itens;
                  track item.tipoResiduoId + '-' + item.versao
                ) {
                  <tr class="border-b border-slate-100">
                    <td class="py-2">{{ item.tipoNome }}</td>
                    <td class="py-2">{{ item.quantidade }}</td>
                    <td class="py-2">{{ item.impacto }} {{ item.unidade }}</td>
                    <td class="py-2">{{ item.fonte }} (v{{ item.versao }})</td>
                  </tr>
                }
              </tbody>
            </table>
          }

          @if (dados()!.impacto.tiposSemFator.length > 0) {
            <p class="mt-4 text-xs text-slate-600">
              Sem estimativa por falta de fator:
              {{ dados()!.impacto.tiposSemFator.join(', ') }}.
            </p>
          }
        </div>
      }
    </section>
  `,
})
export class TransparenciaDetalhePage implements OnInit {
  private readonly servico = inject(TransparenciaService);
  private readonly rota = inject(ActivatedRoute);

  protected readonly dados = signal<TransparenciaDaOrganizacao | null>(null);
  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    const id = this.rota.snapshot.paramMap.get('id') ?? '';
    const ano = new Date().getFullYear();
    const de = `${ano}-01-01`;
    const ate = `${ano}-12-31`;

    this.servico.obter(id, de, ate).subscribe({
      next: (dados) => {
        this.dados.set(dados);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erro.set(mensagemDeErro(erro));
      },
    });
  }
}
