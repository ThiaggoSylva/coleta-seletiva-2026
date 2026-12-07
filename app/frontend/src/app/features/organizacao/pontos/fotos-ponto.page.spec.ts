import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { FotosDePontoPage } from './fotos-ponto.page';
import { FotoDePonto } from './fotos-ponto.service';

const PONTO_ID = '11111111-1111-1111-1111-111111111111';

const FOTO_PENDENTE: FotoDePonto = {
  id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
  pontoColetaId: PONTO_ID,
  estado: 'Pendente',
  tipoConteudo: 'image/png',
  tamanhoBytes: 2048,
  largura: 100,
  altura: 80,
  criadoEmUtc: '2026-12-01T10:00:00Z',
  decididoEmUtc: null,
  motivo: null,
};

const FOTO_APROVADA: FotoDePonto = {
  id: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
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

function configurar(papeis: string[]): HttpTestingController {
  const auth = {
    possuiPapel: vi.fn((...ps: string[]) => papeis.some((papel) => ps.includes(papel))),
  };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: auth },
    ],
  });
  const rota = TestBed.inject(ActivatedRoute);
  vi.spyOn(rota.snapshot.paramMap, 'get').mockImplementation((nome) =>
    nome === 'id' ? PONTO_ID : null,
  );
  return TestBed.inject(HttpTestingController);
}

interface Pagina {
  fixture: ComponentFixture<FotosDePontoPage>;
  elemento: HTMLElement;
}

function criarPagina(papeis: string[] = ['Administrador']): {
  pagina: Pagina;
  http: HttpTestingController;
} {
  const http = configurar(papeis);
  const fixture = TestBed.createComponent(FotosDePontoPage);
  fixture.detectChanges();
  return { pagina: { fixture, elemento: fixture.nativeElement as HTMLElement }, http };
}

function botao(elemento: HTMLElement, texto: string): HTMLButtonElement | undefined {
  return Array.from(elemento.querySelectorAll('button')).find(
    (candidato) => candidato.textContent?.trim() === texto,
  );
}

