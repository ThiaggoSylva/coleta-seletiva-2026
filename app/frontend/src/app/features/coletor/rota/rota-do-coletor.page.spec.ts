import 'fake-indexeddb/auto';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { IDBFactory } from 'fake-indexeddb';
import { vi } from 'vitest';
import { ArmazenamentoLocalCifrado } from '../../../core/offline/armazenamento-local.service';
import { FilaDeExecucoesService } from '../../../core/offline/fila-de-execucoes.service';
import { RotaBaixada } from '../../../core/offline/rota-offline.service';
import { RotaDoColetorPage } from './rota-do-coletor.page';

const ROTA: RotaBaixada = {
  id: '22222222-2222-2222-2222-222222222222',
  data: '2026-12-12',
  periodo: 'Manha',
  coletorUsuarioId: '33333333-3333-3333-3333-333333333333',
  estado: 'Planejada',
  versao: 'AAAAAAAAB9E=',
  baixadaEm: '2026-12-11T10:00:00.000Z',
  itens: [
    {
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      ordem: 1,
      origemDaOrdem: 'Sugerida',
      ativa: true,
      nomeCidadao: 'Ana Silva',
      telefoneCidadao: '35999999999',
      municipioNome: 'Pouso Alegre',
      bairro: 'Centro',
      rua: 'Rua A',
      numero: '10',
    },
  ],
};

async function montarComponente(): Promise<ComponentFixture<RotaDoColetorPage>> {
  const fixture = TestBed.createComponent(RotaDoColetorPage);
  await fixture.whenStable();

  // A leitura da rota passa pelo IndexedDB e pela cifra: espera o estado chegar.
  for (let tentativa = 0; tentativa < 20; tentativa++) {
    fixture.detectChanges();
    if ((fixture.nativeElement as HTMLElement).textContent?.includes('Ana Silva')) {
      break;
    }
    await new Promise((resolver) => setTimeout(resolver, 10));
  }

  return fixture;
}

