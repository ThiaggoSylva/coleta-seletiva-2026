import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import qrcode from 'qrcode-generator';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { formatarDataHora } from '../../../core/retiradas/retiradas.models';
import { CodigoDoCidadao, CodigoDoCidadaoService } from './pontos-do-cidadao.service';

/**
 * Código pessoal de identificação no recebimento em ponto (RF-06; DT-47).
 * O QR é renderizado no cliente a partir do código; ele não autentica e não abre dados.
 */
@Component({
  selector: 'app-codigo-do-cidadao',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-2xl px-6 py-10">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold">Meu código</h1>
          <p class="mt-1 text-sm text-slate-600">
            Mostre este código no ponto de coleta para receber seus pontos.
          </p>
        </div>
        <a routerLink="/cidadao/pontos" class="font-medium text-emerald-700 underline">
          Meus pontos
        </a>
      </div>

      @if (mensagem() !== null) {
        <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
          {{ mensagem() }}
        </p>
      }

      @if (erroDeAcao() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erroDeAcao() }}
        </p>
      }

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando código…</p>
      } @else if (erroDeCarga() !== null) {
        <p class="mt-6 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erroDeCarga() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar()">
            Tentar novamente
          </button>
        </p>
      } @else if (codigo(); as codigo) {
        <div class="cartao mt-6 text-center">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">
            Seu código pessoal
          </p>
          <p class="mt-2 font-mono text-3xl font-semibold tracking-[0.2em] text-emerald-900">
            {{ codigo.codigo }}
          </p>
          <p class="mt-1 text-xs text-slate-500">
            Gerado em {{ formatarDataHora(codigo.geradoEmUtc) }}
          </p>

          <div
            class="mx-auto mt-4 grid w-56 gap-0 border border-slate-200 bg-white p-2"
            role="img"
            [attr.aria-label]="'QR do código ' + codigo.codigo"
            [style.grid-template-columns]="'repeat(' + matriz().length + ', minmax(0, 1fr))'"
          >
            @for (linha of matriz(); track $index) {
              @for (celula of linha; track $index) {
                <span
                  class="aspect-square"
                  [class.bg-slate-900]="celula"
                  [class.bg-white]="!celula"
                  aria-hidden="true"
                ></span>
              }
            }
          </div>

          <p class="mt-4 text-sm text-slate-600">
            O código identifica você no recebimento e não autentica sua conta. Ele não dá acesso ao
            seu nome, e-mail ou telefone.
          </p>

          <div class="mt-4 flex flex-wrap justify-center gap-3">
            @if (confirmando()) {
              <button
                type="button"
                class="botao-primario"
                [disabled]="regenerando()"
                (click)="regenerar()"
              >
                {{ regenerando() ? 'Gerando…' : 'Confirmar novo código' }}
              </button>
              <button type="button" class="botao-secundario" (click)="cancelar()">Cancelar</button>
            } @else {
              <button type="button" class="botao-secundario" (click)="confirmar()">
                Gerar novo código
              </button>
            }
          </div>

          @if (confirmando()) {
            <p class="mt-3 text-sm text-amber-800" role="alert">
              O código atual deixa de funcionar imediatamente.
            </p>
          }
        </div>
      }
    </section>
  `,
})
export class CodigoDoCidadaoPage implements OnInit {
  private readonly servico = inject(CodigoDoCidadaoService);

  protected readonly codigo = signal<CodigoDoCidadao | null>(null);
  protected readonly carregando = signal(true);
  protected readonly erroDeCarga = signal<string | null>(null);
  protected readonly erroDeAcao = signal<string | null>(null);
  protected readonly mensagem = signal<string | null>(null);
  protected readonly confirmando = signal(false);
  protected readonly regenerando = signal(false);

  protected readonly formatarDataHora = formatarDataHora;

  protected readonly matriz = computed(() => {
    const atual = this.codigo();
    if (atual === null) {
      return [] as boolean[][];
    }

    return gerarMatriz(atual.codigo);
  });

  ngOnInit(): void {
    this.carregar();
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erroDeCarga.set(null);

    this.servico.obter().subscribe({
      next: (codigo) => {
        this.codigo.set(codigo);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erroDeCarga.set(mensagemDeErro(erro));
      },
    });
  }

  protected confirmar(): void {
    this.erroDeAcao.set(null);
    this.mensagem.set(null);
    this.confirmando.set(true);
  }

  protected cancelar(): void {
    this.confirmando.set(false);
  }

  protected regenerar(): void {
    this.erroDeAcao.set(null);
    this.mensagem.set(null);
    this.regenerando.set(true);

    this.servico.regenerar().subscribe({
      next: (codigo) => {
        this.regenerando.set(false);
        this.confirmando.set(false);
        this.codigo.set(codigo);
        this.mensagem.set('Novo código gerado. O anterior não funciona mais.');
      },
      error: (erro: unknown) => {
        this.regenerando.set(false);
        this.confirmando.set(false);
        this.erroDeAcao.set(mensagemDeErro(erro));
      },
    });
  }
}

function gerarMatriz(codigo: string): boolean[][] {
  const qr = qrcode(0, 'M');
  qr.addData(codigo);
  qr.make();

  const total = qr.getModuleCount();

  return Array.from({ length: total }, (_, linha) =>
    Array.from({ length: total }, (_, coluna) => qr.isDark(linha, coluna)),
  );
}