describe('FotosDePontoPage', () => {
  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('lista as fotos com estado, dimensões e tamanho', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE, FOTO_APROVADA]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Pendente');
    expect(pagina.elemento.textContent).toContain('Aprovada');
    expect(pagina.elemento.textContent).toContain('100×80');
    expect(pagina.elemento.textContent).toContain('2 KB');
    expect(pagina.elemento.textContent).toContain('4 KB');
    http.verify();
  });

  it('exibe mensagem quando não há fotos', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Nenhuma foto enviada ainda.');
    http.verify();
  });

  it('exibe erro de carga e permite tentar novamente', () => {
    const { pagina, http } = criarPagina();
    http
      .expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`)
      .flush(null, { status: 500, statusText: 'Server Error' });
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Ocorreu um erro inesperado. Tente novamente.');

    botao(pagina.elemento, 'Tentar novamente')?.click();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Pendente');
    http.verify();
  });

  it('faz upload e recarrega a lista', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([]);
    pagina.fixture.detectChanges();

    const input = pagina.elemento.querySelector('input[type="file"]') as HTMLInputElement;
    const arquivo = new File(['conteudo'], 'foto.png', { type: 'image/png' });
    Object.defineProperty(input, 'files', { value: [arquivo], writable: false });
    input.dispatchEvent(new Event('change'));
    pagina.fixture.detectChanges();

    const envio = http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`);
    expect(envio.request.method).toBe('POST');
    expect(envio.request.body instanceof FormData).toBe(true);
    envio.flush(FOTO_PENDENTE);

    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Foto enviada.');
    expect(pagina.elemento.textContent).toContain('Pendente');
    http.verify();
  });

  it('aprova foto pendente e recarrega', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Aprovar')?.click();
    pagina.fixture.detectChanges();

    const aprovacao = http.expectOne(
      `/api/v1/pontos/${PONTO_ID}/fotos/${FOTO_PENDENTE.id}/aprovar`,
    );
    expect(aprovacao.request.method).toBe('POST');
    aprovacao.flush({ ...FOTO_PENDENTE, estado: 'Aprovada' });

    http
      .expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`)
      .flush([{ ...FOTO_PENDENTE, estado: 'Aprovada' }]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Foto aprovada.');
    http.verify();
  });

  it('rejeita foto pendente com motivo via modal', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Rejeitar')?.click();
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Rejeitar foto');

    const textarea = pagina.elemento.querySelector('textarea') as HTMLTextAreaElement;
    textarea.value = 'Fora de foco';
    textarea.dispatchEvent(new Event('input'));
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Confirmar')?.click();
    pagina.fixture.detectChanges();

    const rejeicao = http.expectOne(
      `/api/v1/pontos/${PONTO_ID}/fotos/${FOTO_PENDENTE.id}/rejeitar`,
    );
    expect(rejeicao.request.method).toBe('POST');
    expect(rejeicao.request.body).toEqual({ motivo: 'Fora de foco' });
    rejeicao.flush({ ...FOTO_PENDENTE, estado: 'Rejeitada', motivo: 'Fora de foco' });

    http
      .expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`)
      .flush([{ ...FOTO_PENDENTE, estado: 'Rejeitada', motivo: 'Fora de foco' }]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Foto rejeitada.');
    expect(pagina.elemento.textContent).toContain('Motivo: Fora de foco');
    http.verify();
  });

  it('não confirma rejeição sem motivo', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Rejeitar')?.click();
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Confirmar')?.click();
    pagina.fixture.detectChanges();

    expect(http.match((r) => r.method === 'POST' && r.url.includes('/rejeitar')).length).toBe(0);
    http.verify();
  });

  it('remove foto aprovada com motivo via modal', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_APROVADA]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Remover')?.click();
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Remover foto');

    const textarea = pagina.elemento.querySelector('textarea') as HTMLTextAreaElement;
    textarea.value = 'Duplicada';
    textarea.dispatchEvent(new Event('input'));
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Confirmar')?.click();
    pagina.fixture.detectChanges();

    const remocao = http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos/${FOTO_APROVADA.id}/remover`);
    expect(remocao.request.method).toBe('POST');
    expect(remocao.request.body).toEqual({ motivo: 'Duplicada' });
    remocao.flush({ ...FOTO_APROVADA, estado: 'Removida', motivo: 'Duplicada' });

    http
      .expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`)
      .flush([{ ...FOTO_APROVADA, estado: 'Removida', motivo: 'Duplicada' }]);
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Foto removida.');
    http.verify();
  });

  it('fecha o modal ao cancelar sem chamar a API', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Rejeitar')?.click();
    pagina.fixture.detectChanges();
    expect(pagina.elemento.textContent).toContain('Rejeitar foto');

    botao(pagina.elemento, 'Cancelar')?.click();
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).not.toContain('Rejeitar foto');
    expect(http.match((r) => r.method === 'POST' && r.url.includes('/rejeitar')).length).toBe(0);
    http.verify();
  });

  it('exibe erro de ação quando a aprovação falha', () => {
    const { pagina, http } = criarPagina();
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE]);
    pagina.fixture.detectChanges();

    botao(pagina.elemento, 'Aprovar')?.click();
    pagina.fixture.detectChanges();

    http
      .expectOne(`/api/v1/pontos/${PONTO_ID}/fotos/${FOTO_PENDENTE.id}/aprovar`)
      .flush(null, { status: 500, statusText: 'Server Error' });
    pagina.fixture.detectChanges();

    expect(pagina.elemento.textContent).toContain('Ocorreu um erro inesperado. Tente novamente.');
    http.verify();
  });

  it('mostra botões de decisão apenas para administrador', () => {
    const { pagina, http } = criarPagina(['Operador']);
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE, FOTO_APROVADA]);
    pagina.fixture.detectChanges();

    expect(botao(pagina.elemento, 'Aprovar')).toBeUndefined();
    expect(botao(pagina.elemento, 'Rejeitar')).toBeUndefined();
    expect(botao(pagina.elemento, 'Remover')).toBeUndefined();
    http.verify();
  });

  it('mostra botões de decisão para administrador', () => {
    const { pagina, http } = criarPagina(['Administrador']);
    http.expectOne(`/api/v1/pontos/${PONTO_ID}/fotos`).flush([FOTO_PENDENTE, FOTO_APROVADA]);
    pagina.fixture.detectChanges();

    expect(botao(pagina.elemento, 'Aprovar')).toBeDefined();
    expect(botao(pagina.elemento, 'Rejeitar')).toBeDefined();
    expect(botao(pagina.elemento, 'Remover')).toBeDefined();
    http.verify();
  });
});
