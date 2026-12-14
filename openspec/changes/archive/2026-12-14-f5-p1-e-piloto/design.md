# Design

## Contexto

A F5 reúne itens P1 e os gates do piloto. A implementação foi fatiada: ajustes e CSV entraram com
a F3/F4; a transparência entrou com a F10, que também trouxe fatores de impacto versionados. Os
demais itens dependem de decisão de produto ou de operação e não têm código.

## O que já está entregue

| Item da F5 | Evidência no código | Requisito consolidado |
| --- | --- | --- |
| Ajuste de volume com motivo e vínculo ao original | `POST /api/v1/volumes/{id}/ajustes` | `volumes` — Ajustar volume sem apagar histórico |
| CSV UTF-8 sem PII, com neutralização de fórmulas | `GET /api/v1/relatorios/volumes.csv` | `painel-e-relatorios` — Exportar CSV sem dados pessoais |
| Transparência pública da estimativa de impacto | `GET /api/v1/publico/organizacoes/{id}/transparencia` | `impacto-e-verificacao` — Transparência pública opcional |
| PII mascarada após o estado final | projeções de retirada | `solicitacoes-de-retirada` — privacidade por estado |
| Limite de taxa e proteção do CSV | policies de rate limiting | `acesso-e-contas`, `painel-e-relatorios` |

## O que continua aberto

| Gate | Estado | Condição de resolução |
| --- | --- | --- |
| RF-21 — exclusão de conta com anonimização | Sem código; `DELETE /conta` não existe | Spec própria, bloqueio por solicitação aberta e anonimização que preserva volumes |
| RNF-01 — TOTP para contas de organização | Sem código | Habilitar, confirmar e recuperar segundo fator sobre o Identity |
| Provedor de mapa definitivo | Consulta usa OpenStreetMap com atribuição | Produto e engenharia escolhem o provedor antes do piloto |
| Observabilidade definitiva | Serilog e health check já existem; destino e retenção não aprovados | Operação define destino, retenção e alertas |
| Medição de desempenho | Plano no TDD, sem execução | Gerar dados sintéticos e medir conforme a seção 8.2 |
| Piloto com organização real | Não executado | Produto conduz o piloto e registra os achados |
| Teste de restore | Não executado | Operação executa e registra antes do piloto (DT-23) |
| Política de retenção e base legal | Não definida | Produto, privacidade e operação aprovam antes de produção |

## Decisões

- O registro não cria requisitos para o que não existe. RF-21 e TOTP entram em uma mudança
  própria, com spec e código juntos.
- A transparência entregue é a de impacto (F10), que atende RF-19 na leitura agregada sem dados
  pessoais. A página não publica volume bruto por cidadão em nenhum caso.

## Riscos

- Tratar a F5 como concluída esconderia que o piloto não ocorreu. As tarefas pendentes ficam
  explícitas e o README continua descrevendo o estado real.
