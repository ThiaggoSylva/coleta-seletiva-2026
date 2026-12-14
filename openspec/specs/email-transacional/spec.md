# email-transacional Specification

## Purpose

Define como a plataforma confirma o e-mail do cidadão, envia os avisos dos eventos de retirada,
mantém preferências por evento e permite o cancelamento por link assinado, sem que falha de envio
altere o estado das solicitações (`docs/prd-desafios.md:RF-01–RF-03`; RNF-01; RNF-04).

## Requirements

### Requirement: Confirmação no cadastro

O sistema SHALL enviar um link de confirmação ao cadastrar um cidadão. O token SHALL ser
aleatório, de uso único, armazenado apenas como hash e com expiração configurável (padrão 24 h).
Um pedido de reenvio SHALL invalidar links pendentes anteriores. O cadastro SHALL concluir mesmo
quando o envio falhar, e a mensagem SHALL permanecer na outbox. (RF-01; RNF-01; DT-24)

#### Scenario: Confirmação válida

- **WHEN** um cidadão cadastrado abre o link de confirmação antes da expiração
- **THEN** `EmailConfirmado` passa a verdadeiro e o link deixa de ser aceito novamente

#### Scenario: Link expirado

- **WHEN** o cidadão tenta confirmar com um link expirado
- **THEN** o sistema responde com erro de validação pedindo novo envio e não confirma o e-mail

#### Scenario: Reenvio invalida link anterior

- **WHEN** o cidadão pede novo link de confirmação
- **THEN** o link anterior deixa de ser aceito

### Requirement: E-mails de evento na outbox

Os eventos Agendada, Reagendada, Recusada, Coletada e Não realizada SHALL gerar mensagem na
outbox. A mensagem SHALL ser gravada na mesma transação do evento de negócio, e nenhum envio SHALL
ocorrer dentro da transação. Reprocessar o mesmo evento MUST NOT criar segunda mensagem, pela
chave de idempotência única. Falha de envio MUST NOT alterar a solicitação e SHALL ser registrada
com tentativas e erro. (RF-02; RNF-04; DT-24)

#### Scenario: SMTP indisponível

- **WHEN** o servidor SMTP está fora do ar e uma retirada é agendada
- **THEN** a solicitação permanece Agendada, a mensagem fica pendente e o worker tenta novamente

#### Scenario: E-mail não confirmado

- **WHEN** um cidadão sem e-mail confirmado tem qualquer evento de retirada
- **THEN** nenhuma mensagem é enfileirada para ele

#### Scenario: Evento reprocessado não duplica mensagem

- **WHEN** o mesmo evento de retirada é processado duas vezes
- **THEN** existe apenas uma mensagem na outbox para ele

### Requirement: Preferências e opt-out

O cidadão SHALL consultar e alterar o recebimento por tipo de evento. O conteúdo SHALL trazer link
de cancelamento sem exigir login, e o link SHALL ser assinado e desativar somente o tipo de evento
correspondente. Nenhum e-mail MUST conter endereço completo, CEP ou telefone do cidadão.
(RF-03; RNF-01; DT-24)

#### Scenario: Preferência desativada

- **WHEN** a preferência de Reagendada está desativada e uma retirada é reagendada
- **THEN** a notificação interna é criada e nenhum e-mail é enfileirado

#### Scenario: Descadastro por link

- **WHEN** o cidadão abre um link de descadastro de Coletada
- **THEN** apenas a preferência de Coletada fica inativa e as demais permanecem

#### Scenario: Mensagem não expõe dado pessoal de contato

- **WHEN** qualquer e-mail de evento é gerado
- **THEN** o conteúdo não inclui endereço completo, CEP ou telefone do cidadão

### Requirement: Isolamento das preferências

O extrato de preferências SHALL ser acessível somente ao próprio cidadão autenticado. Requisições
de organização MUST receber acesso negado. (RNF-04; DT-24)

#### Scenario: Cidadão lê as próprias preferências

- **WHEN** um Cidadão autenticado consulta as preferências
- **THEN** o sistema devolve apenas as preferências da própria conta

#### Scenario: Organização não acessa preferências de cidadão

- **WHEN** um usuário de organização chama a operação de preferências
- **THEN** a API responde acesso negado sem revelar dados de cidadão
