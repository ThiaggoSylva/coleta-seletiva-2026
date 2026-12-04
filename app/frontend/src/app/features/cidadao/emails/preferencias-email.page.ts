import { Component, OnInit, inject, signal } from '@angular/core';
import { EMPTY, catchError } from 'rxjs';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import {
  EmailsService,
  PreferenciaDeEmail,
  PreferenciasDeEmail,
  TipoDeEmail,
} from './emails.service';

const ROTULOS: ReadonlyArray<{ readonly tipo: TipoDeEmail; readonly rotulo: string }> = [
  { tipo: 'RetiradaAgendada', rotulo: 'Solicitação agendada' },
  { tipo: 'RetiradaReagendada', rotulo: 'Solicitação reagendada' },
  { tipo: 'RetiradaRecusada', rotulo: 'Solicitação recusada' },
  { tipo: 'RetiradaColetada', rotulo: 'Retirada coletada' },
  { tipo: 'RetiradaNaoRealizada', rotulo: 'Retirada não realizada' },
];

/**
 * Preferências de e-mail por evento de retirada (RF-03; RNF-01).
 * Nenhum dado de endereço ou telefone é exibido ou enviado.
 */
@Component({
  selector: 'app-preferencias-email',
  template: `
    <section class="mx-auto max-w-xl px-6 py-10">
      <h1 class="text-2xl font-semibold">Preferências de e-mail</h1>
      <p class="mt-1 text-sm text-slate-600">
        Escolha quais avisos das suas solicitações de retirada você quer receber por e-mail.
      </p>

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando preferências…</p>
      } @else if (erro() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erro() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar()">
            Tentar novamente
          </button>
        </p>
      } @else if (dados(); as dados) {
        <div class="mt-4 rounded-lg border border-slate-200 bg-white p-4 text-sm">
          <p class="font-medium text-slate-800">{{ dados.email }}</p>
          @if (dados.emailConfirmado) {
            <p class="mt-1 text-emerald-800">E-mail confirmado.</p>
          } @else {
            <p class="mt-1 text-amber-900" role="status">
              E-mail ainda não confirmado. Enquanto isso, nenhum aviso de retirada é enviado.
            </p>
            <button
              type="button"
              class="mt-3 rounded-md border border-emerald-700 px-3 py-1.5 text-sm font-medium text-emerald-800 hover:bg-emerald-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-600"
              (click)="reenviarConfirmacao()"
            >
              Reenviar link de confirmação
            </button>
          }
        </div>

        @if (sucesso() !== null) {
          <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
            {{ sucesso() }}
          </p>
        }

        <fieldset class="mt-6 space-y-3">
          <legend class="sr-only">Avisos por e-mail</legend>
          @for (item of rotulos; track item.tipo) {
            <label class="flex items-center gap-3 rounded-md border border-slate-200 px-3 py-2">
              <input
                type="checkbox"
                class="h-4 w-4 rounded border-slate-300 text-emerald-700 focus:ring-emerald-600"
                [checked]="ativo(item.tipo)"
                [attr.aria-label]="item.rotulo"
                (change)="alternar(item.tipo, $event)"
              />
              <span class="text-sm text-slate-800">{{ item.rotulo }}</span>
            </label>
          }
        </fieldset>

        @if (erroAoSalvar() !== null) {
          <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
            {{ erroAoSalvar() }}
          </p>
        }

        <button
          type="button"
          class="mt-6 rounded-md bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-600 disabled:opacity-60"
          [disabled]="salvando()"
          (click)="salvar()"
        >
          {{ salvando() ? 'Salvando…' : 'Salvar preferências' }}
        </button>
      }
    </section>
  `,
})
export class PreferenciasEmailPage implements OnInit {
  private readonly emails = inject(EmailsService);

  protected readonly rotulos = ROTULOS;
  protected readonly carregando = signal(true);
  protected readonly salvando = signal(false);
  protected readonly erro = signal<string | null>(null);
  protected readonly erroAoSalvar = signal<string | null>(null);
  protected readonly sucesso = signal<string | null>(null);
  protected readonly dados = signal<PreferenciasDeEmail | null>(null);

  ngOnInit(): void {
    this.carregar();
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    this.emails
      .obterPreferencias()
      .pipe(
        catchError((falha) => {
          this.erro.set(mensagemDeErro(falha));
          this.carregando.set(false);
          return EMPTY;
        }),
      )
      .subscribe((dados) => {
        this.dados.set(dados);
        this.carregando.set(false);
      });
  }

  protected ativo(tipo: TipoDeEmail): boolean {
    return this.dados()?.preferencias.find((item) => item.tipo === tipo)?.ativo ?? true;
  }

  protected alternar(tipo: TipoDeEmail, evento: Event): void {
    const alvo = evento.target as HTMLInputElement;
    const atual = this.dados();
    if (atual === null) {
      return;
    }

    this.dados.set({
      ...atual,
      preferencias: atual.preferencias.map((item) =>
        item.tipo === tipo ? { ...item, ativo: alvo.checked } : item,
      ),
    });
    this.sucesso.set(null);
  }

  protected salvar(): void {
    const atual = this.dados();
    if (atual === null || this.salvando()) {
      return;
    }

    this.salvando.set(true);
    this.erroAoSalvar.set(null);
    this.emails
      .salvarPreferencias(atual.preferencias)
      .pipe(
        catchError((falha) => {
          this.erroAoSalvar.set(mensagemDeErro(falha));
          this.salvando.set(false);
          return EMPTY;
        }),
      )
      .subscribe((dados) => {
        this.dados.set(dados);
        this.salvando.set(false);
        this.sucesso.set('Preferências salvas.');
      });
  }

  protected reenviarConfirmacao(): void {
    this.erroAoSalvar.set(null);
    this.emails
      .reenviarConfirmacao()
      .pipe(
        catchError((falha) => {
          this.erroAoSalvar.set(mensagemDeErro(falha));
          return EMPTY;
        }),
      )
      .subscribe(() => {
        this.sucesso.set('Enviamos um novo link de confirmação para o seu e-mail.');
      });
  }
}
