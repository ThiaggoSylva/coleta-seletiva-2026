# exclusao-de-conta-e-segundo-fator Specification

## Purpose

Define a exclusão de conta de cidadão com anonimização (RF-21) e a autenticação em
dois fatores por TOTP para contas de organização (RNF-01 P1), incluindo habilitação,
confirmação, uso no login, recuperação e revogação.

## Requirements

### Requirement: Exclusão de conta de cidadão com anonimização

O sistema SHALL permitir que o cidadão autenticado solicite a exclusão da própria conta.
Antes de anonimizar, o sistema MUST verificar solicitação em Solicitada ou Agendada e
bloquear com explicação se existir. Caso contrário, SHALL anonimizar nome, telefone,
e-mail e snapshots de endereço/contato por valores neutros, preservando volumes e
histórico. O e-mail anonimizado SHALL ser sintético e único. A conta SHALL ser
desativada. (RF-21; RN-11; CA-11; DT-06, DT-07)

#### Scenario: Exclusão bem-sucedida anonimiza os dados

- **WHEN** o cidadão autenticado solicita a exclusão e não possui solicitação em
  Solicitada ou Agendada
- **THEN** o sistema anonimiza nome, telefone, e-mail e snapshots das solicitações, desativa
  a conta e preserva volumes e histórico operacional

#### Scenario: Exclusão bloqueada por solicitação aberta

- **WHEN** o cidadão possui pelo menos uma solicitação em Solicitada ou Agendada
- **THEN** o sistema rejeita a exclusão com explicação e não altera dados nem conta

#### Scenario: E-mail anonimizado preserva unicidade

- **WHEN** a anonimização é executada
- **THEN** o e-mail resultante é sintético e único na plataforma

#### Scenario: Volumes permanecem após a exclusão

- **WHEN** a conta é excluída
- **THEN** os registros de volume e o histórico operacional permanecem íntegros e sem
  identificação do cidadão

#### Scenario: Organização não vê dados pessoais após a exclusão

- **WHEN** a organização consulta solicitações do cidadão excluído
- **THEN** nome, telefone e endereço não são exibidos

#### Scenario: Cidadão não pode excluir conta de outro

- **WHEN** um cidadão tenta excluir conta diferente da própria
- **THEN** o sistema responde 403 e não executa a operação

#### Scenario: Conta excluída não autentica

- **WHEN** a conta anonimizada tenta entrar
- **THEN** a autenticação é negada

#### Scenario: Auditoria não contém dados pessoais

- **WHEN** a exclusão é executada
- **THEN** o registro de auditoria contém organização, ator, ação, entidade e momento,
  sem nome, telefone, e-mail ou endereço

### Requirement: TOTP para contas de organização

Contas de organização (Administrador, Operador, Coletor) SHALL poder habilitar TOTP.
O sistema SHALL gerar segredo e URI de provisionamento e exigir confirmação com código
válido antes de ativar. Com TOTP ativo, o login SHALL exigir código TOTP ou código de
recuperação válido. O sistema SHALL permitir revogar o TOTP e regenerar códigos de
recuperação, invalidando os anteriores. Cidadãos não usam TOTP na v1. (RNF-01; CA-02;
DT-05)

#### Scenario: Habilitar TOTP gera segredo e URI

- **WHEN** uma conta de organização solicita habilitar o TOTP
- **THEN** o sistema gera um segredo e devolve a URI de provisionamento, sem ativar o
  segundo fator

#### Scenario: Confirmação ativa o TOTP

- **WHEN** a conta informa um código TOTP válido para o segredo pendente
- **THEN** o sistema ativa o TOTP e gera códigos de recuperação

#### Scenario: Código inválido não ativa o TOTP

- **WHEN** a conta informa um código TOTP inválido na confirmação
- **THEN** o sistema rejeita a ativação e mantém o TOTP inativo

#### Scenario: Login exige segundo fator com TOTP ativo

- **WHEN** uma conta com TOTP ativo informa credenciais válidas
- **THEN** o sistema exige código TOTP ou código de recuperação antes de emitir a sessão

#### Scenario: Código TOTP válido conclui o login

- **WHEN** a conta informa código TOTP válido no segundo fator
- **THEN** o sistema emite a sessão normalmente

#### Scenario: Código inválido no segundo fator nega a sessão

- **WHEN** a conta informa código TOTP ou de recuperação inválido
- **THEN** o sistema nega a sessão sem revelar qual fator falhou

#### Scenario: Código de recuperação consome o código

- **WHEN** a conta usa um código de recuperação válido no login
- **THEN** o sistema emite a sessão e invalida aquele código de recuperação

#### Scenario: Revogação desativa o TOTP

- **WHEN** a conta solicita revogar o TOTP
- **THEN** o sistema desativa o segundo fator e remove os códigos de recuperação

#### Scenario: Regeneração invalida códigos anteriores

- **WHEN** a conta regenera os códigos de recuperação
- **THEN** os códigos anteriores deixam de valer e os novos são exibidos uma única vez

#### Scenario: Segredo não aparece em log nem resposta após ativação

- **WHEN** o TOTP está ativo
- **THEN** nenhuma resposta ou log contém o segredo ou os códigos de recuperação

#### Scenario: Cidadão não habilita TOTP

- **WHEN** uma conta de cidadão tenta habilitar o TOTP
- **THEN** o sistema rejeita a operação por não se aplicar ao papel
