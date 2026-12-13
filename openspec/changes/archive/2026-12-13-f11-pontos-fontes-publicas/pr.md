## Resumo

A consulta pública deixa de depender apenas dos pontos cadastrados no banco: passa a ler pontos reais de coleta do OpenStreetMap (`amenity=recycling`) via Overpass e a mesclá-los aos pontos das organizações, sempre identificados como fonte externa e com atribuição ODbL. A mescla ocorre antes da ordenação e da paginação, com deduplicação por nome e proximidade. Nenhum ponto externo é persistido, editável ou usado em retiradas e volumes.

Fora do escopo: importar pontos externos para o banco, adaptadores de datasets municipais e uso de pontos externos em retiradas, volumes ou relatórios.

## Rastreabilidade

- PRD (`docs/prd.md`): RF-23 (revisão de 2026-11-16), RF-09, RNF-02, RNF-04.
- TDD (`docs/tdd.md`): DT-35 e fase F11; DT-11 e DT-13.
- SDD: `openspec/changes/f11-pontos-fontes-publicas` (proposal, design, specs e tarefas 1.1–5.3; a tarefa 5.2 tem os testes escritos, mas a execução dos de integração está bloqueada por ausência de Docker).

## Validação

- [x] Implementação consistente com PRD, TDD e especificações aplicáveis.
- [x] Testes e verificações aplicáveis executados (descritos abaixo).
- [x] Documentação e especificações atualizadas, se necessário.

**Testes executados e resultados:**

- `dotnet build ColetaSeletiva.slnx`: sucesso, 0 avisos e 0 erros.
- `dotnet test` em `ColetaSeletiva.Application.Tests`: 55/55 aprovados, incluindo os 8 novos testes de tags, normalização, distância, deduplicação e fonte desativada.
- `dotnet test` filtrado em `FontePublicaOverpassTests`: 6/6 aprovados com `HttpMessageHandler` simulado (mapeamento, filtro de tipo, cache, falha e busca por raio).
- `MesclaDePontosExternosApiTests`: 7 testes de integração escritos para a mescla com SQL Server (origem e atribuição, deduplicação por nome e proximidade, filtro de tipo, busca por raio, `abertoAgora`, ausência de recorte geográfico e aviso de fonte indisponível), com a fonte externa substituída por um dublê via `ConfigureTestServices`.
- `dotnet format --verify-no-changes`: sem alterações pendentes.
- `npm run build` no frontend: sucesso.
- `npm test` no frontend: 68/68 aprovados.
- Consulta real ao Overpass com a query gerada pelo adaptador: 17 elementos reais no Recife.
- Não executados: testes de integração com SQL Server (sem Docker neste ambiente), incluindo os 7 de `MesclaDePontosExternosApiTests`, que apenas compilam; e inspeção visual da tela.

## Riscos e pendências

- Dependência de endpoints públicos do Overpass e do Nominatim: mitigada com cache de 10 minutos, timeout de 8 s, aviso na interface e degradação para apenas os pontos cadastrados; a política de uso precisa de revisão antes de uso intenso.
- Cobertura e qualidade dos dados variam por município; a interface identifica a origem externa e oferece link para o registro original.
- Sem migration: rollback por configuração (`FontesPublicas__Pontos__Ativa=false`) ou revert do PR.
- Os testes de integração, incluindo a mescla de pontos externos, rodam no CI da `main` e passam. A inspeção visual em execução não foi registrada nesta entrega.

## Fechamento

A F11 já estava na `main` desde o commit `7ab07f0`, com o adaptador Overpass, a mescla na consulta
pública, os testes e a tela. Faltava o arquivamento da mudança OpenSpec.

- Spec consolidada em `openspec/specs/pontos-de-fontes-publicas/spec.md` (4 requisitos) e
  `openspec/specs/consulta-publica/spec.md` (1 requisito).
- Mudança movida para `openspec/changes/archive/2026-12-13-f11-pontos-fontes-publicas`.
- `openspec validate --specs --strict` passou nas 9 specs.
- Os 6 checks do CI da `main` estavam verdes no commit `46390b0`, que já contém o código da F11.
