import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CodigoDoCidadaoPage } from './codigo-do-cidadao.page';

const CODIGO = { codigo: 'ABC123XYZ', geradoEmUtc: '2026-11-15T12:00:00Z' };

function botao(elemento: HTMLElement, texto: string): HTMLButtonElement | undefined {
  return Array.from(elemento.querySelectorAll('button')).find(
    (candidato) => candidato.textContent?.trim() === texto,
  );
}

describe('CodigoDoCidadaoPage', () => {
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

  function criarPagina(): {
    fixture: ComponentFixture<CodigoDoCidadaoPage>;
    elemento: HTMLElement;
  } {
    const fixture = TestBed.createComponent(CodigoDoCidadaoPage);
    fixture.detectChanges();
    http.expectOne('/api/v1/cidadania/codigo').flush(CODIGO);
    fixture.detectChanges();

    return { fixture, elemento: fixture.nativeElement as HTMLElement };
  }

  it('mostra o código e o QR renderizado no cliente', () => {
    const { elemento } = criarPagina();

    expect(elemento.textContent).toContain('Meu código');
    expect(elemento.textContent).toContain('ABC123XYZ');
    expect(elemento.textContent).toContain('não autentica sua conta');

    const qr = elemento.querySelector('[role="img"]') as HTMLElement;
    expect(qr.getAttribute('aria-label')).toBe('QR do código ABC123XYZ');
    expect(qr.querySelectorAll('span').length).toBeGreaterThan(0);
  });

  it('só regenera depois da confirmação e invalida o anterior', () => {
    const { fixture, elemento } = criarPagina();

    botao(elemento, 'Gerar novo código')?.click();
    fixture.detectChanges();

    expect(elemento.textContent).toContain('O código atual deixa de funcionar imediatamente.');
    expect(http.match((requisicao) => requisicao.method === 'POST').length).toBe(0);

    botao(elemento, 'Confirmar novo código')?.click();
    const regeneracao = http.expectOne('/api/v1/cidadania/codigo/regenerar');
    expect(regeneracao.request.method).toBe('POST');
    regeneracao.flush({ ...CODIGO, codigo: 'DEF456UVW' });
    fixture.detectChanges();

    expect(elemento.textContent).toContain('DEF456UVW');
    expect(elemento.textContent).toContain('Novo código gerado. O anterior não funciona mais.');
  });
});
