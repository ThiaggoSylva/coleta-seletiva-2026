import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, catchError } from 'rxjs';
import { mensagemDeErro } from '../../core/erros/erro-api';
import { EmailsService } from '../cidadao/emails/emails.service';

/**
 * Descadastro pelo link da mensagem, sem login (RF-03; RNF-01).
 */
@Component({
  selector: 'app-descadastrar-email',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-md px-6 py-10">
      <h1 class="text-2xl font-semibold">Cancelar avisos por e-mail</h1>

      @if (estado() === 'processando') {
        <p class="mt-4 text-slate-600" role="status">Processando o cancelamento…</p>
      } @else if (estado() === 'sucesso') {
        <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
          Pronto. Você não receberá mais este tipo de aviso por e-mail. Os avisos no aplicativo
          continuam disponíveis.
        </p>
        <a routerLink="/pontos" class="botao-secundario mt-6 inline-block">
          Voltar para pontos de coleta
        </a>
      } @else {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erro() }}
        </p>
        <a routerLink="/pontos" class="botao-secundario mt-6 inline-block">
          Voltar para pontos de coleta
        </a>
      }
    </section>
  `,
})
export class DescadastrarEmailPage implements OnInit {
  private readonly rota = inject(ActivatedRoute);
  private readonly emails = inject(EmailsService);

  protected readonly estado = signal<'processando' | 'sucesso' | 'erro'>('processando');
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    const token = this.rota.snapshot.queryParamMap.get('token') ?? '';
    if (token.trim().length === 0) {
      this.erro.set('O link não contém um token de cancelamento.');
      this.estado.set('erro');
      return;
    }

    this.emails
      .descadastrar(token)
      .pipe(
        catchError((falha) => {
          this.erro.set(mensagemDeErro(falha));
          this.estado.set('erro');
          return EMPTY;
        }),
      )
      .subscribe(() => this.estado.set('sucesso'));
  }
}
