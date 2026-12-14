# Tasks

## 1. Spec (esta mudança)

- [x] 1.1 Criar a capacidade consolidada `exclusao-de-conta-e-segundo-fator` com
  requisitos e cenários de RF-21 e TOTP.
- [x] 1.2 Documentar o bloqueio por solicitação aberta e a anonimização que preserva
  volumes e histórico.
- [x] 1.3 Documentar habilitar, confirmar, revogar e recuperar o TOTP, com login por
  segundo fator.

## 2. Pendente — código (RF-21)

- [ ] 2.1 Implementar `DELETE /api/v1/conta` para o cidadão autenticado.
- [ ] 2.2 Verificar a existência de solicitação em Solicitada ou Agendada e bloquear
  com explicação.
- [ ] 2.3 Anonimizar nome, telefone, e-mail e snapshots de solicitação, usando e-mail
  sintético único.
- [ ] 2.4 Desativar a conta e revogar refresh tokens.
- [ ] 2.5 Registrar auditoria sem dados pessoais.
- [ ] 2.6 Garantir que volumes e histórico operacional permaneçam íntegros.

## 3. Pendente — código (TOTP)

- [ ] 3.1 Implementar habilitar, confirmar e revogar o TOTP para contas de organização.
- [ ] 3.2 Gerar e validar códigos de recuperação.
- [ ] 3.3 Exigir segundo fator no login quando o TOTP estiver ativo.
- [ ] 3.4 Garantir que segredos e códigos de recuperação não apareçam em log nem resposta.

## 4. Pendente — testes

- [ ] 4.1 Testes de exclusão: sucesso, bloqueio por solicitação aberta, anonimização,
  preservação de volumes e histórico, negação entre cidadãos.
- [ ] 4.2 Testes de TOTP: habilitar e confirmar, código inválido, login com segundo
  fator, recuperação, revogação, ausência de segredos em log.

## Pendências registradas

- A implementação de RF-21 e TOTP continua pendente; esta mudança cria apenas a spec.
- A política de retenção e a base legal seguem fora do escopo (F6).
