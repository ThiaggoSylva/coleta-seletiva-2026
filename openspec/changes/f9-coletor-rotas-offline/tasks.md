# Tasks

## 1. Revisão do planejamento (gate F9)

- [ ] 1.1 Validar a mudança com `openspec validate f9-coletor-rotas-offline --strict` e revisar proposal, specs, design e tasks com a equipe; registrar o resultado antes de tocar em código (RF-11–16; RN-05–08; CA-06, CA-07, CA-11; DT-27–DT-29).

## 2. Papel Coletor e gestão de coletores

- [x] 2.1 Adicionar `Coletor` em `Papeis`, a policy `somente-coletor` em `PoliticasDeAcesso` e o vínculo à organização no mesmo modelo de tenant; verificar com teste de autorização que Coletor, Operador e Cidadão recebem 403 nas rotas de gestão (RF-11; RNF-06; CA-10; DT-27).
- [x] 2.2 Implementar criação, edição e inativação de contas de Coletor pelo Administrador, com auditoria e bloqueio imediato da conta inativada; verificar com testes de integração de sucesso, e-mail duplicado e inativação com sessão aberta (RF-11; RNF-06; CA-10).
- [x] 2.3 Expor as rotas de gestão de coletores e a listagem de coletores da organização; verificar com testes de integração por papel e com asserção no documento OpenAPI (RF-11; DT-27).

## 3. Rota: domínio e persistência

- [x] 3.1 Criar `Rota` e `RotaItem` em `Domain/Entidades` com `EstadoDaRota`, `PeriodoDeRetirada`, `Ordem`, `OrigemDaOrdem`, `Versao` e transições fechadas; verificar com teste unitário de cada transição válida e inválida (RF-12; RF-13; RN-06; DT-28).
- [x] 3.2 Criar `IEntityTypeConfiguration<Rota>` e `IEntityTypeConfiguration<RotaItem>` com índice único filtrado de rota ativa por retirada e `rowversion` na versão; verificar com `dotnet build` e inspeção da migration gerada (RN-06; DT-28).
- [x] 3.3 Gerar migration aditiva e reversível com as duas tabelas e os índices; verificar aplicação e reversão em SQL real (DT-28).

## 4. Montagem, ordenação e estados

- [x] 4.1 Implementar a montagem da rota por organização, data e período com apenas retiradas Agendadas elegíveis; verificar com teste de integração que retiradas de outra data, período, estado ou organização não entram (RF-12; RN-06; CA-07).
- [x] 4.2 Implementar a sugestão de ordem por vizinho mais próximo (Haversine) com desempate determinístico e retiradas sem coordenadas ao final; verificar com teste unitário de coordenadas fixas e de ausência de coordenadas (RN-05; CA-07).
- [x] 4.3 Implementar reordenação manual e atribuição de coletor com proteção por versão; verificar com testes de integração de ordem preservada e de conflito de versão (RF-12; DT-28).
- [x] 4.4 Implementar as transições de estado da rota e a recusa de transição inválida; verificar com testes de integração por estado (RF-13; RN-06; CA-07).
- [x] 4.5 Recusar retirada que já pertença a outra rota ativa, com 409 sem alterar a rota existente; verificar com teste de integração de concorrência (RN-06; CA-07).

## 5. Atualização por mudança de retirada e notificação

- [x] 5.1 Ajustar a rota ativa quando a retirada for reagendada ou cancelada, incrementando a versão e removendo o item quando sair da janela; verificar com testes de integração de reagendamento e cancelamento (RF-13; RN-06; CA-07).
- [x] 5.2 Notificar o coletor atribuído pela infraestrutura de `Notificacao` na mudança de retirada e na alteração da rota; verificar com teste de integração da notificação criada (RF-13; CA-07).
- [x] 5.3 Remover o módulo `rotas-coletor` do catálogo de placeholders e substituir a rota `/em-breve/rotas-coletor` pela área real; verificar com testes de integração e de componente que o catálogo não lista o módulo (F12; RF-14).

## 6. PWA e dados locais cifrados

