# Design

## Contexto

A v1 roda em um único site do MonsterASP.NET: a API ASP.NET Core 10 serve a SPA Angular a partir
de `wwwroot`, e o banco é o SQL Server 2025 do mesmo provedor. A CI do GitHub só verifica; a
publicação é manual, por MSDeploy ou pacote ZIP (DT-21, DT-33). Não há cofre externo: os segredos
vêm de variáveis de ambiente do painel do provedor (DT-22).

## Componentes publicados

| Componente | Caminho ou contrato |
| --- | --- |
| SPA Angular | `wwwroot` do site |
| API | `/api/v1`, com raiz informativa |
| Saúde | `/health` |
| Documentação | `/swagger` e `/openapi/v1.json` |
| Schema | `app/backend/migrations-monsterasp.sql` ou `Database__AplicarMigrationsNoInicio=true` |
| Fotos | pasta fora de `wwwroot`, configurada por `Fotos__Pasta` |

## Regras operacionais

- A aplicação falha cedo se faltar connection string ou `Jwt__SigningKey`. Isso evita subir com
  configuração insegura.
- O script de schema é idempotente e roda como o usuário principal do banco. As migrations são
  aditivas, então a reversão do binário não exige reverter o schema.
- A pasta de fotos precisa de permissão de escrita e entra no backup do site. O `wwwroot` não
  guarda foto.
- A publicação usa o pacote gerado por `app/scripts/publicar-monsterasp.sh`. A senha do Web Deploy
  não é versionada.
- A verificação pós-deploy consulta `/health`, a SPA, a raiz da API, o Swagger e o OpenAPI.

## Gates abertos

| Gate | Estado |
| --- | --- |
| Cofre de segredos e rotação | Variáveis de ambiente do provedor; sem cofre externo nem rotação |
| Retenção e base legal | Não aprovadas |
| RPO, RTO e SLO | Não definidos |
| Teste de restore | Não executado |
| Monitoramento e runbooks | Logs do provedor; sem alertas nem runbook formal |
| Ensaio de migrations no SQL Server 2025 | Executado apenas na publicação real, sem registro formal |
| Verificação de organizações pela operação | Recurso existe; processo operacional não formalizado |

## Riscos

- O plano Free do provedor pode limitar TLS, backup e desempenho. A operação precisa validar o
  plano antes de assumir compromissos.
- Sem cofre e rotação, a troca de segredo é manual e exige novo deploy de configuração.
