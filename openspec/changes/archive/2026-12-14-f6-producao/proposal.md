# Proposal

## Why

A F6 coloca a v1 em produção no MonsterASP.NET com SQL Server 2025. A aplicação está publicada e
o deploy manual está documentado, mas a fase não tinha registro no OpenSpec nem uma capacidade
consolidada de operação. Sem isso, os procedimentos de publicação, configuração, schema e
reversão ficam só no guia de deploy, e os gates abertos não aparecem no roadmap.

## What Changes

- Criar a capacidade consolidada `operacao-e-producao`, com os requisitos de publicação manual,
  configuração por ambiente, schema idempotente, fotos fora de `wwwroot` e reversão por binário.
- Registrar a F6 como mudança arquivada, com o que está publicado e o que continua como gate.
- Manter explícitos os gates abertos: cofre de segredos com rotação, retenção e base legal,
  RPO/RTO/SLO, teste de restore, monitoramento e runbooks, ensaio de migrations no SQL Server 2025
  e verificação de organizações pela operação.

Esta mudança não altera código nem o ambiente publicado.

## Capabilities

### New Capabilities

- `operacao-e-producao`: publicação manual, configuração sem segredo versionado, aplicação do
  schema, armazenamento de fotos e reversão.

### Modified Capabilities

Nenhuma.

## Out of Scope

- Executar deploy, alterar o site publicado ou mudar variáveis de ambiente.
- Contratar plano, configurar TLS, DNS ou SMTP do provedor.
- Definir RPO, RTO, SLO, retenção ou base legal.
- Implementar RF-21 ou TOTP, que pertencem à F5.

## Impact

- **Código:** nenhum.
- **API:** nenhuma rota nova; o registro cita `/health`, `/api/v1`, `/swagger` e
  `/openapi/v1.json`.
- **Banco:** nenhuma migration; o script `app/backend/migrations-monsterasp.sql` continua sendo a
  via recomendada.
- **Operação:** nenhuma mudança no site; o guia de deploy continua sendo o passo a passo.
- **Rastreabilidade:** DT-21, DT-22, DT-23, DT-33; fase F6 do TDD.
