import 'fake-indexeddb/auto';
import { TestBed } from '@angular/core/testing';
import { IDBFactory } from 'fake-indexeddb';
import { openDB } from 'idb';
import { ArmazenamentoLocalCifrado, EXPIRACAO_DOS_DADOS_MS } from './armazenamento-local.service';

const ROTA = { id: 'rota-1', nomeCidadao: 'Ana Silva', itens: [{ ordem: 1 }] };

async function abrirBancoCru() {
  return openDB('coleta-seletiva-coletor');
}

async function nomesDosBancos(): Promise<string[]> {
  const bancos = await indexedDB.databases();
  return bancos.map((banco) => banco.name ?? '');
}

describe('ArmazenamentoLocalCifrado', () => {
  function criarServico(expiracaoMs = 60_000): ArmazenamentoLocalCifrado {
    TestBed.configureTestingModule({
      providers: [{ provide: EXPIRACAO_DOS_DADOS_MS, useValue: expiracaoMs }],
    });

    return TestBed.inject(ArmazenamentoLocalCifrado);
  }

  beforeEach(() => {
    globalThis.indexedDB = new IDBFactory();
  });

  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('guarda a rota e devolve o mesmo conteúdo na leitura', async () => {
    const servico = criarServico();

    await servico.salvarRota(ROTA);

    expect(await servico.obterRota()).toEqual(ROTA);
  });

  it('mantém os dados em claro fora do IndexedDB e a chave não exportável', async () => {
    const servico = criarServico();
    await servico.salvarRota(ROTA);

    const banco = await abrirBancoCru();
    const registro = await banco.get('dados', 'rota-baixada');
    const chave = await banco.get('chaves', 'chave-da-rota');
    banco.close();

    expect(registro).toBeDefined();
    expect(new TextDecoder().decode(registro.conteudo)).not.toContain('Ana Silva');
    expect(chave?.extractable).toBe(false);
    await expect(crypto.subtle.exportKey('raw', chave)).rejects.toThrow();
  });

  it('apaga os dados quando o prazo de expiração passa', async () => {
    const servico = criarServico(0);
    await servico.salvarRota(ROTA);

    expect(await servico.obterRota()).toBeNull();
    expect(await nomesDosBancos()).not.toContain('coleta-seletiva-coletor');
  });

  it('remove banco e chave ao limpar os dados locais', async () => {
    const servico = criarServico();
    await servico.salvarRota(ROTA);

    await servico.limparTudo();

    expect(await nomesDosBancos()).not.toContain('coleta-seletiva-coletor');
    expect(await servico.obterRota()).toBeNull();
  });
});
