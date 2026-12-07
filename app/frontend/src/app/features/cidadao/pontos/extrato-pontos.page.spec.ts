import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ExtratoDePontosPage } from './extrato-pontos.page';
import { ExtratoDePontos } from './pontos-do-cidadao.service';

const EXTRATO: ExtratoDePontos = {
  itens: [
    {
      id: '11111111-1111-1111-1111-111111111111',
      tipo: 'Credito',
      pontos: 8,
      fator: 2,
      ocorridoEmUtc: '2026-11-15T12:00:00Z',
      motivo: null,
      organizacaoId: '22222222-2222-2222-2222-222222222222',
      registroVolumeId: '33333333-3333-3333-3333-333333333333',
      quantidade: 4.25,
      tipoResiduo: {
        id: '44444444-4444-4444-4444-444444444444',
        codigo: 'PAP',
        nome: 'Papel',
        unidade: 'kg',
      },
    },
    {
      id: '55555555-5555-5555-5555-555555555555',
      tipo: 'Pendencia',
      pontos: 3,
      fator: 2,
      ocorridoEmUtc: '2026-11-16T12:00:00Z',
      motivo: 'Ajuste de volume',
      organizacaoId: '22222222-2222-2222-2222-222222222222',
      registroVolumeId: '33333333-3333-3333-3333-333333333333',
      quantidade: null,
      tipoResiduo: null,
    },
  ],
  pagina: 1,
  tamanhoPagina: 20,
  total: 2,
  saldo: 5,
  pontosAcumulados: 8,
  nivel: { nome: 'Semente', pontosMinimos: 0 },
  proximoNivel: { nome: 'Broto', pontosMinimos: 100 },
  pontosParaProximoNivel: 95,
};

describe('ExtratoDePontosPage', () => {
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

  it('mostra saldo, acumulado, nível e próximo nível', () => {
    const fixture = TestBed.createComponent(ExtratoDePontosPage);
    fixture.detectChanges();

    const requisicao = http.expectOne('/api/v1/pontos/extrato?pagina=1&tamanhoPagina=20');
    expect(requisicao.request.method).toBe('GET');
    requisicao.flush(EXTRATO);
    fixture.detectChanges();

    const elemento = fixture.nativeElement as HTMLElement;
    expect(elemento.textContent).toContain('Meus pontos');
    expect(elemento.textContent).toContain('Semente');
    expect(elemento.textContent).toContain('Faltam 95 pontos para Broto.');
    expect(elemento.textContent).toContain('Papel');
    expect(elemento.textContent).toContain('4.25 kg × 2');
    expect(elemento.textContent).toContain('Pendência');
    expect(elemento.textContent).toContain('Não entra no saldo.');
    expect(elemento.textContent).toContain('+8');
  });

  it('exibe estado vazio quando o cidadão ainda não tem lançamentos', () => {
    const fixture = TestBed.createComponent(ExtratoDePontosPage);
    fixture.detectChanges();

    http
      .expectOne('/api/v1/pontos/extrato?pagina=1&tamanhoPagina=20')
      .flush({ ...EXTRATO, itens: [], total: 0 });
    fixture.detectChanges();

    const elemento = fixture.nativeElement as HTMLElement;
    expect(elemento.textContent).toContain('Nenhum lançamento de pontos ainda.');
    expect(elemento.querySelector('table')).toBeNull();
  });
});
