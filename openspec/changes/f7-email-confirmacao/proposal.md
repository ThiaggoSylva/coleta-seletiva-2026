# F7 — E-mail, confirmação e preferências

## Por que

A v1 notifica o cidadão apenas dentro do produto (RF-20 de `docs/prd.md`). A v1.1 exige
confirmação de e-mail, envio dos eventos de retirada por e-mail, preferências por evento e
cancelamento por link (`docs/prd-desafios.md:RF-01–RF-03`, RNF-01, RNF-04). Sem isso, os
critérios `CA-01` e `CA-05` (parte de e-mail) não podem ser verificados.

## O que muda

- Outbox de e-mail (`MensagemEmail`) gravada na mesma transação do evento de retirada.
- Worker de envio com retry, backoff e estado de erro visível, tolerante a SMTP indisponível.
- Adaptador SMTP (MailKit) configurável; MailHog no desenvolvimento.
- Confirmação de e-mail no cadastro do cidadão, com token opaco armazenado só como hash.
- Preferências por tipo de evento, com opt-out assinado por link, sem login.
- Página de preferências, página de confirmação e página de descadastro na SPA.
- Remoção do placeholder `preferencias-email` do catálogo de roadmap (F12), já que a fase
  real foi entregue.

## Fora de escopo

- Envio síncrono dentro da transação de negócio.
- Provedor externo por API, templates editáveis, anexos, SMS ou push.
- Reenvio automático de confirmação e expurgo automático de mensagens antigas (política de
  retenção continua pendente no PRD).
- Qualquer dado de endereço ou telefone no conteúdo do e-mail (RNF-01).

## Riscos

| Risco | Mitigação |
| --- | --- |
| SMTP indisponível | Outbox persistida, retry com backoff e estado de erro; solicitação não muda |
| Vazamento de token | Token aleatório de 32 bytes, armazenado apenas como SHA-256; link expira |
| Link de opt-out forjado | HMAC-SHA256 derivado da chave de assinatura da API |
| Duplicidade de mensagens | Chave de idempotência única por evento e referência (RNF-04) |
| Reputação de domínio | Fora do código: SPF/DKIM/DMARC são dependência operacional (TDD, riscos) |
