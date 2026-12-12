# PR — F9: coletor, rotas e offline

## Resumo

Entrega da F9 em nove grupos, cada um em branch própria com PR para a `main`: papel e gestão de
coletores, rota e ordenação, mudança de retirada e notificação, PWA e dados cifrados, execução
offline, sincronização em lote com conflitos, isolamento e E2E. A spec foi consolidada em
`openspec/specs/coletor-rotas-e-offline/spec.md` e esta mudança foi arquivada.

Este documento registra a rastreabilidade e o fechamento da entrega.

## Rastreabilidade

Fontes: PRD `docs/prd-desafios.md` §7.2–§7.4 e §9 (RF-11–16, RN-05–08, RNF-02/05/06/08,
CA-06/07/10/11); TDD `docs/tdd.md` (DT-27–DT-29); SDD em
`openspec/changes/archive/2026-12-12-f9-coletor-rotas-offline`.

| Item | Onde está | Verificação |
| --- | --- | --- |
| RF-11 — papel Coletor e gestão de contas | `Papeis`, `PoliticasDeAcesso`, `ColetoresController`, telas de equipe | `ColetoresApiTests`, `EquipeApiTests` |
| RF-12 — montagem, ordenação e reordenação da rota | `RotasService`, `RotasController`, `SugestaoDeOrdem` | `RotasApiTests`, testes de domínio da rota |
| RF-13 — mudança de retirada, versão e notificação | `RotasService`, `Notificacao` | `RotasApiTests` |
| RF-14 — PWA, rota baixada e download do coletor | `RotaOfflineService`, `service-worker`, `ColetorController` | specs de componente, `IsolamentoDoColetorApiTests`, E2E `coletor.spec.ts` |
| RF-15 — execução offline com chave | `FilaDeExecucoesService` | `fila-de-execucoes.service.spec.ts`, `rota-do-coletor.page.spec.ts` |
| RF-16 — sincronização em lote e conflito | `SincronizacaoDeExecucoes`, `ColetorController` | `SincronizacaoApiTests`, E2E |
| RN-05–08 | domínio da rota, fila e sincronização | testes de domínio, integração e componente |
| RNF-02/05/06/08 | dados mínimos, cifra, isolamento e toque | `IsolamentoDoColetorApiTests`, `armazenamento-local.service.spec.ts`, `service-worker.spec.ts` |
| CA-06/07/10/11 | fluxo do coletor e isolamento | integração + E2E nos dois projetos |
| DT-27–29 | cifra, rota e sincronização | entregas dos grupos 3 a 8 |

## PRs da F9

| Grupo | PR |
| --- | --- |
| Sincronização em lote e conflitos | [#39](https://github.com/ThiaggoSylva/coleta-seletiva-2026/pull/39) |
| Isolamento e E2E do coletor | [#40](https://github.com/ThiaggoSylva/coleta-seletiva-2026/pull/40) |

Os grupos anteriores entraram pelos PRs #33 a #38. O merge final da F9 na `main` foi o commit
`4ac91bb` (PR #40), com os seis checks verdes.

## Como verificar

```bash
cd app/backend
dotnet build ColetaSeletiva.slnx -c Release
dotnet test tests/ColetaSeletiva.Domain.Tests
dotnet test tests/ColetaSeletiva.Application.Tests
dotnet test tests/ColetaSeletiva.IntegrationTests   # exige Docker + SQL Server
dotnet format ColetaSeletiva.slnx --verify-no-changes --no-restore

cd app/frontend && npm test && npm run build && npm run format:check
cd app/e2e && npm ci && npx playwright test
```

## Observações

- O download do coletor pega a primeira rota não cancelada atribuída a ele. A escolha de rota com
  várias atribuições fica para a F10, se necessário.
- Os tipos de resíduo são guardados com a rota para permitir execução sem rede.
