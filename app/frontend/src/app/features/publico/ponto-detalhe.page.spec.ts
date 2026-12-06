import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { PontoPublicoPage } from './ponto-detalhe.page';
import { FotoDePonto } from '../organizacao/pontos/fotos-ponto.service';

const PONTO_ID = '11111111-1111-1111-1111-111111111111';

const FOTO: FotoDePonto = {
  id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
  pontoColetaId: PONTO_ID,
  estado: 'Aprovada',
  tipoConteudo: 'image/jpeg',
  tamanhoBytes: 4096,
  largura: 200,
  altura: 150,
  criadoEmUtc: '2026-12-02T10:00:00Z',
  decididoEmUtc: '2026-12-02T11:00:00Z',
  motivo: null,
};

function configurarRota(id: string | null): void {
  const rota = TestBed.inject(ActivatedRoute);
  vi.spyOn(rota.snapshot.paramMap, 'get').mockImplementation((nome) => (nome === 'id' ? id : null));
}

interface Pagina {
  fixture: ComponentFixture<PontoPublicoPage>;
  elemento: HTMLElement;
}

function criarPagina(): { pagina: Pagina; http: HttpTestingController } {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
  });
  configurarRota(PONTO_ID);
  const fixture = TestBed.createComponent(PontoPublicoPage);
  fixture.detectChanges();
  return {
    pagina: { fixture, elemento: fixture.nativeElement as HTMLElement },
    http: TestBed.inject(HttpTestingController),
  };
}

function botao(elemento: HTMLElement, texto: string): HTMLButtonElement | undefined {
  return Array.from(elemento.querySelectorAll('button')).find(
    (candidato) => candidato.textContent?.trim() === texto,
  );
}

describe('PontoPublicoPage', () => {
  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('lista as fotos aprovadas com imagens públicas', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/publico/pontos/${PONTO_ID}/fotos`).flush([FOTO]);
    pagina.fixture.detectChanges();

    const imagens = pagina.elemento.querySelectorAll('img');
    expect(imagens.length).toBe(1);
    expect(imagens[0].getAttribute('src')).toBe(
      `/api/v1/publico/pontos/${PONTO_ID}/fotos/${FOTO.id}`,
    );
    http.verify();
  });

  it('exibe mensagem quando não há fotos disponíveis', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/publico/pontos/${PONTO_ID}/fotos`).flush([]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Nenhuma foto disponível para este ponto.');
    http.verify();
  });

  it('exibe erro de carga e permite tentar novamente', () => {
    const { pagina, http } = criarPagina();
    http
      .expectOne(`/api/v1/publico/pontos/${PONTO_ID}/fotos`)
      .flush(null, { status: 500, statusText: 'Server Error' });
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Ocorreu um erro inesperado. Tente novamente.');

    botao(pagina.elemento, 'Tentar novamente')?.click();
    http.expectOne(`/api/v1/publico/pontos/${PONTO_ID}/fotos`).flush([FOTO]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.querySelectorAll('img').length).toBe(1);
    http.verify();
  });

  it('exibe carregando inicialmente', () => {
    const { pagina, http } = criarPagina();
    expect(pagina.elemento.textContent).toContain('Carregando fotos…');
    http.expectOne(`/api/v1/publico/pontos/${PONTO_ID}/fotos`).flush([]);
    pagina.fixture.detectChanges();
    http.verify();
  });
});
