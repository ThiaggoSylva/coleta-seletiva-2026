# PR — F10: impacto, transparência e verificação

## Resumo

Entrega da F10 em um único PR para a `main`: papel Administrador da plataforma, fatores de impacto
globais e versionados, estimativa por período, transparência pública opcional e verificação de
organizações com selo e prioridade. A spec foi consolidada em
`openspec/specs/impacto-e-verificacao/spec.md` e esta mudança foi arquivada.

Este documento registra a rastreabilidade e o fechamento da entrega.

## Rastreabilidade

Fontes: PRD `docs/prd-desafios.md` §7.2–§7.4, §8, §9 e §12.5 (RF-17–RF-22, RN-09, RN-10, RNF-06,
RNF-07, CA-08–CA-10); TDD `docs/tdd.md` (DT-30–DT-32) e seção 15; SDD em
`openspec/changes/archive/2026-12-13-f10-impacto-verificacao`.

| Item | Onde está | Verificação |
| --- | --- | --- |
| RF-17 — fatores globais versionados | `FatorImpacto`, `FatoresDeImpactoService`, `FatoresController` | `FatorDeImpactoTests`, `ImpactoEVerificacaoApiTests` |
| RF-18 — estimativa com fonte e versão | `CalculadoraDeImpacto`, `ImpactoController` | `ImpactoEVerificacaoApiTests` |
| RF-19 — transparência pública opcional | `Organizacao.ImpactoPublico`, `TransparenciaController`, telas `/transparencia` | `ImpactoEVerificacaoApiTests`, E2E `roadmap.spec.ts` |
| RF-20/RF-21 — verificação com motivo e auditoria | `VerificacaoOrganizacao`, `VerificacoesDeOrganizacoesService`, `VerificacoesHandlers` | `VerificacaoDaOrganizacaoTests`, `ImpactoEVerificacaoApiTests` |
| RF-22 — selo e prioridade | `OrganizacoesPublicasService`, busca de pontos | `ImpactoEVerificacaoApiTests` |
| RF-24 — placeholder removido | catálogo de "em breve" no backend e no frontend | testes de frontend, E2E `roadmap.spec.ts` |
| RN-09/RN-10 | cálculo por registro e verificação append-only | domínio, aplicação e integração |
| RNF-06/RNF-07 | isolamento, ausência de PII e estimativa rotulada | `ImpactoEVerificacaoApiTests` |
| CA-08–CA-10 | fluxo da plataforma, transparência e consulta pública | integração + E2E |
| DT-30–DT-32 | fatores, verificação e escopo global | entregas do PR #42 |

## PR da F10

| Entrega | PR |
| --- | --- |
| F10 completa (docs, backend, frontend e correções de CI) | [#42](https://github.com/ThiaggoSylva/coleta-seletiva-2026/pull/42) |

O merge da F10 na `main` foi o commit `486fda2`, com os seis checks verdes: backend, integração,
frontend, E2E, vulnerabilidades e segredos, e detecção de E2E.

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

- Os fatores usados no produto ainda precisam de fonte validada antes de publicar números reais; a
  estimativa é sempre rotulada e não é certificação.
- A auditoria da verificação é global, porque o ator da plataforma não pertence à organização. A
  organização afetada fica no registro e no campo alterado.
- O deploy da v2 no MonsterASP.NET (DT-33) continua um gate operacional separado e fora desta
  entrega.
