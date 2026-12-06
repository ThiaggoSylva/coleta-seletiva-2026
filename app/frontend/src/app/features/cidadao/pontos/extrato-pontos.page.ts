import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { formatarDataHora } from '../../../core/retiradas/retiradas.models';
import {
  ExtratoDePontos,
  PontosDoCidadaoService,
  TipoLancamentoDePontos,
} from './pontos-do-cidadao.service';

const TAMANHO_DA_PAGINA = 20;

const ROTULOS_DE_TIPO: Record<TipoLancamentoDePontos, string> = {
  Credito: 'Crédito',
  Correcao: 'Correção',
  Pendencia: 'Pendência',
};

@Component({
  selector: 'app-extrato-de-pontos',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold">Meus pontos</h1>
          <p class="mt-1 text-sm text-slate-600">
            Histórico de pontos de reconhecimento das suas entregas.
          </p>
        </div>
        <div class="flex flex-wrap gap-4 text-sm">
          <a routerLink="/cidadao/codigo" class="font-medium text-emerald-700 underline">
            Meu código
          </a>
          <a routerLink="/cidadao/retiradas" class="font-medium text-emerald-700 underline">
            Minhas retiradas
          </a>
        </div>
      </div>

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando pontos…</p>
      } @else if (erroDeCarga() !== null) {
        <p class="mt-6 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erroDeCarga() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar(1)">
            Tentar novamente
          </button>
        </p>
      } @else if (extrato(); as extrato) {
        <div class="mt-6 grid gap-3 sm:grid-cols-3">
          <div class="cartao">
            <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">Saldo</p>
            <p class="mt-1 text-2xl font-semibold">{{ extrato.saldo }}</p>
          </div>
          <div class="cartao">
            <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">Acumulado</p>
            <p class="mt-1 text-2xl font-semibold">{{ extrato.pontosAcumulados }}</p>
          </div>
          <div class="cartao">
            <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">Nível</p>
            <p class="mt-1 text-2xl font-semibold">{{ extrato.nivel?.nome ?? '—' }}</p>
            @if (extrato.proximoNivel !== null) {
              <p class="mt-1 text-xs text-slate-500">
                Faltam {{ extrato.pontosParaProximoNivel }} pontos para
                {{ extrato.proximoNivel.nome }}.
              </p>
            }
          </div>
        </div>

        @if (extrato.itens.length === 0) {
          <p class="mt-6 rounded-md bg-white p-4 text-slate-600">
            Nenhum lançamento de pontos ainda. Os pontos aparecem quando a organização registra uma
            retirada ou um recebimento em ponto com o seu código.
          </p>
        } @else {
          <div class="relative mt-6 overflow-x-auto rounded-md bg-white shadow-sm">
            <table class="min-w-full divide-y divide-slate-200">
              <caption class="sr-only">
                Lançamentos de pontos do cidadão
              </caption>
              <thead class="bg-slate-50">
                <tr>
                  <th
                    scope="col"
                    class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                  >
                    Data
                  </th>
                  <th
                    scope="col"
                    class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                  >
                    Tipo
                  </th>
                  <th
                    scope="col"
                    class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                  >
                    Resíduo
                  </th>
                  <th
                    scope="col"
                    class="px-4 py-3 text-right text-xs font-semibold uppercase text-slate-600"
                  >
                    Pontos
                  </th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                @for (lancamento of extrato.itens; track lancamento.id) {
                  <tr>
                    <td class="px-4 py-3 text-sm text-slate-700">
                      {{ formatarDataHora(lancamento.ocorridoEmUtc) }}
                    </td>
                    <td class="px-4 py-3 text-sm">
                      <span class="block">{{ rotuloDoTipo(lancamento.tipo) }}</span>
                      @if (lancamento.motivo !== null) {
                        <span class="block text-xs text-slate-500">{{ lancamento.motivo }}</span>
                      }
                      @if (lancamento.tipo === 'Pendencia') {
                        <span class="block text-xs text-amber-800">Não entra no saldo.</span>
                      }
                    </td>
                    <td class="px-4 py-3 text-sm text-slate-700">
                      @if (lancamento.tipoResiduo !== null) {
                        <span class="block">{{ lancamento.tipoResiduo.nome }}</span>
                        <span class="block text-xs text-slate-500">
                          {{ lancamento.quantidade }} {{ lancamento.tipoResiduo.unidade }} ×
                          {{ lancamento.fator }}
                        </span>
                      } @else {
                        —
                      }
                    </td>
                    <td class="px-4 py-3 text-right text-sm font-medium">
                      {{ lancamento.pontos > 0 ? '+' : '' }}{{ lancamento.pontos }}
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div
            class="mt-4 flex flex-wrap items-center justify-between gap-3 text-sm text-slate-600"
          >
            <span>
              {{ extrato.total }} lançamento(s) · página {{ extrato.pagina }} de
              {{ totalDePaginas() }}
            </span>
            <div class="flex gap-2">
              <button
                type="button"
                class="botao-secundario !px-3 !py-1.5"
                [disabled]="extrato.pagina <= 1"
                (click)="irPara(extrato.pagina - 1)"
              >
                Anterior
              </button>
              <button
                type="button"
                class="botao-secundario !px-3 !py-1.5"
                [disabled]="extrato.pagina >= totalDePaginas()"
                (click)="irPara(extrato.pagina + 1)"
              >
                Próxima
              </button>
            </div>
          </div>
        }
      }
    </section>
  `,
})
export class ExtratoDePontosPage implements OnInit {
  private readonly servico = inject(PontosDoCidadaoService);

  protected readonly extrato = signal<ExtratoDePontos | null>(null);
  protected readonly carregando = signal(true);
  protected readonly erroDeCarga = signal<string | null>(null);

  protected readonly formatarDataHora = formatarDataHora;

  protected readonly totalDePaginas = computed(() => {
    const atual = this.extrato();
    if (atual === null) {
      return 1;
    }

    return Math.max(1, Math.ceil(atual.total / atual.tamanhoPagina));
  });

  ngOnInit(): void {
    this.carregar(1);
  }

  protected rotuloDoTipo(tipo: TipoLancamentoDePontos): string {
    return ROTULOS_DE_TIPO[tipo] ?? tipo;
  }

  protected carregar(numeroDaPagina: number): void {
    this.carregando.set(true);
    this.erroDeCarga.set(null);

    this.servico.obterExtrato(numeroDaPagina, TAMANHO_DA_PAGINA).subscribe({
      next: (extrato) => {
        this.extrato.set(extrato);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erroDeCarga.set(mensagemDeErro(erro));
      },
    });
  }

  protected irPara(numeroDaPagina: number): void {
    if (numeroDaPagina < 1 || numeroDaPagina > this.totalDePaginas()) {
      return;
    }

    this.carregar(numeroDaPagina);
  }
}
