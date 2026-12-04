# Especificação — e-mail transacional e preferências (F7)

## Propósito

Entregar confirmação de e-mail, avisos dos eventos de retirada, preferências por evento e
cancelamento por link, sem que falha de envio altere o estado das solicitações
(`docs/prd-desafios.md:RF-01–RF-03`; RNF-01; RNF-04).

## Requisitos

### RF-01 — Confirmação no cadastro

- O sistema SHALL enviar um link de confirmação ao cadastrar um cidadão.
- O token SHALL ser aleatório, de uso único, armazenado apenas como hash e com expiração
  configurável (padrão 24 h).
- Um pedido de reenvio SHALL invalidar links pendentes anteriores.
- O cadastro SHALL concluir mesmo quando o envio falhar; a mensagem SHALL permanecer na outbox.

#### Cenário: confirmação válida
- **GIVEN** um cidadão cadastrado com link pendente
- **WHEN** ele abre o link antes da expiração
- **THEN** `EmailConfirmado` passa a verdadeiro e o link deixa de ser aceito novamente

#### Cenário: link expirado
- **GIVEN** um link expirado
- **WHEN** o cidadão tenta confirmar
- **THEN** o sistema responde com erro de validação pedindo novo envio e não confirma o e-mail

### RF-02 — E-mails de evento

- Eventos Agendada, Reagendada, Recusada, Coletada e Não realizada SHALL gerar mensagem na outbox.
- A mensagem SHALL ser gravada na mesma transação do evento de negócio; nenhum envio SHALL ocorrer
  dentro da transação.
- Reprocessar o mesmo evento SHALL NOT criar segunda mensagem (chave de idempotência única).
- Falha de envio SHALL NOT alterar a solicitação e SHALL ser registrada com tentativas e erro.

#### Cenário: SMTP indisponível
- **GIVEN** o servidor SMTP fora do ar
- **WHEN** uma retirada é agendada
- **THEN** a solicitação permanece Agendada, a mensagem fica pendente e o worker tenta novamente

#### Cenário: e-mail não confirmado
- **GIVEN** um cidadão sem e-mail confirmado
- **WHEN** qualquer evento de retirada ocorre
- **THEN** nenhuma mensagem é enfileirada para ele

### RF-03 — Preferências e opt-out

- O cidadão SHALL consultar e alterar o recebimento por tipo de evento.
- O conteúdo SHALL trazer link de cancelamento sem exigir login.
- O link SHALL ser assinado e SHALL desativar somente o tipo de evento correspondente.
- Nenhum e-mail SHALL conter endereço completo, CEP ou telefone do cidadão.

#### Cenário: preferência desativada
- **GIVEN** a preferência de Reagendada desativada
- **WHEN** uma retirada é reagendada
- **THEN** a notificação interna é criada e nenhum e-mail é enfileirado

#### Cenário: descadastro por link
- **GIVEN** um link de descadastro de Coletada
- **WHEN** o cidadão o abre
- **THEN** apenas a preferência de Coletada fica inativa e as demais permanecem

### RNF-04 — Isolamento

- O extrato de preferências SHALL ser acessível somente ao próprio cidadão autenticado.
- Requisições de organização SHALL receber acesso negado.
