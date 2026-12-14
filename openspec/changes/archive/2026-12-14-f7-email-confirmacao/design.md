# Design — F7

## Arquitetura

`Application` define as portas `IEnvioDeEmail`, `IPreferenciasDeEmail`, `IConfirmacaoDeEmail` e
`ITokensDeEmail`. `Infrastructure` implementa outbox, worker, adaptador SMTP e tokens; a API não
conhece SMTP.

```
RetiradasService ──► EmailsDeEventoService ──► MensagemEmail (outbox, mesma transação)
                                          └─► Notificacao (inalterada)
EnvioDeEmailsWorker ──► IEnvioDeEmail (SmtpEnvioDeEmail) ──► MailHog/SMTP
```

## Modelo de dados

| Tabela | Campos principais |
| --- | --- |
| `MensagemEmail` | `UsuarioId`, `Destinatario`, `Tipo`, `ReferenciaId`, `ChaveDeIdempotencia` (única), `Assunto`, `CorpoTexto`, `CorpoHtml`, `Estado`, `Tentativas`, `ProximaTentativaEmUtc`, `EnviadaEmUtc`, `UltimoErro` |
| `PreferenciaDeEmail` | `UsuarioId` + `Tipo` (único), `Ativo`, `AtualizadaEmUtc` |
| `ConfirmacaoDeEmail` | `UsuarioId`, `TokenHash` (único), `ExpiraEmUtc`, `ConfirmadaEmUtc`, `InvalidadaEmUtc` |
| `AspNetUsers` | coluna `EmailConfirmado` |

O conteúdo é renderizado no enfileiramento a partir de título e mensagem já usados na
notificação interna; não há endereço, CEP ou telefone no corpo (RNF-01).

## Regras

- Só há envio quando `EmailConfirmado` é verdadeiro e a preferência do evento não está desativada.
- `ChaveDeIdempotencia = "solicitacao:{id}:{tipo}"` impede duplicar mensagens no reprocessamento.
- Confirmação: token aleatório (32 bytes, base64url), guardado como SHA-256; novo pedido invalida
  os pendentes; link expira em `Email:ValidadeDaConfirmacaoHoras` (padrão 24 h).
- Descadastro: token `{usuarioId}:{tipo}.{hmac}` assinado com chave derivada de `Jwt:SigningKey`;
  não expõe dados pessoais e não depende de estado no banco.
- Worker: lote de 20, intervalo de 15 s, até 5 tentativas com backoff exponencial limitado a 1 h;
  ao esgotar, `Estado = Erro` e a mensagem permanece para inspeção.

## Configuração

| Chave | Padrão | Uso |
| --- | --- | --- |
| `Email:BaseUrl` | `Sessao:OrigemPermitida` | Links de confirmação e descadastro |
| `Email:Remetente` / `RemetenteNome` | `nao-responda@coleta-seletiva.local` | Remetente |
| `Email:Smtp:*` | `localhost:1025`, sem autenticação | Servidor (MailHog em desenvolvimento) |
| `Email:WorkerAtivo` | `true` | Desliga o worker em testes |
| `Email:MaximoDeTentativas` | `5` | Limite antes do estado de erro |

Nenhum segredo novo é necessário: a assinatura do descadastro deriva da chave JWT já exigida.

## Testes

- Domínio: criação, retry, limite de tentativas, envio, expiração e imutabilidade.
- Application: escopo do cidadão, validação de eventos configuráveis, descadastro e escape do HTML.
- Frontend: página de preferências (carregar, alternar, salvar, reenviar) e catálogo de roadmap.
- Integração e E2E: fluxo de cadastro → preferências → extrato placeholder, sem SMTP real.
