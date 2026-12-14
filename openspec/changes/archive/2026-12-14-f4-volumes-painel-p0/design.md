# Design

## Contexto

A F3 e a F4 foram implementadas no mesmo PR, porque compartilham o modelo de
`RegistroVolume` e a migration que criou as tabelas de retirada, volume e notificação. O
arquivamento da F3 já consolidou as capacidades `volumes` e `painel-e-relatorios`. Este
registro separa o escopo da F4 e acrescenta os cenários que provam o critério de saída da fase:
CA-09 sem ajuste e CA-10 no painel.

## Escopo entregue

| Item da F4 | Onde está no código | Onde está no spec |
| --- | --- | --- |
| Recebimento em ponto com ponto ativo e tipo aceito | `POST /api/v1/volumes/recebimentos` | `volumes` — Registrar recebimento em ponto |
| Painel com volume por tipo, unidade e origem | `GET /api/v1/painel/resumo` | `painel-e-relatorios` — Consultar resumo do painel |
| Série por dia, semana ou mês | `GET /api/v1/painel/serie` | `painel-e-relatorios` — Consultar série temporal |
| Relatório CSV do período | `GET /api/v1/relatorios/volumes.csv` | `painel-e-relatorios` — Exportar CSV sem dados pessoais |
| Exclusão lógica de cadastros preservando histórico | serviços de pontos, equipe e volumes | `pontos-de-coleta`, `equipe-da-organizacao` |

## Decisões

- O P0 não cria contrato novo. A fase é registrada por cenários de aceitação, não por novos
  requisitos, para não duplicar o texto já consolidado.
- O cenário de ponta a ponta usa um recebimento em ponto no período e verifica o mesmo total no
  painel e no CSV. Isso prova RN-05 e RN-06 sem somar unidades diferentes.
- Ajustes ficam fora do critério de saída da F4, como no TDD: eles entram na F5.

## Riscos

- O registro retroativo pode divergir do código se uma fase futura mudar os contratos. Os specs
  consolidados continuam sendo a fonte de verdade; o registro apenas aponta para eles.
