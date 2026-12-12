import 'fake-indexeddb/auto';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { IDBFactory } from 'fake-indexeddb';
import { firstValueFrom } from 'rxjs';
import { RotaBaixada, RotaOfflineService } from './rota-offline.service';

const ROTA: Omit<RotaBaixada, 'baixadaEm'> = {
  id: '22222222-2222-2222-2222-222222222222',
  data: '2026-12-12',
  periodo: 'Manha',
  coletorUsuarioId: '33333333-3333-3333-3333-333333333333',
  estado: 'Planejada',
  versao: 'AAAAAAAAB9E=',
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

describe('RotaOfflineService', () => {
  let servico: RotaOfflineService;
  let http: HttpTestingController;

  beforeEach(() => {
    globalThis.indexedDB = new IDBFactory();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    servico = TestBed.inject(RotaOfflineService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('baixa a rota e a mantém disponível sem novas chamadas de rede', async () => {
    const promessa = firstValueFrom(servico.baixarRota(ROTA.id));
    http.expectOne(`/api/v1/rotas/${ROTA.id}`).flush(ROTA);
    const baixada = await promessa;

    expect(baixada.itens.length).toBe(1);

    // Sem requisições pendentes: a leitura seguinte vem só do dispositivo.
    const local = await servico.obterRotaBaixada();
    expect(local?.id).toBe(ROTA.id);
    expect(local?.itens[0].nomeCidadao).toBe('Ana Silva');
    expect(local?.baixadaEm).toBeTruthy();
  });

  it('guarda no dispositivo apenas os campos previstos da rota', async () => {
    const promessa = firstValueFrom(servico.baixarRotaDoColetor());
    http.expectOne((requisicao) => requisicao.url === '/api/v1/coletor/rotas').flush([ROTA]);
    http.expectOne(`/api/v1/coletor/rotas/${ROTA.id}`).flush(ROTA);
    http
      .expectOne('/api/v1/publico/tipos')
      .flush([{ id: '66666666-6666-6666-6666-666666666666', nome: 'Papel', unidade: 'kg' }]);
    await promessa;

    const local = await servico.obterRotaBaixada();
    expect(Object.keys(local ?? {}).sort()).toEqual(
      [
        'id',
        'data',
        'periodo',
        'coletorUsuarioId',
        'estado',
        'versao',
        'itens',
        'baixadaEm',
        'tipos',
      ].sort(),
    );
    expect(Object.keys(local?.itens[0] ?? {}).sort()).toEqual(
      [
        'solicitacaoDeRetiradaId',
        'ordem',
        'origemDaOrdem',
        'ativa',
        'nomeCidadao',
        'telefoneCidadao',
        'municipioNome',
        'bairro',
        'rua',
        'numero',
      ].sort(),
    );
    expect(local?.tipos).toEqual([
      { id: '66666666-6666-6666-6666-666666666666', nome: 'Papel', unidade: 'kg' },
    ]);
  });

  it('apaga os dados locais quando a sessão termina', async () => {
    const promessa = firstValueFrom(servico.baixarRota(ROTA.id));
    http.expectOne(`/api/v1/rotas/${ROTA.id}`).flush(ROTA);
    await promessa;

    await servico.limparDadosLocais();

    expect(await servico.obterRotaBaixada()).toBeNull();
  });
});
