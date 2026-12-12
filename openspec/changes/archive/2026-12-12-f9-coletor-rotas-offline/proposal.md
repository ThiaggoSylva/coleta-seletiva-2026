# Proposal

## Why

A v1 opera retiradas pela área web da organização: a equipe vê a fila, agenda e registra a execução
quando volta ao escritório. Na rua isso não funciona. O profissional de campo precisa de uma lista
ordenada do dia, aberta no celular, que continue funcionando em subsolo, área rural ou prédio sem
sinal, e que envie o que foi executado quando a rede voltar — sem duplicar volume, sem perder
quantidade e sem aplicar uma execução que o escritório já cancelou.

Sem esse caminho, a v2 não existe: os critérios CA-06, CA-07 e CA-11 do PRD de desafios seguem
abertos, a organização continua presa ao papel na rua e a plataforma não sai do piloto. Esta mudança
entrega a fase F9: papel Coletor, aplicativo web instalável, montagem e estados de rota, ordem por
proximidade, execução offline e sincronização idempotente com conflitos.

## What Changes

- Criar o papel `Coletor` em `Domain/Identidade/Papeis`, com policy própria e vínculo à organização;
  Administrador cria, edita e inativa contas de Coletor, e o Coletor só enxerga as rotas atribuídas a
  ele (RF-11; RNF-06; DT-27).
- Criar `Rota` e `RotaItem` em `Domain/Entidades`, com estados Planejada, Em andamento, Concluída e
  Cancelada, versão para concorrência e vínculo ativo único por retirada, com configurações EF em
  `Infrastructure/Persistencia/Configuracoes` e migration aditiva e reversível (RF-12; RF-13; RN-06;
  DT-28).
- Montar a rota por organização, data e período, incluindo apenas retiradas Agendadas da janela, com
  ordem sugerida por vizinho mais próximo (Haversine a partir do primeiro item), retiradas sem
  coordenadas ao final e reordenação manual permitida (RF-12; RN-05; DT-28).
- Atualizar a rota quando uma retirada for reagendada ou cancelada, notificando o coletor pela
  infraestrutura de `Notificacao` já existente (RF-13; RN-06).
- Entregar a área do Coletor como PWA instalável: manifest, service worker com app shell versionado,
  nunca cacheando respostas autenticadas de `/api` (RF-14; DT-27).
- Guardar os dados da rota baixada em IndexedDB via `idb`, cifrados com AES-GCM e chave não exportável
  mantida no dispositivo, com expiração e remoção total no logout (RNF-05; DT-27).
- Registrar execuções offline com chave única gerada no dispositivo por operação, em fila local
  (RF-15; RN-07; DT-29).
- Sincronizar a fila em lote ao reconectar, uma única vez por chave, com resultado por item
  (aplicado, conflito, erro) e conflito preservado no dispositivo até decisão do Coletor (RF-16;
  RN-07; RN-08; DT-29).
- Exibir estado offline e contador de pendências na área do Coletor, com alvos de toque adequados e
  navegação por teclado nas áreas web (RNF-08; CA-11).
- Remover o placeholder `rotas-coletor` do catálogo de "em breve" na mesma mudança, conforme a regra
  do F12 para fases entregues.

## Capabilities

### New Capabilities

- `coletor-rotas-e-offline`: papel Coletor e gestão de coletores, montagem e estados de rota,
  ordenação por proximidade, aplicativo web instalável, armazenamento local cifrado, execução offline
  com chave idempotente e sincronização em lote com conflitos preservados, sob isolamento por
  organização.

### Modified Capabilities

- Nenhuma spec existente muda de requisito. A execução de retirada continua sendo a mesma regra de
  negócio da v1 (gravação atômica dos registros de volume); a sincronização apenas a invoca por outro
  caminho, com chave de idempotência. As policies de Administrador, Operador e Cidadão permanecem como
  estão, e o catálogo de placeholders é ajustado apenas na remoção do módulo `rotas-coletor`.

## Out of Scope

- Aplicativo nativo, publicação em lojas, notificações push e execução offline fora da rota atribuída
  ao coletor.
- Rastreamento contínuo da localização do coletor, telemetria de deslocamento e otimização exata de
  rota (a heurística do vizinho mais próximo é declaradamente simples).
- Mapa turn-by-turn, navegação embutida e cálculo de tempo de deslocamento.
- Impacto estimado, verificação de organizações e administrador da plataforma (F10).
- Alterar a regra de execução de retirada da v1 ou permitir execução de retirada fora de rota ativa
  pelo coletor.
- Novos pacotes além de `idb`; nenhum novo segredo, variável de ambiente ou mudança de tenant.
- Publicar em produção: a entrega termina com PR e publicação manual, e o PWA exige HTTPS, já
  fornecido pelo ambiente de produção.

## Impact

- **Código:** `ColetaSeletiva.Domain` (papel `Coletor`, `Rota`, `RotaItem`, `ChaveDeSincronizacao`),
  `ColetaSeletiva.Application` (casos de uso de coletores, rotas, execução offline e sincronização),
  `ColetaSeletiva.Infrastructure` (configurações EF, migration aditiva, índice único da chave),
  `ColetaSeletiva.Api` (rotas `/api/v1/coletor/*` e `/api/v1/rotas/*`), SPA (área do coletor como PWA,
  service worker, IndexedDB cifrado, telas de rota, execução e conflitos).
- **API:** rotas novas de coletores e rotas de coleta; a sincronização em lote é o único contrato novo
  que grava volume. Nenhuma rota existente muda de contrato ou de autorização.
- **Dados:** migration aditiva com `Rota`, `RotaItem` e a chave de sincronização; sem alteração de
  dados existentes e reversível por contração.
- **Operação:** PWA depende de HTTPS e de cache versionado; logout e expiração apagam dados locais.
  Nenhum segredo novo; nenhuma alteração de plano de hospedagem.
- **Rastreabilidade:** PRD `docs/prd-desafios.md` §7.2 (RF-11–16), §7.3, §7.4 (RN-05–08), §8
  (RNF-05, RNF-06, RNF-08), §9 (CA-06, CA-07, CA-10, CA-11) e §10; TDD `docs/tdd.md` §7 (DT-27,
  DT-28, DT-29), §9 (fase F9) e §14. Specs e tarefas desta mudança.
