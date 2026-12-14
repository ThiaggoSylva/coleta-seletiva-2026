# Proposal

## Why

A F5 entrega o P1 e prepara o piloto. Parte do escopo já está na `main`: ajustes de volume,
exportação CSV sem PII e a transparência pública. Outra parte continua aberta: exclusão de conta
com anonimização (RF-21), TOTP (RNF-01), provedor de mapa definitivo, observabilidade, medição de
desempenho, piloto com organização real e teste de restore.

Sem este registro, o roadmap não distingue o que a F5 já entregou do que ainda bloqueia o piloto.
Os comportamentos entregues já estão descritos nos specs consolidados; esta mudança registra a
fase e mantém as pendências visíveis.

## What Changes

- Registrar a F5 como mudança arquivada, com as tarefas concluídas e as pendentes.
- Apontar cada entrega para o requisito consolidado que já a descreve.
- Registrar os gates abertos do piloto: RF-21, TOTP, mapa, observabilidade, desempenho, piloto,
  restore e política de retenção.

Esta mudança não altera código nem specs. Os requisitos entregues já foram consolidados nos
arquivamentos anteriores; por isso a mudança usa `skip_specs: true`.

## Capabilities

### New Capabilities

Nenhuma. O P1 entregue reutiliza capacidades existentes.

### Modified Capabilities

Nenhuma. `volumes`, `painel-e-relatorios` e `impacto-e-verificacao` já descrevem o que a F5
entregou.

## Out of Scope

- Implementar RF-21 ou TOTP nesta mudança.
- Escolher provedor de mapa, configurar observabilidade, medir desempenho ou executar o piloto.
- Alterar contratos, migrations, telas ou testes existentes.

## Impact

- **Código:** nenhum.
- **API:** nenhuma rota nova.
- **Banco:** nenhuma migration.
- **Documentação:** um registro de fase com pendências explícitas.
- **Rastreabilidade:** RF-16, RF-18, RF-19, RF-21; RNF-01, RNF-04, RNF-06; DT-16, DT-18, DT-23;
  CA-09 completo, CA-10, CA-11 e CA-12.