describe('RotaDoColetorPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    globalThis.indexedDB = new IDBFactory();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('mostra a rota baixada com estado online e contador de pendências', async () => {
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(ROTA);

    const fixture = await montarComponente();
    const elemento = fixture.nativeElement as HTMLElement;

    expect(elemento.textContent).toContain('Rota do coletor');
    expect(elemento.textContent).toContain('Ana Silva');
    expect(elemento.textContent).toContain('Rua A, 10');
    expect(elemento.textContent).toContain('Pendências de sincronização: 0');
    expect(elemento.querySelector('[role="status"]')?.textContent).toContain('Online');
  });

  it('avisa quando o dispositivo fica sem conexão', async () => {
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(ROTA);
    const fixture = TestBed.createComponent(RotaDoColetorPage);
    await fixture.whenStable();

    window.dispatchEvent(new Event('offline'));
    await new Promise((resolver) => setTimeout(resolver, 0));
    fixture.detectChanges();

    const elemento = fixture.nativeElement as HTMLElement;
    expect(elemento.querySelector('[role="status"]')?.textContent).toContain('Offline');
  });

  it('atualiza o contador quando uma execução é registrada', async () => {
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(ROTA);
    const fixture = TestBed.createComponent(RotaDoColetorPage);
    await fixture.whenStable();

    await TestBed.inject(FilaDeExecucoesService).registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: [{ tipoResiduoId: '66666666-6666-6666-6666-666666666666', quantidade: 2 }],
    });
    fixture.detectChanges();

    const elemento = fixture.nativeElement as HTMLElement;
    expect(elemento.textContent).toContain('Pendências de sincronização: 1');
  });

  it('sincroniza e mostra conflitos com o motivo em português', async () => {
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(ROTA);
    const fila = TestBed.inject(FilaDeExecucoesService);
    const registro = await fila.registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: [{ tipoResiduoId: '66666666-6666-6666-6666-666666666666', quantidade: 2 }],
    });
    const chave = registro.situacao === 'pendente' ? registro.execucao.chaveSincronizacao : '';

    // Espera a carga inicial da tela terminar. Se a sincronização correr antes dela,
    // a leitura do IndexedDB sobrescreve o conflito recém-gravado e o teste falha.
    const fixture = await montarComponente();
    const elemento = fixture.nativeElement as HTMLElement;

    const botao = elemento.querySelector('.botao-primario');
    expect(botao?.className).toContain('min-h-11');
    (botao as HTMLButtonElement).click();

    http.expectOne('/api/v1/coletor/sincronizacoes').flush({
      resultados: [
        {
          chaveSincronizacao: chave,
          situacao: 'conflito',
          motivo: 'A retirada foi cancelada.',
        },
      ],
    });

    await vi.waitFor(
      () => {
        fixture.detectChanges();
        expect(elemento.textContent).toContain('Revisar conflitos');
      },
      { timeout: 5000, interval: 10 },
    );
    fixture.detectChanges();

    expect(elemento.textContent).toContain('Revisar conflitos');
    expect(elemento.textContent).toContain('A retirada foi cancelada.');
    expect(elemento.textContent).toContain('1 pendente(s) de revisão');
  });

  it('baixa a rota do coletor com os tipos para executar sem rede', async () => {
    const fixture = TestBed.createComponent(RotaDoColetorPage);
    await fixture.whenStable();
    fixture.detectChanges();

    const elemento = fixture.nativeElement as HTMLElement;
    const baixar = Array.from(elemento.querySelectorAll('button')).find((botao) =>
      botao.textContent?.includes('Baixar rota'),
    );
    expect(baixar).toBeTruthy();
    (baixar as HTMLButtonElement).click();

    http.expectOne((requisicao) => requisicao.url === '/api/v1/coletor/rotas').flush([ROTA]);
    http.expectOne(`/api/v1/coletor/rotas/${ROTA.id}`).flush(ROTA);
    http
      .expectOne('/api/v1/publico/tipos')
      .flush([{ id: '66666666-6666-6666-6666-666666666666', nome: 'Papel', unidade: 'kg' }]);

    for (
      let tentativa = 0;
      tentativa < 20 && !elemento.textContent?.includes('Registrar execução');
      tentativa++
    ) {
      fixture.detectChanges();
      await new Promise((resolver) => setTimeout(resolver, 10));
    }
    fixture.detectChanges();

    expect(elemento.textContent).toContain('Rota baixada para uso offline.');
    expect(elemento.textContent).toContain('Papel (kg)');
  });

  it('registra a execução sem conexão e incrementa as pendências', async () => {
    const rotaComTipos: RotaBaixada = {
      ...ROTA,
      tipos: [{ id: '66666666-6666-6666-6666-666666666666', nome: 'Papel', unidade: 'kg' }],
    };
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(rotaComTipos);

    const fixture = TestBed.createComponent(RotaDoColetorPage);
    await fixture.whenStable();

    const elemento = fixture.nativeElement as HTMLElement;
    for (
      let tentativa = 0;
      tentativa < 20 && elemento.querySelector('form') === null;
      tentativa++
    ) {
      fixture.detectChanges();
      await new Promise((resolver) => setTimeout(resolver, 10));
    }

    const formulario = elemento.querySelector('form');
    expect(formulario).toBeTruthy();
    formulario!.dispatchEvent(new Event('submit'));

    for (
      let tentativa = 0;
      tentativa < 20 &&
      !(fixture.nativeElement as HTMLElement).textContent?.includes(
        'Pendências de sincronização: 1',
      );
      tentativa++
    ) {
      fixture.detectChanges();
      await new Promise((resolver) => setTimeout(resolver, 10));
    }
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Execução registrada no dispositivo.',
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Pendências de sincronização: 1',
    );
  });

  it('oferece alvos de toque com pelo menos 44 pixels', async () => {
    const fixture = await montarComponente();
    const botao = (fixture.nativeElement as HTMLElement).querySelector('button');

    expect(botao?.className).toContain('min-h-11');
    expect(botao?.className).toContain('botao-secundario');
  });
});
