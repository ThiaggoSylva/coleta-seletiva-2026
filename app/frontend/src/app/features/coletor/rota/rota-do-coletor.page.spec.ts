import 'fake-indexeddb/auto';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { IDBFactory } from 'fake-indexeddb';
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

async function montarComponente(): Promise<HTMLElement> {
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

  return fixture.nativeElement as HTMLElement;
}

describe('RotaDoColetorPage', () => {
  beforeEach(() => {
    globalThis.indexedDB = new IDBFactory();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('mostra a rota baixada com estado online e contador de pendências', async () => {
    await TestBed.inject(ArmazenamentoLocalCifrado).salvarRota(ROTA);

    const elemento = await montarComponente();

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

  it('oferece alvos de toque com pelo menos 44 pixels', async () => {
    const elemento = await montarComponente();
    const botao = elemento.querySelector('button');

    expect(botao?.className).toContain('min-h-11');
    expect(botao?.className).toContain('botao-secundario');
  });
});