- [x] 6.1 Configurar manifest e service worker com app shell versionado, sem cache de respostas autenticadas de `/api`; verificar com teste do service worker e inspeção do cache em build de produção (RF-14; RNF-05; DT-27).
- [x] 6.2 Implementar o armazenamento local com `idb` cifrado em AES-GCM, chave não exportável em store separada e expiração configurável; verificar com teste unitário de cifra, expiração e impossibilidade de exportar a chave (RNF-05; CA-06; DT-27).
- [x] 6.3 Implementar o download da rota para uso offline e a remoção de banco e chave no logout; verificar com teste de componente que a rota abre sem rede e que o logout apaga os dados (RF-14; RNF-05; CA-06).

## 7. Execução offline

- [ ] 7.1 Implementar o registro local de execução com quantidades por tipo, instante local e `ChaveSincronizacao` gerada antes da gravação; verificar com teste unitário de chave estável entre tentativas (RF-15; RN-07; CA-06).
- [ ] 7.2 Recusar localmente execução de retirada fora da rota baixada; verificar com teste de componente (RF-15; RN-06; CA-06).
- [ ] 7.3 Exibir estado online/offline, contador de pendências e alvos de toque adequados na área do coletor; verificar com teste de componente e inspeção de acessibilidade (RNF-08; CA-11).

## 8. Sincronização em lote e conflitos

- [ ] 8.1 Criar `ChaveDeSincronizacao` com índice único por organização e persistir a chave aplicada na mesma transação da execução; verificar com teste de integração de reenvio da mesma chave (RN-07; DT-29; CA-06).
- [ ] 8.2 Implementar `POST /api/v1/coletor/sincronizacoes` processando item por item, reusando a execução de retirada da v1 e devolvendo resultado por item; verificar com teste de integração de lote misto (RF-16; RN-07; DT-29; CA-06).
- [ ] 8.3 Classificar como conflito as retiradas canceladas, recusadas, coletadas, reagendadas ou fora da rota ativa, sem aplicar nada; verificar com testes de integração de cada motivo (RN-08; RF-16; CA-06).
- [ ] 8.4 Manter conflitos no dispositivo até decisão explícita do coletor, sem descarte automático; verificar com teste de componente de fila com conflito (RN-08; CA-06).
- [ ] 8.5 Exibir resultado por item após sincronizar, com motivo em português e ação para revisar conflitos; verificar com teste de componente (RF-16; RNF-08; CA-06).

## 9. Isolamento, testes e entrega

- [ ] 9.1 Cobrir isolamento do coletor às próprias rotas e à própria organização, com identificadores conhecidos, em listagem, download, execução e sincronização; verificar com testes de integração 404 e ausência de vazamento (RNF-06; CA-10).
- [ ] 9.2 Cobrir ausência de dados pessoais de cidadãos em log, resposta e store local além do necessário à rota; verificar com teste que falha se surgir campo não previsto (RNF-02; RNF-05).
- [ ] 9.3 Estender a suíte E2E com o fluxo do coletor em viewport de celular: baixar rota, executar, sincronizar e ver conflito; verificar com `npx playwright test` nos dois projetos (RF-14–16; CA-06; CA-11).
- [ ] 9.4 Executar `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, `npm test`, `npm run build` e `npm run format:check`, registrando os resultados e a ausência de regressão (CA-06, CA-07, CA-11).
- [ ] 9.5 Revisar o diff em relação à `main` para confirmar ausência de segredo, dado pessoal, dependência não autorizada e alteração de contrato existente; verificar com inspeção do diff (RNF-06; DT-27).
- [ ] 9.6 Conferir a rastreabilidade RF-11–16, RN-05–08, RNF-05/06/08, CA-06/07/10/11, DT-27–29 e F9, com matriz no PR (F9).

## Workflow follow-up

- Abrir PR da branch `feat/f9-coletor-rotas-offline` para `main` usando `.github/pull_request_template.md`, após as verificações e aprovações exigidas.
- Integrar na `main` somente por meio do PR, respeitando revisões, checks e proteções da branch.
- Arquivar a mudança OpenSpec após a entrega, consolidando a spec em `openspec/specs/coletor-rotas-e-offline/spec.md`.
