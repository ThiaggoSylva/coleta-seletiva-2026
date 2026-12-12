import { Component, OnInit, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { mensagemDeErro } from '../../core/erros/erro-api';
import { CatalogoService, TipoResiduo } from '../../core/servicos/catalogo.service';
import { FatorDeImpacto, PlataformaService } from './plataforma.service';

@Component({
  selector: 'app-fatores-de-impacto',
  imports: [ReactiveFormsModule],
  template: `
    <section class="mx-auto max-w-5xl px-6 py-10">
      <h1 class="text-2xl font-semibold">Fatores de impacto</h1>
      <p class="mt-1 text-sm text-slate-600">
        Cada fator tem valor, unidade, fonte, versão e vigência. Para corrigir, crie uma nova
        versão: o fator anterior é encerrado e as estimativas passadas não mudam.
      </p>

      @if (mensagem() !== null) {
        <p class="mt-4 rounded-md bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
          {{ mensagem() }}
        </p>
      }

      @if (erro() !== null) {
        <p class="mt-4 rounded-md bg-red-50 p-3 text-sm text-red-800" role="alert">{{ erro() }}</p>
      }

      <form
        class="mt-6 rounded-md bg-white p-5 shadow-sm"
        [formGroup]="formulario"
        (ngSubmit)="salvar()"
      >
        <h2 class="text-lg font-semibold">Nova versão</h2>

        <div class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <label class="block text-sm">
            <span class="font-medium text-slate-700">Tipo de resíduo</span>
            <select formControlName="tipoResiduoId" class="mt-1 w-full">
              @for (tipo of tipos(); track tipo.id) {
                <option [value]="tipo.id">{{ tipo.nome }}</option>
              }
            </select>
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Valor</span>
            <input type="number" step="0.000001" formControlName="valor" class="mt-1 w-full" />
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Unidade do fator</span>
            <input formControlName="unidade" placeholder="kgCO2e/kg" class="mt-1 w-full" />
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Fonte</span>
            <input formControlName="fonte" class="mt-1 w-full" />
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Versão</span>
            <input type="number" formControlName="versao" class="mt-1 w-full" />
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Vigente de</span>
            <input type="date" formControlName="vigenteDe" class="mt-1 w-full" />
          </label>

          <label class="block text-sm">
            <span class="font-medium text-slate-700">Vigente até</span>
            <input type="date" formControlName="vigenteAte" class="mt-1 w-full" />
          </label>
        </div>

        <button type="submit" class="botao-primario mt-4" [disabled]="salvando()">
          {{ salvando() ? 'Salvando…' : 'Criar versão' }}
        </button>
      </form>

      <div class="mt-6 overflow-x-auto rounded-md bg-white shadow-sm">
        <table class="min-w-full text-left text-sm">
          <thead class="border-b border-slate-200 text-slate-500">
            <tr>
              <th class="px-4 py-3 font-medium">Tipo</th>
              <th class="px-4 py-3 font-medium">Valor</th>
              <th class="px-4 py-3 font-medium">Fonte</th>
              <th class="px-4 py-3 font-medium">Versão</th>
              <th class="px-4 py-3 font-medium">Vigência</th>
            </tr>
          </thead>
          <tbody>
            @for (fator of fatores(); track fator.id) {
              <tr class="border-b border-slate-100">
                <td class="px-4 py-3">{{ fator.tipoNome }}</td>
                <td class="px-4 py-3">{{ fator.valor }} {{ fator.unidade }}</td>
                <td class="px-4 py-3">{{ fator.fonte }}</td>
                <td class="px-4 py-3">{{ fator.versao }}</td>
                <td class="px-4 py-3">
                  {{ fator.vigenteDe }} a {{ fator.vigenteAte ?? 'sem fim' }}
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="5" class="px-4 py-6 text-center text-slate-600">
                  Nenhum fator cadastrado.
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class FatoresDeImpactoPage implements OnInit {
  private readonly servico = inject(PlataformaService);
  private readonly catalogo = inject(CatalogoService);
  private readonly formularioBuilder = inject(NonNullableFormBuilder);

  protected readonly fatores = signal<FatorDeImpacto[]>([]);
  protected readonly tipos = signal<TipoResiduo[]>([]);
  protected readonly salvando = signal(false);
  protected readonly erro = signal<string | null>(null);
  protected readonly mensagem = signal<string | null>(null);
  protected readonly formulario = this.formularioBuilder.group({
    tipoResiduoId: ['', [Validators.required]],
    valor: [0, [Validators.required, Validators.min(0.000001)]],
    unidade: ['kgCO2e/kg', [Validators.required]],
    fonte: ['', [Validators.required]],
    versao: [1, [Validators.required, Validators.min(1)]],
    vigenteDe: ['', [Validators.required]],
    vigenteAte: [''],
  });

  ngOnInit(): void {
    this.catalogo.listarTipos().subscribe({
      next: (tipos) => {
        this.tipos.set(tipos);
        if (tipos.length > 0 && this.formulario.controls.tipoResiduoId.value === '') {
          this.formulario.controls.tipoResiduoId.setValue(tipos[0].id);
        }
      },
      error: (erro: unknown) => this.erro.set(mensagemDeErro(erro)),
    });

    this.carregar();
  }

  protected salvar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    const valores = this.formulario.getRawValue();
    this.erro.set(null);
    this.mensagem.set(null);
    this.salvando.set(true);

    this.servico
      .criarFator({
        tipoResiduoId: valores.tipoResiduoId,
        valor: Number(valores.valor),
        unidade: valores.unidade.trim(),
        fonte: valores.fonte.trim(),
        versao: Number(valores.versao),
        vigenteDe: valores.vigenteDe,
        vigenteAte: valores.vigenteAte.trim().length > 0 ? valores.vigenteAte : null,
      })
      .subscribe({
        next: () => {
          this.salvando.set(false);
          this.mensagem.set('Nova versão do fator criada.');
          this.carregar();
        },
        error: (erro: unknown) => {
          this.salvando.set(false);
          this.erro.set(mensagemDeErro(erro));
        },
      });
  }

  private carregar(): void {
    this.servico.listarFatores().subscribe({
      next: (fatores) => this.fatores.set(fatores),
      error: (erro: unknown) => this.erro.set(mensagemDeErro(erro)),
    });
  }
}
