# Proposal

## Why

A F5 tem dois itens de código ainda abertos: a exclusão de conta de cidadão com
anonimização (RF-21) e o TOTP para contas de organização (RNF-01 P1). Até agora eles
apareciam apenas como tarefas pendentes em `openspec/changes/archive/2026-12-14-f5-p1-e-piloto`,
sem uma capacidade consolidada nem cenários verificáveis. Sem isso, a implementação futura
não tem contrato claro de bloqueio por solicitação aberta, de anonimização que preserva
volumes nem de habilitação, confirmação, recuperação e revogação do segundo fator.

## What Changes

- Criar a capacidade consolidada `exclusao-de-conta-e-segundo-fator`, descrevendo a
  exclusão de conta de cidadão com anonimização (RF-21) e o TOTP para contas de
  organização (RNF-01 P1).
- Registrar a mudança como arquivada, com o escopo e os cenários de aceite, sem
  alterar código, contratos, migrations ou telas.
- Manter explícitas as tarefas de implementação, que ficam para uma mudança futura com
  código.

## Capabilities

### New Capabilities

- `exclusao-de-conta-e-segundo-fator`: exclusão de conta de cidadão com anonimização e
  TOTP para contas de organização.

### Modified Capabilities

Nenhuma. A capacidade é nova e não altera `acesso-e-contas`, que permanece descrevendo
autenticação e perfil.

## Out of Scope

- Implementar a exclusão de conta, a anonimização ou o TOTP.
- Alterar contratos, migrations, telas, testes ou configuração existentes.
- Definir política de retenção, base legal ou cofre de segredos (pertencem à F6).
- Estender o TOTP a cidadãos na v1.

## Impact

- **Código:** nenhum.
- **API:** nenhuma rota nova nesta mudança; o contrato futuro é descrito na spec.
- **Banco:** nenhuma migration.
- **Rastreabilidade:** RF-21; RNF-01, RNF-02, RNF-05; RN-11; CA-11; DT-05, DT-06, DT-07.
- **Fase:** F5 (P1 e piloto).
