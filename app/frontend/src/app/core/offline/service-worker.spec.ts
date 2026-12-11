import { vi } from 'vitest';

let CODIGO = '';

beforeAll(async () => {
  // Caminho montado em tempo de execução para não exigir tipos do Node no app.
  const moduloFs = (await import('node:' + 'fs')) as {
    readFileSync: (caminho: string, codificacao: 'utf8') => string;
  };
  CODIGO = moduloFs.readFileSync('public/sw.js', 'utf8');
});

interface EscopoFalso {
  addEventListener: (tipo: string, tratador: (evento: EventoFalso) => void) => void;
}

interface EventoFalso {
  request?: { method: string; mode: string; url: string };
  respondWith: ReturnType<typeof vi.fn>;
  waitUntil: ReturnType<typeof vi.fn>;
}

function montarServicoWorker(fetchFalso: () => Promise<Response>): {
  disparar: (tipo: string, evento: EventoFalso) => void;
  cacheDoAppShell: ReturnType<typeof vi.fn>;
} {
  const tratadores = new Map<string, (evento: EventoFalso) => void>();
  const cacheDoAppShell = vi.fn(() => Promise.resolve(undefined));

  const escopo = {
    location: { origin: 'https://coleta.test' },
    addEventListener: (tipo: string, tratador: (evento: EventoFalso) => void) => {
      tratadores.set(tipo, tratador);
    },
    skipWaiting: vi.fn(() => Promise.resolve()),
    clients: { claim: vi.fn(() => Promise.resolve()) },
  };

  const caches = {
    open: vi.fn(() =>
      Promise.resolve({ addAll: () => Promise.resolve(), put: () => Promise.resolve() }),
    ),
    match: cacheDoAppShell,
    keys: () => Promise.resolve<string[]>([]),
    delete: () => Promise.resolve(true),
  };

  new Function('self', 'caches', 'fetch', CODIGO)(escopo, caches, fetchFalso);

  return {
    disparar: (tipo, evento) => tratadores.get(tipo)?.(evento),
    cacheDoAppShell,
  };
}

describe('service worker', () => {
  it('nunca intercepta chamadas de /api', () => {
    const { disparar } = montarServicoWorker(() => Promise.resolve(new Response('')));
    const evento: EventoFalso = {
      request: { method: 'GET', mode: 'cors', url: 'https://coleta.test/api/v1/rotas/1' },
      respondWith: vi.fn(),
      waitUntil: vi.fn(),
    };

    disparar('fetch', evento);

    expect(evento.respondWith).not.toHaveBeenCalled();
  });

  it('serve o app shell em cache quando a navegação está sem rede', async () => {
    const { disparar, cacheDoAppShell } = montarServicoWorker(() =>
      Promise.reject(new Error('offline')),
    );
    cacheDoAppShell.mockResolvedValue(new Response('app shell'));
    const evento: EventoFalso = {
      request: { method: 'GET', mode: 'navigate', url: 'https://coleta.test/coletor' },
      respondWith: vi.fn(),
      waitUntil: vi.fn(),
    };

    disparar('fetch', evento);

    expect(evento.respondWith).toHaveBeenCalledTimes(1);
    const resposta = await evento.respondWith.mock.calls[0][0];
    expect(await resposta.text()).toBe('app shell');
    expect(cacheDoAppShell).toHaveBeenCalledWith('/index.html');
  });

  it('versiona o cache do app shell e limpa caches antigos na ativação', () => {
    expect(CODIGO).toContain('coleta-seletiva-app-shell-${VERSAO_DO_APP_SHELL}');
    expect(CODIGO).toContain("addEventListener('activate'");
    expect(CODIGO).toContain('caches.delete');
  });
});
