import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensagemDeErro } from '../../../core/erros/erro-api';
import { TipoHabilitado, PerfilService } from '../perfil/perfil.service';
import { FatorDePontos, FatoresDePontosService } from './fatores-pontos.service';

@Component({
  selector: 'app-fatores-de-pontos',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <div class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold">Fatores de pontos</h1>
          <p class="mt-1 text-sm text-slate-600">
            Defina quantos pontos cada tipo de resíduo gera por unidade recebida.
          </p>
        </div>
        <a routerLink="/organizacao/inicio" class="font-medium text-emerald-700 underline">
          Área da organização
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
        <h2 class="text-lg font-semibold">Definir fator</h2>
        <p class="mt-1 text-sm text-slate-600">
          O fator em uso nunca é editado: ao definir um novo, o anterior é encerrado na véspera e os
          pontos já lançados permanecem como estão.
        </p>

        <div class="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <label class="campo">
            <span class="campo-rotulo">Tipo de resíduo</span>
            <select
              class="mt-1"
              [value]="tipoResiduoId()"
              (change)="alterarTipo($event)"
              [disabled]="tipos().length === 0"
            >
              <option value="">Selecione o tipo</option>
              @for (tipo of tipos(); track tipo.tipoResiduoId) {
                <option [value]="tipo.tipoResiduoId">{{ tipo.nome }} ({{ tipo.unidade }})</option>
              }
            </select>
          </label>

          <label class="campo">
            <span class="campo-rotulo">Pontos por unidade</span>
            <input
              type="number"
              min="0"
              step="0.001"
              placeholder="Ex.: 2"
              class="mt-1"
              [value]="fator()"
              (input)="alterarFator($event)"
            />
          </label>

          <label class="campo">
            <span class="campo-rotulo">Vigente a partir de</span>
            <input
              type="date"
              class="mt-1"
              [value]="vigenteDe()"
              (change)="alterarVigenteDe($event)"
            />
          </label>

          <div class="flex items-end">
            <button
              type="button"
              class="botao-primario w-full"
              [disabled]="salvando()"
              (click)="salvar()"
            >
              {{ salvando() ? 'Salvando…' : 'Definir fator' }}
            </button>
          </div>
        </div>

        @if (tipos().length === 0) {
          <p class="mt-3 text-sm text-slate-600">
            Habilite tipos de resíduo no perfil da organização para definir fatores.
          </p>
        }
      </div>

      @if (carregando()) {
        <p class="mt-6 text-slate-600" role="status">Carregando fatores…</p>
      } @else if (erroDeCarga() !== null) {
        <p class="mt-6 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">
          {{ erroDeCarga() }}
          <button type="button" class="ml-1 font-medium underline" (click)="carregar()">
            Tentar novamente
          </button>
        </p>
      } @else if (fatores().length === 0) {
        <p class="mt-6 rounded-md bg-white p-4 text-slate-600">
          Nenhum fator definido ainda. Escolha um tipo habilitado e defina o primeiro fator.
        </p>
      } @else {
        <div class="relative mt-6 overflow-x-auto rounded-md bg-white shadow-sm">
          <table class="min-w-full divide-y divide-slate-200">
            <caption class="sr-only">
              Fatores de pontos da organização
            </caption>
            <thead class="bg-slate-50">
              <tr>
                <th
                  scope="col"
                  class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                >
                  Tipo
                </th>
                <th
                  scope="col"
                  class="px-4 py-3 text-right text-xs font-semibold uppercase text-slate-600"
                >
                  Pontos por unidade
                </th>
                <th
                  scope="col"
                  class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                >
                  Vigência
                </th>
                <th
                  scope="col"
                  class="px-4 py-3 text-left text-xs font-semibold uppercase text-slate-600"
                >
                  Situação
                </th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              @for (fator of fatores(); track fator.id) {
                <tr>
                  <td class="px-4 py-3 text-sm text-slate-900">
                    <span class="block">{{ fator.tipoNome }}</span>
                    <span class="block text-xs text-slate-500">{{ fator.tipoCodigo }}</span>
                  </td>
                  <td class="px-4 py-3 text-right text-sm font-medium">
                    {{ fator.fator }} / {{ fator.unidade }}
                  </td>
                  <td class="px-4 py-3 text-sm text-slate-700">{{ formatarVigencia(fator) }}</td>
                  <td class="px-4 py-3 text-sm">
                    <span
                      [class]="
                        fator.vigenteAte === null
                          ? 'font-medium text-emerald-800'
                          : 'text-slate-500'
                      "
                    >
                      {{ fator.vigenteAte === null ? 'Em uso' : 'Encerrado' }}
                    </span>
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
export class FatoresDePontosPage implements OnInit {
  private readonly servico = inject(FatoresDePontosService);
  private readonly perfil = inject(PerfilService);

  protected readonly fatores = signal<FatorDePontos[]>([]);
  protected readonly tipos = signal<TipoHabilitado[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erroDeCarga = signal<string | null>(null);
  protected readonly erroDeAcao = signal<string | null>(null);
  protected readonly mensagem = signal<string | null>(null);
  protected readonly salvando = signal(false);

  protected readonly tipoResiduoId = signal('');
  protected readonly fator = signal('1');
  protected readonly vigenteDe = signal(hoje());

  ngOnInit(): void {
    this.carregar();
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erroDeCarga.set(null);

    this.servico.listar().subscribe({
      next: (fatores) => {
        this.fatores.set(fatores);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.carregando.set(false);
        this.erroDeCarga.set(mensagemDeErro(erro));
      },
    });

    this.perfil.obter().subscribe({
      next: (perfil) => this.tipos.set(perfil.tipos),
      error: (erro: unknown) => this.erroDeAcao.set(mensagemDeErro(erro)),
    });
  }

  protected alterarTipo(evento: Event): void {
    this.tipoResiduoId.set((evento.target as HTMLSelectElement).value);
  }

  protected alterarFator(evento: Event): void {
    this.fator.set((evento.target as HTMLInputElement).value);
  }

  protected alterarVigenteDe(evento: Event): void {
    this.vigenteDe.set((evento.target as HTMLInputElement).value);
  }

  protected formatarVigencia(fator: FatorDePontos): string {
    if (fator.vigenteAte === null) {
      return `Desde ${formatarData(fator.vigenteDe)}`;
    }

    return `${formatarData(fator.vigenteDe)} a ${formatarData(fator.vigenteAte)}`;
  }

  protected salvar(): void {
    this.erroDeAcao.set(null);
    this.mensagem.set(null);

    const tipoResiduoId = this.tipoResiduoId();
    const fator = Number(this.fator());
    const vigenteDe = this.vigenteDe();

    if (tipoResiduoId.length === 0) {
      this.erroDeAcao.set('Selecione o tipo de resíduo.');
      return;
    }

    if (!Number.isFinite(fator) || fator < 0) {
      this.erroDeAcao.set('Informe um fator maior ou igual a zero.');
      return;
    }

    if (vigenteDe.length === 0) {
      this.erroDeAcao.set('Informe o início da vigência.');
      return;
    }

    this.salvando.set(true);

    this.servico.definir([{ tipoResiduoId, fator, vigenteDe }]).subscribe({
      next: (fatores) => {
        this.salvando.set(false);
        this.fatores.set(fatores);
        this.tipoResiduoId.set('');
        this.mensagem.set('Fator definido.');
      },
      error: (erro: unknown) => {
        this.salvando.set(false);
        this.erroDeAcao.set(mensagemDeErro(erro));
      },
    });
  }
}

function hoje(): string {
  return new Date().toISOString().slice(0, 10);
}

function formatarData(data: string): string {
  const [ano, mes, dia] = data.split('-');

  return `${dia}/${mes}/${ano}`;
}
