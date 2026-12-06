import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { AuthService } from '../../../core/auth/auth.service';
import { FotoDePonto, FotosDoPontoService } from './fotos-ponto.service';

@Component({
  selector: 'app-fotos-do-ponto',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold">Fotos do ponto</h1>
          <p class="mt-1 text-sm text-slate-600">
            Envie, aprove, rejeite ou remova as fotos que serão exibidas publicamente.
          </p>
        </div>
        <a routerLink="/organizacao/pontos" class="font-medium text-emerald-700 underline">
          Voltar para os pontos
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

      <div class="cartao mt-6">
        <h2 class="text-lg font-semibold">Enviar foto</h2>
        <p class="mt-1 text-sm text-slate-600">
          Formatos JPEG e PNG. A foto entra como pendente e só aparece no público após aprovação.
        </p>

        <div class="mt-4 flex flex-wrap items-center gap-3">
          <input
            #arquivo
            type="file"
            accept="image/jpeg,image/png"
            class="hidden"
            (change)="selecionarArquivo($event)"
          />
          <button
            type="button"
            class="botao-secundario"
            (click)="abrirSeletor(arquivo)"
            [disabled]="enviando()"
          >
            {{ enviando() ? 'Enviando…' : 'Escolher arquivo' }}
          </button>
          @if (arquivoSelecionado() !== null) {
            <span class="text-sm text-slate-700">{{ arquivoSelecionado() }}</span>
          }
        </div>
      </div>

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando fotos…</p>
      } @else if (erroDeCarga() !== null) {
        <p class="mt-6 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erroDeCarga() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar()">
            Tentar novamente
          </button>
        </p>
      } @else if (fotos().length === 0) {
        <p class="mt-6 rounded-md bg-white p-4 text-slate-600">
          Nenhuma foto enviada ainda.
        </p>
      } @else {
        <div class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (foto of fotos(); track foto.id) {
            <article class="rounded-md bg-white p-4 shadow-sm">
              <div class="flex items-center justify-between gap-2">
                <span
                  class="rounded-full px-2 py-0.5 text-xs font-medium"
                  [class]="classeEstado(foto.estado)"
                >
                  {{ foto.estado }}
                </span>
                <span class="text-xs text-slate-500">
                  {{ foto.largura }}×{{ foto.altura }}
                </span>
              </div>

              <p class="mt-2 text-xs text-slate-600">
                {{ (foto.tamanhoBytes / 1024).toFixed(0) }} KB · {{ foto.tipoConteudo }}
              </p>

              @if (foto.motivo !== null) {
                <p class="mt-2 text-xs text-slate-600">
                  Motivo: {{ foto.motivo }}
                </p>
              }

              @if (administrador() && foto.estado === 'Pendente') {
                <div class="mt-3 flex flex-wrap gap-2">
                  <button
                    type="button"
                    class="rounded-md bg-emerald-700 px-3 py-1 text-xs font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
                    [disabled]="processandoId() === foto.id"
                    (click)="aprovar(foto)"
                  >
                    Aprovar
                  </button>
                  <button
                    type="button"
                    class="rounded-md border border-amber-400 px-3 py-1 text-xs font-medium text-amber-800 hover:bg-amber-50 disabled:opacity-60"
                    [disabled]="processandoId() === foto.id"
                    (click)="pedirMotivo('rejeitar', foto)"
                  >
                    Rejeitar
                  </button>
                </div>
              }

              @if (administrador() && foto.estado === 'Aprovada') {
                <div class="mt-3">
                  <button
                    type="button"
                    class="rounded-md border border-red-400 px-3 py-1 text-xs font-medium text-red-700 hover:bg-red-50 disabled:opacity-60"
                    [disabled]="processandoId() === foto.id"
                    (click)="pedirMotivo('remover', foto)"
                  >
                    Remover
                  </button>
                </div>
              }
            </article>
          }
        </div>
      }

      @if (modalMotivoAberto()) {
        <div
          class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div class="w-full max-w-md rounded-md bg-white p-5 shadow-lg">
            <h2 class="text-lg font-semibold">
              {{ acaoPendente() === 'rejeitar' ? 'Rejeitar foto' : 'Remover foto' }}
            </h2>
            <p class="mt-1 text-sm text-slate-600">Informe o motivo.</p>

            <label class="mt-4 block text-sm">
              <span class="font-medium text-slate-700">Motivo</span>
              <textarea
                class="mt-1 w-full rounded-md border border-slate-300 px-3 py-2"
                rows="3"
                [value]="motivoDigitado()"
                (input)="motivoDigitado.set(($any($event.target)).value)"
              ></textarea>
            </label>

            <div class="mt-4 flex flex-wrap justify-end gap-2">
              <button
                type="button"
                class="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100"
                (click)="fecharModal()"
              >
                Cancelar
              </button>
              <button
                type="button"
                class="rounded-md bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
                [disabled]="processandoId() !== null"
                (click)="confirmarMotivo()"
              >
                Confirmar
              </button>
            </div>
          </div>
        </div>
      }
    </section>
  `,
})
export class FotosDePontoPage implements OnInit {
  private readonly servico = inject(FotosDoPontoService);
  private readonly rota = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);

  protected readonly pontoId = signal<string | null>(null);
  protected readonly fotos = signal<FotoDePonto[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erroDeCarga = signal<string | null>(null);
  protected readonly erroDeAcao = signal<string | null>(null);
  protected readonly mensagem = signal<string | null>(null);
  protected readonly enviando = signal(false);
  protected readonly processandoId = signal<string | null>(null);
  protected readonly arquivoSelecionado = signal<string | null>(null);
  protected readonly arquivoAtual = signal<File | null>(null);

  protected readonly modalMotivoAberto = signal(false);
  protected readonly acaoPendente = signal<'rejeitar' | 'remover' | null>(null);
  protected readonly fotoPendente = signal<FotoDePonto | null>(null);
  protected readonly motivoDigitado = signal('');

  protected readonly administrador = () => this.auth.possuiPapel('Administrador');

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
    this.erroDeCarga.set(null);

    this.servico.listar(id).subscribe({
      next: (fotos) => {
        this.fotos.set(fotos);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erroDeCarga.set(mensagemDeErro(erro));
      },
    });
  }

  protected abrirSeletor(input: HTMLInputElement): void {
    input.click();
  }

  protected selecionarArquivo(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const arquivo = input.files?.[0] ?? null;

    if (arquivo === null) {
      return;
    }

    this.arquivoAtual.set(arquivo);
    this.arquivoSelecionado.set(arquivo.name);
    this.enviar();
    input.value = '';
  }

  protected enviar(): void {
    const id = this.pontoId();
    const arquivo = this.arquivoAtual();

    if (id === null || arquivo === null) {
      return;
    }

    this.erroDeAcao.set(null);
    this.mensagem.set(null);
    this.enviando.set(true);

    this.servico.enviar(id, arquivo).subscribe({
      next: () => {
        this.enviando.set(false);
        this.arquivoAtual.set(null);
        this.arquivoSelecionado.set(null);
        this.mensagem.set('Foto enviada.');
        this.carregar();
      },
      error: (erro: unknown) => {
        this.enviando.set(false);
        this.erroDeAcao.set(mensagemDeErro(erro));
      },
    });
  }

  protected aprovar(foto: FotoDePonto): void {
    const id = this.pontoId();
    if (id === null) {
      return;
    }

    this.erroDeAcao.set(null);
    this.mensagem.set(null);
    this.processandoId.set(foto.id);

    this.servico.aprovar(id, foto.id).subscribe({
      next: () => {
        this.processandoId.set(null);
        this.mensagem.set('Foto aprovada.');
        this.carregar();
      },
      error: (erro: unknown) => {
        this.processandoId.set(null);
        this.erroDeAcao.set(mensagemDeErro(erro));
      },
    });
  }

  protected pedirMotivo(acao: 'rejeitar' | 'remover', foto: FotoDePonto): void {
    this.acaoPendente.set(acao);
    this.fotoPendente.set(foto);
    this.motivoDigitado.set('');
    this.modalMotivoAberto.set(true);
  }

  protected fecharModal(): void {
    this.modalMotivoAberto.set(false);
    this.acaoPendente.set(null);
    this.fotoPendente.set(null);
  }

  protected confirmarMotivo(): void {
    const id = this.pontoId();
    const foto = this.fotoPendente();
    const acao = this.acaoPendente();
    const motivo = this.motivoDigitado().trim();

    if (id === null || foto === null || acao === null || motivo.length === 0) {
      return;
    }

    this.erroDeAcao.set(null);
    this.mensagem.set(null);
    this.processandoId.set(foto.id);

    const requisicao =
      acao === 'rejeitar'
        ? this.servico.rejeitar(id, foto.id, motivo)
        : this.servico.remover(id, foto.id, motivo);

    requisicao.subscribe({
      next: () => {
        this.processandoId.set(null);
        this.fecharModal();
        this.mensagem.set(acao === 'rejeitar' ? 'Foto rejeitada.' : 'Foto removida.');
        this.carregar();
      },
      error: (erro: unknown) => {
        this.processandoId.set(null);
        this.erroDeAcao.set(mensagemDeErro(erro));
      },
    });
  }

  protected classeEstado(estado: string): string {
    switch (estado) {
      case 'Aprovada':
        return 'bg-emerald-100 text-emerald-900';
      case 'Rejeitada':
        return 'bg-red-100 text-red-800';
      case 'Removida':
        return 'bg-slate-200 text-slate-700';
      default:
        return 'bg-amber-100 text-amber-900';
    }
  }
}

// Aliases for naming variations
export { FotosDePontoPage as FotosDoPontoPage };
export { FotosDePontoPage as FotosPontoPage };
export { FotosDePontoPage as FotosPage };
