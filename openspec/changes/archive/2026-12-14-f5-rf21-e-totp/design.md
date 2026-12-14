# Design

## Contexto

O Identity do ASP.NET Core já oferece suporte a TOTP e a códigos de recuperação, e a
conta `Usuario` já possui `TwoFactorEnabled`. A exclusão de conta de cidadão não existe
hoje: não há `DELETE /conta` nem anonimização. Os dados pessoais do cidadão aparecem em
`Usuario` (nome, telefone, e-mail) e nos snapshots de `SolicitacaoDeRetirada` (endereço e
contato copiados no momento do pedido, RN-11). Os registros de volume não contêm dados
pessoais e permanecem.

A exclusão só é permitida quando não há solicitação em Solicitada ou Agendada, para não
quebrar compromissos assumidos (RN-03, RN-12). A anonimização deve preservar a
unicidade de e-mail, por isso o e-mail anonimizado recebe valor sintético único.

## Componentes futuros

| Componente | Contrato futuro |
| --- | --- |
| Exclusão de conta | `DELETE /api/v1/conta` (cidadão autenticado) |
| Verificação de bloqueio | consulta de solicitações em Solicitada ou Agendada do cidadão |
| Anonimização | atualização de `Usuario` e dos snapshots das solicitações |
| TOTP — habilitar | `POST /api/v1/conta/segundo-fator/habilitar` (conta de organização) |
| TOTP — confirmar | `POST /api/v1/conta/segundo-fator/confirmar` |
| TOTP — revogar | `DELETE /api/v1/conta/segundo-fator` |
| TOTP — recuperar | uso de código de recuperação no login |
| Login com segundo fator | extensão do fluxo de `POST /api/v1/auth/login` |

## Regras

- Apenas cidadãos podem excluir a própria conta; contas de organização não são excluídas
  por este fluxo.
- A anonimização é irreversível e não remove registros de volume nem histórico operacional.
- O TOTP é opcional e se aplica a Administrador, Operador e Coletor; cidadãos não usam
  TOTP na v1.
- O login com TOTP ativo exige código válido ou código de recuperação; código inválido
  nega a sessão sem revelar qual fator falhou.
- A habilitação exige confirmação com código válido antes de ativar; segredo não ativado
  não bloqueia o login.
- Códigos de recuperação são gerados na ativação e podem ser regenerados, invalidando os
  anteriores.
- Nenhum segredo (segredo TOTP, códigos de recuperação) é registrado em log ou resposta.

## Decisões

- Reutilizar o suporte nativo do Identity para TOTP e recovery codes, sem biblioteca
  externa.
- A anonimização usa valores neutros e um e-mail sintético único, preservando a
  restrição de unicidade.
- O bloqueio por solicitação aberta retorna explicação ao cidadão, sem expor dados de
  terceiros.
- A auditoria registra a ação sem dados pessoais (RNF-05).

## Riscos

- A anonimização precisa cobrir todos os snapshots de solicitação; lacuna deixaria PII
  acessível à organização.
- A ativação de TOTP sem confirmação prévia poderia bloquear contas; por isso a
  confirmação é obrigatória.
- A perda do dispositivo e dos códigos de recuperação exige suporte manual; o fluxo de
  recuperação por e-mail não existe na v1.
