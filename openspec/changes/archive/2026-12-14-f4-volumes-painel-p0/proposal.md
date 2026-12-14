# Proposal

## Why

A F4 fecha o P0 da v1: recebimentos em ponto, painel, séries e relatórios sobre todos os
registros de volume. O código foi entregue junto da F3 (PR que criou retiradas, volumes e
relatórios), mas a fase não teve registro próprio no OpenSpec. Sem esse registro, o roadmap
não mostra onde o P0 foi concluído nem quais cenários provam o critério de saída da fase.

## What Changes

- Registrar a F4 como mudança arquivada, com a rastreabilidade RF-15, RF-17, RF-22, RN-05–RN-07
  e DT-08, DT-16.
- Acrescentar aos specs consolidados os cenários de aceitação que provam o P0: o recebimento em
  ponto entra no painel, e o painel e o relatório cobrem retiradas, recebimentos e ajustes.
- Marcar as tarefas da fase como concluídas, apontando os artefatos já existentes.

Esta mudança não altera código. Os contratos, a migration e as telas da F4 já estão na `main` e
descritos em `openspec/specs/volumes` e `openspec/specs/painel-e-relatorios`.

## Capabilities

### New Capabilities

Nenhuma. As capacidades da F4 já foram consolidadas no arquivamento da F3.

### Modified Capabilities

- `volumes`: cenário de ponta a ponta entre recebimento em ponto e painel.
- `painel-e-relatorios`: cenários que comprovam a cobertura de todos os registros de volume.

## Out of Scope

- Ajustes de volume (RF-16), CSV (RF-18), transparência (RF-19), exclusão de conta (RF-21) e
  TOTP: pertencem à F5.
- Piloto com organização real, metas de desempenho, restore e produção: pertencem à F5 e à F6.
- Alterar contratos, migrations, telas ou testes existentes.

## Impact

- **Código:** nenhum.
- **API:** nenhuma rota nova; o registro cita `POST /api/v1/volumes/recebimentos`,
  `GET /api/v1/painel/resumo`, `GET /api/v1/painel/serie` e
  `GET /api/v1/relatorios/volumes.csv`.
- **Banco:** nenhuma migration.
- **Documentação:** um registro de fase e dois specs consolidados ampliados.
- **Rastreabilidade:** RF-15 (recebimento), RF-17, RF-22; RN-05–RN-07; DT-08, DT-16;
  CA-09 (sem ajuste) e CA-10 (painel).
