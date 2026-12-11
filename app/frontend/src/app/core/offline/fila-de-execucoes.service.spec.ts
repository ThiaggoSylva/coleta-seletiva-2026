import 'fake-indexeddb/auto';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { IDBFactory } from 'fake-indexeddb';
import { ArmazenamentoLocalCifrado } from './armazenamento-local.service';
import { FilaDeExecucoesService } from './fila-de-execucoes.service';
import { RotaBaixada } from './rota-offline.service';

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
      telefoneCidadao: null,
      municipioNome: 'Pouso Alegre',
      bairro: 'Centro',
      rua: 'Rua A',
      numero: '10',
    },
    {
      solicitacaoDeRetiradaId: '55555555-5555-5555-5555-555555555555',
      ordem: 2,
      origemDaOrdem: 'Sugerida',
      ativa: false,
      nomeCidadao: 'Bruno',
      telefoneCidadao: null,
      municipioNome: 'Pouso Alegre',
      bairro: 'Centro',
      rua: 'Rua B',
      numero: '20',
    },
  ],
};

const QUANTIDADES = [{ tipoResiduoId: '66666666-6666-6666-6666-666666666666', quantidade: 3 }];

describe('FilaDeExecucoesService', () => {
  let servico: FilaDeExecucoesService;
  let armazenamento: ArmazenamentoLocalCifrado;

  beforeEach(() => {
    globalThis.indexedDB = new IDBFactory();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    servico = TestBed.inject(FilaDeExecucoesService);
    armazenamento = TestBed.inject(ArmazenamentoLocalCifrado);
  });

  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('grava a execução pendente com chave gerada no dispositivo', async () => {
    await armazenamento.salvarRota(ROTA);

    const resultado = await servico.registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: QUANTIDADES,
    });

    expect(resultado.situacao).toBe('pendente');
    expect(servico.pendentes()).toBe(1);
    const [execucao] = servico.execucoes();
    expect(execucao.chaveSincronizacao).toMatch(/^[0-9a-f-]{36}$/);
    expect(execucao.rotaId).toBe(ROTA.id);
    expect(execucao.versaoDaRota).toBe(ROTA.versao);
    expect(execucao.quantidades).toEqual(QUANTIDADES);
  });

  it('mantém a mesma chave entre tentativas e não duplica a execução', async () => {
    await armazenamento.salvarRota(ROTA);
    const chave = '77777777-7777-7777-7777-777777777777';

    const primeira = await servico.registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: QUANTIDADES,
      chaveSincronizacao: chave,
    });
    const segunda = await servico.registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: QUANTIDADES,
      chaveSincronizacao: chave,
    });

    expect(primeira.situacao).toBe('pendente');
    expect(segunda.situacao).toBe('pendente');
    expect(servico.pendentes()).toBe(1);
    expect(servico.execucoes()[0].chaveSincronizacao).toBe(chave);
  });

  it('recusa localmente a retirada que não pertence à rota baixada', async () => {
    await armazenamento.salvarRota(ROTA);

    const resultado = await servico.registrarExecucao({
      solicitacaoDeRetiradaId: '88888888-8888-8888-8888-888888888888',
      quantidades: QUANTIDADES,
    });

    expect(resultado.situacao).toBe('fora-da-rota');
    expect(servico.pendentes()).toBe(0);
  });

  it('recusa a execução quando não há rota baixada', async () => {
    const resultado = await servico.registrarExecucao({
      solicitacaoDeRetiradaId: '44444444-4444-4444-4444-444444444444',
      quantidades: QUANTIDADES,
    });

    expect(resultado.situacao).toBe('sem-rota');
    expect(servico.pendentes()).toBe(0);
  });
});
