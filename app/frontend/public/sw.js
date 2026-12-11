/* Service worker da área do coletor (RF-14; RNF-05; DT-27).
 * - App shell versionado: o nome do cache muda a cada versão publicada.
 * - Nunca cacheia /api: respostas autenticadas não podem ficar no cache.
 * - Navegação: rede primeiro, app shell em cache como reserva offline.
 * - Assets estáticos: cache primeiro com revalidação em segundo plano.
 */
const VERSAO_DO_APP_SHELL = 'v1';
const CACHE_DO_APP_SHELL = `coleta-seletiva-app-shell-${VERSAO_DO_APP_SHELL}`;
const CACHE_DE_ASSETS = `coleta-seletiva-assets-${VERSAO_DO_APP_SHELL}`;
const PAGINA_INICIAL = '/index.html';
const APP_SHELL = ['/', PAGINA_INICIAL];

function caminhoDaApi(url) {
  return url.pathname === '/api' || url.pathname.startsWith('/api/');
}

self.addEventListener('install', (evento) => {
  evento.waitUntil(
    caches
      .open(CACHE_DO_APP_SHELL)
      .then((cache) => cache.addAll(APP_SHELL))
      .then(() => self.skipWaiting()),
  );
});

self.addEventListener('activate', (evento) => {
  evento.waitUntil(
    caches
      .keys()
      .then((nomes) =>
        Promise.all(
          nomes
            .filter((nome) => nome !== CACHE_DO_APP_SHELL && nome !== CACHE_DE_ASSETS)
            .map((nome) => caches.delete(nome)),
        ),
      )
      .then(() => self.clients.claim()),
  );
});

self.addEventListener('fetch', (evento) => {
  const requisicao = evento.request;
  const url = new URL(requisicao.url);

  if (requisicao.method !== 'GET' || url.origin !== self.location.origin) {
    return;
  }

  if (caminhoDaApi(url)) {
    return;
  }

  if (requisicao.mode === 'navigate') {
    evento.respondWith(
      fetch(requisicao).catch(() =>
        caches.match(PAGINA_INICIAL).then((resposta) => resposta ?? caches.match('/')),
      ),
    );
    return;
  }

  evento.respondWith(
    caches.open(CACHE_DE_ASSETS).then((cache) =>
      cache.match(requisicao).then((emCache) => {
        const daRede = fetch(requisicao)
          .then((resposta) => {
            if (resposta.ok) {
              cache.put(requisicao, resposta.clone());
            }
            return resposta;
          })
          .catch(() => emCache);

        return emCache ?? daRede;
      }),
    ),
  );
});
