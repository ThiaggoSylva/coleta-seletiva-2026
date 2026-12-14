## Resumo

Encerra formalmente a mudança SDD da F12. O catálogo de módulos em breve, o índice público e as
páginas de sinalização já estão na `main` desde a entrega da fase. Como as fases F7–F10 foram
implementadas, cada módulo anunciado saiu do catálogo e o índice hoje responde `200` com lista
vazia. Esta entrega arquiva a mudança e consolida a especificação no estado atual.

Fora do escopo: reintroduzir placeholders, alterar contratos da API ou de navegação.

## Rastreabilidade

- PRD (`docs/prd.md`): seção 13; RF-24–RF-27, RN-13, RNF-09–RNF-11, CA-13–CA-16.
- TDD (`docs/tdd.md`): seção 12; DT-36–DT-42; fase F12.
- SDD: `openspec/changes/archive/2026-12-14-f12-placeholders-roadmap` (proposal, design, spec e
  tarefas 1.1–5.3) e `openspec/specs/sinalizacao-de-roadmap/spec.md`.

## Validação

- [x] Implementação consistente com PRD, TDD e especificações aplicáveis.
- [x] Testes e verificações aplicáveis executados (descritos abaixo).
- [x] Documentação e especificações atualizadas.

**Testes executados e resultados:**

- `openspec validate f12-placeholders-roadmap --strict`: válido antes do arquivamento.
- `openspec validate sinalizacao-de-roadmap --strict`: válido depois da consolidação.
- `EmBreveApiTests` na CI: índice público vazio após a F10, `404` para módulo entregue e para
  identificador desconhecido, contrato OpenAPI com as operações preservadas.
- CI da `main` em `e222462`: 6/6 verdes.
- Não executados nesta entrega: build e testes da aplicação, porque nenhum arquivo de código foi
  alterado.

## Riscos e pendências

- A especificação consolidada registra o catálogo vazio como estado válido; um módulo novo só deve
  voltar ao catálogo com fase planejada e rota estável.
- A página `/em-breve/{modulo}` permanece como fallback genérico para identificador não catalogado.
