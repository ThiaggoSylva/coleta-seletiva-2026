import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, catchError } from 'rxjs';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { EmailsService } from '../../cidadao/emails/emails.service';

/**
 * Confirmação do e-mail do cidadão pelo link recebido (RF-01).
 */
@Component({
  selector: 'app-confirmar-email',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-md px-6 py-10">
      <h1 class="text-2xl font-semibold">Confirmar e-mail</h1>

      @if (estado() === 'processando') {
        <p class="mt-4 text-slate-600" role="status">Confirmando seu e-mail…</p>
      } @else if (estado() === 'sucesso') {
        <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
          E-mail confirmado. Você passará a receber os avisos de retirada conforme suas
          preferências.
        </p>
        <a routerLink="/acesso/login" class="botao-primario mt-6 inline-block"> Entrar na conta </a>
      } @else {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erro() }}
        </p>
        <p class="mt-4 text-sm text-slate-600">
          Entre na sua conta e use “Reenviar link de confirmação” na página de preferências de
          e-mail.
        </p>
        <a routerLink="/acesso/login" class="botao-secundario mt-6 inline-block">Entrar na conta</a>
      }
    </section>
  `,
})
export class ConfirmarEmailPage implements OnInit {
  private readonly rota = inject(ActivatedRoute);
  private readonly emails = inject(EmailsService);

  protected readonly estado = signal<'processando' | 'sucesso' | 'erro'>('processando');
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    const token = this.rota.snapshot.queryParamMap.get('token') ?? '';
    if (token.trim().length === 0) {
      this.erro.set('O link não contém um token de confirmação.');
      this.estado.set('erro');
      return;
    }

    this.emails
      .confirmar(token)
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
