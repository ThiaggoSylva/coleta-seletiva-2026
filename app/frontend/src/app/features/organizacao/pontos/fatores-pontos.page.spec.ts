import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PerfilDaOrganizacao } from '../perfil/perfil.service';
import { FatoresDePontosPage } from './fatores-pontos.page';
import { FatorDePontos } from './fatores-pontos.service';

const PERFIL: PerfilDaOrganizacao = {
  id: '22222222-2222-2222-2222-222222222222',
  nome: 'Cooperativa Alfa',
  tipo: 'Cooperativa',
  contatoEmail: null,
  contatoTelefone: null,
  fuso: 'America/Sao_Paulo',
  limiteSolicitacoesAbertas: 3,
  publicada: true,
  municipios: [],
  periodos: [],
  tipos: [
    {
      tipoResiduoId: '44444444-4444-4444-4444-444444444444',
      codigo: 'PAP',
      nome: 'Papel',
      categoria: 'Reciclável',
      unidade: 'kg',
      aceitaRetiradaDomiciliar: true,
    },
  ],
};

const FATOR: FatorDePontos = {
  id: '11111111-1111-1111-1111-111111111111',
  tipoResiduoId: '44444444-4444-4444-4444-444444444444',
  tipoCodigo: 'PAP',
  tipoNome: 'Papel',
  unidade: 'kg',
  fator: 2,
  vigenteDe: '2026-11-01',
  vigenteAte: null,
};

function botao(elemento: HTMLElement, texto: string): HTMLButtonElement | undefined {
  return Array.from(elemento.querySelectorAll('button')).find(
    (candidato) => candidato.textContent?.trim() === texto,
  );
}

describe('FatoresDePontosPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  function criarPagina(fatores: FatorDePontos[]): {
    fixture: ComponentFixture<FatoresDePontosPage>;
    elemento: HTMLElement;
  } {
    const fixture = TestBed.createComponent(FatoresDePontosPage);
    fixture.detectChanges();

    http.expectOne('/api/v1/organizacao/fatores-pontos').flush(fatores);
    http.expectOne('/api/v1/organizacao').flush(PERFIL);
    fixture.detectChanges();

    return { fixture, elemento: fixture.nativeElement as HTMLElement };
  }

  it('lista os fatores com vigência e situação', () => {
    const { elemento } = criarPagina([FATOR]);

    expect(elemento.textContent).toContain('Papel');
    expect(elemento.textContent).toContain('2 / kg');
    expect(elemento.textContent).toContain('Desde 01/11/2026');
    expect(elemento.textContent).toContain('Em uso');
  });

  it('exibe estado vazio quando não há fator definido', () => {
    const { elemento } = criarPagina([]);

    expect(elemento.textContent).toContain('Nenhum fator definido ainda.');
    expect(elemento.querySelector('table')).toBeNull();
  });

  it('define um novo fator para o tipo escolhido', () => {
    const { fixture, elemento } = criarPagina([FATOR]);

    const selecao = elemento.querySelector('select') as HTMLSelectElement;
    selecao.value = '44444444-4444-4444-4444-444444444444';
    selecao.dispatchEvent(new Event('change'));

    const fator = elemento.querySelector('input[type="number"]') as HTMLInputElement;
    fator.value = '3';
    fator.dispatchEvent(new Event('input'));

    const vigencia = elemento.querySelector('input[type="date"]') as HTMLInputElement;
    vigencia.value = '2026-12-01';
    vigencia.dispatchEvent(new Event('change'));

    botao(elemento, 'Definir fator')?.click();
    fixture.detectChanges();

    const requisicao = http.expectOne('/api/v1/organizacao/fatores-pontos');
    expect(requisicao.request.method).toBe('PUT');
    expect(requisicao.request.body).toEqual({
      fatores: [
        {
          tipoResiduoId: '44444444-4444-4444-4444-444444444444',
          fator: 3,
          vigenteDe: '2026-12-01',
        },
      ],
    });

    requisicao.flush([{ ...FATOR, fator: 3, vigenteDe: '2026-12-01' }]);
    fixture.detectChanges();

    expect(elemento.textContent).toContain('Fator definido.');
  });
});
