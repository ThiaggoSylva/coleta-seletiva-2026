# Tarefas — F7

## 1. Domínio

- [x] 1.1 Criar `MensagemEmail` com estados, tentativas, backoff e chave de idempotência (RF-02; RNF-04; DT-24).
- [x] 1.2 Criar `ConfirmacaoDeEmail` com hash de token, expiração e invalidação (RF-01).
- [x] 1.3 Criar `PreferenciaDeEmail` por evento, aceitando apenas eventos de retirada (RF-03).
- [x] 1.4 Cobrir retry, limite de tentativas, expiração e dupla confirmação em testes de domínio.

## 2. Application

- [x] 2.1 Definir portas `IEnvioDeEmail`, `IConfirmacaoDeEmail`, `IPreferenciasDeEmail` e `ITokensDeEmail` (DT-24).
- [x] 2.2 Criar handlers de reenvio, confirmação, consulta, atualização e descadastro com escopo do cidadão.
- [x] 2.3 Validar eventos configuráveis e ausência de duplicidade na atualização de preferências.
- [x] 2.4 Criar templates em texto e HTML com escape e sem dados de endereço/telefone (RNF-01).

## 3. Infrastructure

- [x] 3.1 Implementar outbox, preferências e confirmação sobre o `DbContext`, filtrando sempre pelo usuário do token.
- [x] 3.2 Enfileirar e-mail de evento na mesma transação da retirada, respeitando confirmação e preferência.
- [x] 3.3 Implementar worker com lote, intervalo, retry e estado de erro visível (RF-02; DT-24).
- [x] 3.4 Implementar adaptador SMTP com MailKit 5.0.0 e MailHog no `compose.yaml`.
- [x] 3.5 Gerar tokens de confirmação aleatórios e descadastro assinado (DT-24).

## 4. API

- [x] 4.1 Expor `POST /api/v1/emails/confirmar`, `POST /reenviar-confirmacao`, `GET/PUT /preferencias` e `GET /descadastrar`.
- [x] 4.2 Aplicar `SomenteCidadao`, limites de taxa e respostas documentadas no OpenAPI.
- [x] 4.3 Enviar a confirmação no cadastro do cidadão sem impedir o cadastro quando o SMTP falhar.

## 5. Frontend

- [x] 5.1 Criar `EmailsService` e a página de preferências com estado de confirmação e reenvio (RF-03).
- [x] 5.2 Criar páginas de confirmação (`/acesso/confirmar-email`) e descadastro (`/emails/descadastrar`).
- [x] 5.3 Trocar o link do cabeçalho para a rota real e remover o placeholder `preferencias-email` do roadmap (F12).
- [x] 5.4 Atualizar testes de componente, `app.spec`, catálogo e E2E.

## 6. Documentação e entrega

- [x] 6.1 Documentar configuração de e-mail e MailHog no `app/README.md`.
- [x] 6.2 Atualizar `docs/tdd.md` com a versão travada de MailKit e a remoção do placeholder.
- [x] 6.3 Abrir PR com rastreabilidade, verificações executadas e pendências (revisão de CI).
  O código da fase chegou à `main` pelo PR #22; o fechamento formal da mudança foi registrado
  no PR de arquivamento, em 2026-12-14.
