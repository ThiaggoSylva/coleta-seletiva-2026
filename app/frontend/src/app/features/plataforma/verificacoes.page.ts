import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { mensagemDeErro } from '../../core/erros/erro-api';
import {
  EstadoDeVerificacao,
  OrganizacaoParaVerificacao,
  PlataformaService,
} from './plataforma.service';

@Component({
  selector: 'app-verificacoes-da-plataforma',
  imports: [FormsModule],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <h1 class="text-2xl font-semibold">Verificação de organizações</h1>
      <p class="mt-1 text-sm text-slate-600">
        Verifique, rejeite ou revogue a verificação. Rejeitar e revogar exigem motivo. Toda decisão
        fica registrada na auditoria.
      </p>

      @if (mensagem() !== null) {
        <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
          {{ mensagem() }}
        </p>
      }

      @if (erro() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">{{ erro() }}</p>
      }

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando organizações…</p>
      } @else {
        <div class="mt-6 overflow-x-auto rounded-md bg-white shadow-sm">
          <table class="min-w-full text-left text-sm">
            <thead class="border-b border-slate-200 text-slate-500">
              <tr>
                <th class="px-4 py-3 font-medium">Organização</th>
                <th class="px-4 py-3 font-medium">Estado</th>
                <th class="px-4 py-3 font-medium">Decisão</th>
              </tr>
            </thead>
            <tbody>
              @for (organizacao of organizacoes(); track organizacao.organizacaoId) {
                <tr class="border-b border-slate-100 align-top">
                  <td class="px-4 py-3">
                    <span class="block font-medium">{{ organizacao.nome }}</span>
                    <span class="block text-xs text-slate-500">{{ organizacao.tipo }}</span>
                  </td>
                  <td class="px-4 py-3">
                    <span class="rounded-full bg-slate-100 px-2 py-1 text-xs font-medium">
                      {{ rotulo(organizacao.estado) }}
                    </span>
                    @if (organizacao.motivo !== null) {
                      <span class="mt-1 block text-xs text-slate-500">{{
                        organizacao.motivo
                      }}</span>
                    }
                  </td>
                  <td class="px-4 py-3">
                    <div class="flex flex-wrap items-center gap-2">
                      <select
                        class="rounded-md border border-slate-300 px-2 py-1"
                        [ngModel]="estados()[organizacao.organizacaoId] ?? 'EmAnalise'"
                        (ngModelChange)="definirEstado(organizacao.organizacaoId, $event)"
                      >
                        <option value="EmAnalise">Em análise</option>
                        <option value="Verificada">Verificar</option>
                        <option value="Rejeitada">Rejeitar</option>
                        <option value="NaoVerificada">Revogar</option>
                      </select>
                      <input
                        class="w-48 rounded-md border border-slate-300 px-2 py-1"
                        placeholder="Motivo (se exigido)"
                        [ngModel]="motivos()[organizacao.organizacaoId] ?? ''"
                        (ngModelChange)="definirMotivo(organizacao.organizacaoId, $event)"
                      />
                      <button
                        type="button"
                        class="botao-primario !px-3 !py-1.5"
                        [disabled]="salvando() === organizacao.organizacaoId"
                        (click)="aplicar(organizacao)"
                      >
                        Aplicar
                      </button>
                    </div>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="3" class="px-4 py-6 text-center text-slate-600">
                    Nenhuma organização cadastrada.
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
})
export class VerificacoesPage implements OnInit {
  private readonly servico = inject(PlataformaService);

  protected readonly organizacoes = signal<OrganizacaoParaVerificacao[]>([]);
  protected readonly carregando = signal(true);
  protected readonly salvando = signal<string | null>(null);
  protected readonly erro = signal<string | null>(null);
  protected readonly mensagem = signal<string | null>(null);
  protected readonly estados = signal<Record<string, EstadoDeVerificacao>>({});
  protected readonly motivos = signal<Record<string, string>>({});

  ngOnInit(): void {
    this.carregar();
  }

  protected rotulo(estado: EstadoDeVerificacao): string {
    return {
      NaoVerificada: 'Não verificada',
      EmAnalise: 'Em análise',
      Verificada: 'Verificada',
      Rejeitada: 'Rejeitada',
    }[estado];
  }

  protected definirEstado(organizacaoId: string, estado: EstadoDeVerificacao): void {
    this.estados.update((atual) => ({ ...atual, [organizacaoId]: estado }));
  }

  protected definirMotivo(organizacaoId: string, motivo: string): void {
    this.motivos.update((atual) => ({ ...atual, [organizacaoId]: motivo }));
  }

  protected aplicar(organizacao: OrganizacaoParaVerificacao): void {
    const estado = this.estados()[organizacao.organizacaoId] ?? 'EmAnalise';
    const motivo = (this.motivos()[organizacao.organizacaoId] ?? '').trim();

    this.erro.set(null);
    this.mensagem.set(null);
    this.salvando.set(organizacao.organizacaoId);

    this.servico
      .decidir(organizacao.organizacaoId, estado, motivo.length > 0 ? motivo : null)
      .subscribe({
        next: () => {
          this.salvando.set(null);
          this.mensagem.set(`Verificação de ${organizacao.nome} atualizada.`);
          this.carregar();
        },
        error: (erro: unknown) => {
          this.salvando.set(null);
          this.erro.set(mensagemDeErro(erro));
        },
      });
  }

  private carregar(): void {
    this.carregando.set(true);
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
