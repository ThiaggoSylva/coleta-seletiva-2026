# Design

## Context

A v1 já tem `SolicitacaoDeRetirada` com `EstadoSolicitacao` (Solicitada, Agendada, Coletada,
NaoRealizada, Recusada, Cancelada), execução transacional de volume em
`POST /api/v1/retiradas/{id}/executar`, isolamento por `OrganizacaoId`, papéis
`Administrador`, `Operador` e `Cidadao` em `Domain/Identidade/Papeis`, notificações internas em
`Notificacao` e SPA Angular com rotas lazy por área. A F9 acrescenta o papel Coletor, a rota e o
caminho offline. Veja `docs/prd-desafios.md` §7.2–§7.4 e §9, e `docs/tdd.md` DT-27–DT-29.

## Goals / Non-Goals

**Goals:**

- Rota determinística por organização, data e período, com ordem por vizinho mais próximo.
- Execução offline com chave única por operação e sincronização idempotente em lote.
- Conflito nunca aplicado automaticamente e sempre visível ao coletor.
- Dados locais cifrados, com expiração e remoção no logout.
- Coletor isolado às próprias rotas, mesmo conhecendo identificadores de outra organização.

**Non-Goals:**

- Otimização exata de rota, navegação, rastreamento contínuo ou telemetria de deslocamento.
- Offline para retiradas que não estejam na rota atribuída ao coletor.
- Novo estado em `EstadoSolicitacao` ou alteração da regra de execução da v1.
- Impacto, verificação de organizações e administrador da plataforma (F10).

## Decisions

### D1 — Papel Coletor na identidade existente

`Papeis.Coletor = "Coletor"`, com policy `somente-coletor` em `PoliticasDeAcesso` e vínculo à
organização pelo mesmo mecanismo de tenant já usado por Administrador e Operador. A gestão de contas
de Coletor fica sob `somente-administrador`. Motivo: reutiliza Identity, policies e `TenantContext`
sem criar segundo modelo de usuário. Alternativa (tabela paralela de coletores) foi descartada por
duplicar autenticação e isolamento.

### D2 — Rota e RotaItem com versão e vínculo ativo único

`Rota` (OrganizacaoId, DataLocal, PeriodoDeRetirada, ColetorUsuarioId, Estado, Versao) e `RotaItem`
(RotaId, SolicitacaoDeRetiradaId, Ordem, OrigemDaOrdem). O estado da rota tem transições fechadas:
Planejada → EmAndamento → Concluida; Planejada ou EmAndamento → Cancelada. Um índice único filtrado
garante no máximo uma rota ativa por retirada e `Versao` (rowversion) protege reordenação e
sincronização concorrentes. Motivo: RN-06 exige pertencimento único, e a versão permite detectar
conflito de escrita sem lock longo.

### D3 — Ordem por vizinho mais próximo

A ordem sugerida parte do primeiro item escolhido pelo operador (ou do primeiro item adicionado) e
aplica vizinho mais próximo por distância Haversine sobre as coordenadas do ponto da retirada.
Retiradas sem coordenadas vão ao final, marcadas. Desempate por `SolicitacaoDeRetiradaId` para
determinismo. `OrigemDaOrdem` registra se a ordem é sugerida ou manual, preservando a reordenação
manual (RF-12; RN-05). Motivo: heurística simples, testável e previsível. Alternativa (rota ótima)
foi descartada por custo e por não ser prometida no PRD.

### D4 — Atualização por mudança de retirada

Reagendar ou cancelar uma retirada que pertence a rota ativa ajusta os itens, incrementa `Versao` e
cria `Notificacao` para o coletor atribuído. Se a retirada sai da janela, o item é removido da rota;
se a rota ficar sem itens, permanece como está e a tela indica vazio. Motivo: RF-13 e DT-28 exigem que
a rota reflita o servidor e o coletor seja avisado.

### D5 — PWA sem cache de resposta autenticada

