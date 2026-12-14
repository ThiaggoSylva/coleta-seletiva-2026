# Tasks

## 1. Entregue

- [x] 1.1 Publicar API e SPA no MonsterASP.NET, no mesmo site, com SQL Server 2025 do provedor (DT-21, DT-33).
- [x] 1.2 Configurar ambiente por variáveis do painel, sem segredo versionado; a aplicação falha cedo sem connection string ou chave JWT (DT-22).
- [x] 1.3 Aplicar o schema por script idempotente ou por migration na inicialização (DT-33).
- [x] 1.4 Gerar pacote de publicação por `app/scripts/publicar-monsterasp.sh` e documentar MSDeploy e ZIP (DT-21).
- [x] 1.5 Verificar `/health`, SPA, raiz da API, Swagger e OpenAPI após publicar.
- [x] 1.6 Manter a pasta de fotos fora de `wwwroot`, com permissão de escrita e inclusão no backup.
- [x] 1.7 Manter a CI sem deploy automático.
- [x] 1.8 Documentar a reversão por binário, sem reverter schema aditivo.

## 2. Pendente — gates de produção

- [ ] 2.1 Configurar cofre de segredos com rotação e testar o acesso (DT-22).
- [ ] 2.2 Aprovar política de retenção e base legal dos dados pessoais.
- [ ] 2.3 Definir RPO, RTO e SLO com produto, segurança e operação.
- [ ] 2.4 Executar e registrar teste de restore (DT-23).
- [ ] 2.5 Configurar monitoramento, alertas e runbooks de incidente.
- [ ] 2.6 Registrar o ensaio de migrations, `geography`, `rowversion` e índices no SQL Server 2025 (DT-33).
- [ ] 2.7 Formalizar a verificação manual de organizações pela operação.
- [ ] 2.8 Validar limites, TLS, backup e custo do plano contratado.

## Pendências registradas

- A fase está publicada, mas não está fechada: os gates acima continuam abertos no README e no
  guia de deploy.
- Nenhum gate foi marcado como cumprido sem execução registrada.