A área do coletor recebe manifest e service worker com app shell versionado. O service worker nunca
cacheia `/api`; a rota baixada vem de IndexedDB cifrado. A instalação é opcional e a área web continua
funcional sem ela. Motivo: DT-27 e RNF-05; cache de API exporia dados de rota a outro usuário do mesmo
dispositivo.

### D6 — IndexedDB cifrado com chave não exportável

`idb` guarda apenas a rota baixada, a fila de execuções e metadados (versão, expiração, contador).
Os registros são cifrados com AES-GCM; a `CryptoKey` é gerada como não exportável e mantida em store
separada do mesmo banco. Expiração configurável (valor inicial 12 horas) apaga os dados vencidos.
Logout executa `deleteDatabase` e descarta a chave. Motivo: RNF-05 e DT-27; sem chave exportável, um
dump do IndexedDB não decifra os dados.

### D7 — Execução offline com chave por operação

Cada execução recebe `ChaveSincronizacao` (GUID) gerada no dispositivo antes da gravação local, junto
de retirada, quantidades por tipo, instante local e versão da rota baixada. A chave é estável entre
tentativas; repetir a mesma chave nunca cria segundo volume. Motivo: RN-07 e DT-29.

### D8 — Sincronização em lote reusando a execução da v1

`POST /api/v1/coletor/sincronizacoes` recebe a lista de execuções pendentes e processa item por item,
cada um em sua transação, chamando o mesmo caso de uso de execução de retirada da v1. A idempotência é
persistida em `ChaveDeSincronizacao` com índice único (escopo organização): chave já vista devolve
`aplicado` sem nova gravação. Resultado por item: `aplicado`, `conflito` ou `erro` com motivo. Conflito
ocorre quando a retirada está Cancelada, Recusada, Coletada, foi reagendada para outra data/período ou
não pertence mais à rota ativa do coletor; nesse caso nada é aplicado, a execução permanece no
dispositivo e a decisão é do Coletor. Motivo: RN-08 e DT-29; reusar a execução evita duas regras de
volume.

### D9 — Interface com estado de rede explícito

A área do coletor mostra estado online/offline, quantidade de pendências e resultado por item após
sincronizar, com alvos de toque adequados e foco visível (RNF-08; CA-11).

### D10 — Remoção do placeholder da F9

O módulo `rotas-coletor` sai do `CatalogoDePlaceholders` e a rota `/em-breve/rotas-coletor` é
substituída pela área real, conforme a regra do F12 (sem redirecionamento silencioso).

## Risks / Trade-offs

- [Heurística de rota não ótima] → ordem é sugestão e o operador pode reordenar; documentar no texto
  da tela que não há garantia de ótimo.
- [Conflito mal compreendido na rua] → resultado por item, motivo em português e execução preservada
  até decisão; teste de usabilidade com coletor real antes de produção (PRD §11).
- [Dados locais em dispositivo perdido] → AES-GCM com chave não exportável, expiração e remoção no
  logout; risco residual aceito e registrado no TDD.
- [Service worker obsoleto entre deploys] → app shell versionado e verificação de atualização ao
  abrir; nunca cachear `/api`.
- [Sincronização duplicada em rede instável] → chave única persistida no servidor com índice único e
  resposta idempotente.
- [Escopo grande] → rota e servidor primeiro; offline, PWA e conflitos depois, em commits separados.

## Migration Plan

1. Migration aditiva: `Rota`, `RotaItem` e `ChaveDeSincronizacao`, com índices únicos e
   `rowversion` onde couber. Reversível por contração.
2. Deploy da API com as rotas de coletor e de sincronização; sem segredo novo.
3. Deploy da SPA com manifest e service worker; verificar instalação e ausência de cache de `/api`.
4. Rollback: reverter a migration e o deploy; execuções já aplicadas permanecem como volumes da v1 e
   as pendentes ficam no dispositivo até a próxima sincronização bem-sucedida.

## Open Questions

Nenhuma que altere specs, abordagem ou tarefas. O limite de expiração dos dados locais e o tamanho
máximo do lote de sincronização começam com valores conservadores em configuração e são revisados com
o primeiro uso real.
