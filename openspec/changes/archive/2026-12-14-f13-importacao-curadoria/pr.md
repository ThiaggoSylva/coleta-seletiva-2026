## Resumo

A plataforma passa a importar bases existentes de pontos de coleta como candidatos e a curá-los
antes de qualquer publicação. A planilha CSV/XLSX é validada antes da leitura e gera um
`LoteImportacao` com `PontoImportado` Pendentes; a semeadura opcional por recorte do OpenStreetMap
segue o mesmo caminho. O Administrador aprova, corrige ou rejeita candidatos; a aprovação reusa as
validações do RF-08 e cria o `PontoDeColeta` na mesma transação que marca o candidato e registra
auditoria. Deduplicação por 50 m com nome ou endereço normalizado e idempotência pelo hash do
arquivo evitam duplicatas. Colunas não mapeadas são descartadas e nenhum candidato aparece na
consulta pública, em opções, relatórios, retiradas ou volumes.

Fora do escopo: importar direto para `PontoDeColeta`, geocodificar endereço, atualizar ponto já
aprovado, mapear ou criar tipo de resíduo automaticamente e usar candidato em retiradas ou
relatórios.

## Rastreabilidade

- PRD (`docs/prd.md`): seção 14; RF-28, RF-08 (emenda), RF-23 (emenda), RN-14, RNF-12, RNF-13,
  CA-17 a CA-19.
- TDD (`docs/tdd.md`): seção 13; DT-35 (emendado), DT-43 e DT-44; fase F13.
- SDD: `openspec/changes/archive/2026-12-14-f13-importacao-curadoria` (proposal, design, spec e
  tarefas 1.1–3.3, 5.1–5.3, 6.1–6.2, 7.1, 8.1, 8.3 e 9.1–9.4).

## Validação

- [x] Implementação consistente com PRD, TDD e especificações aplicáveis.
- [x] Testes e verificações aplicáveis executados (descritos abaixo).
- [x] Documentação e especificações atualizadas.

**Testes executados e resultados:**

- `dotnet build`: sucesso.
- `dotnet test` em `ColetaSeletiva.Domain.Tests`: 120/120 aprovados.
- `dotnet test` em `ColetaSeletiva.Application.Tests`: 127/127 aprovados.
- `dotnet format --verify-no-changes`: sem alterações pendentes.
- `openspec validate f13-importacao-curadoria --strict`: válido.
- `ImportacoesApiTests`: 9 testes de integração de importação e curadoria (upload, reenvio
  idempotente, aprovação, rejeição com motivo, correção de tipo, duplicata, isolamento A/B,
  arquivo grande e extensão inválida). Rodam no CI com SQL Server real.
- CI do PR #45: 6/6 verdes no commit `bf83cf1` (Backend, Integração, Frontend, E2E, Vulnerabilidades
  e segredos, e Detectar suíte E2E).
- CI da `main` após o merge (`46dffc3`): 6/6 verdes.
- `openspec validate --specs --strict`: passar após a consolidação.

## Riscos e pendências

- Planilhas heterogêneas: relatório por linha e mapeamento de tipos documentado; ajuste com a
  primeira prefeitura parceira.
- Deduplicação agressiva: parâmetros em configuração e motivo visível no candidato; revisar com
  dados reais.
- Licença ODbL: atribuição gravada por candidato e por ponto; revisão jurídica antes de produção
  (PRD 14.11).
- Pendências de cobertura registradas na mudança: testes de semeadura por fonte pública (4.1 e 4.2),
  prova de concorrência na aprovação (5.4), filtro por município na fila de candidatos (parte de
  7.1), prova explícita de invisibilidade pública (7.2), teste de PII em log (8.2) e leitura de
  horários da planilha. O código principal está entregue e verde; esses itens ficam para a próxima
  rodada da fase.
- Sem migration nova neste arquivamento; a migration aditiva veio no PR #45 e é reversível por
  contração.

## Fechamento

- Spec consolidada em `openspec/specs/importacao-e-curadoria-de-pontos/spec.md` (11 requisitos).
- Mudança movida para `openspec/changes/archive/2026-12-14-f13-importacao-curadoria`.
- PR #45 mesclado na `main` por squash no commit `46dffc3`.
- Branch `feat/f13-importacao-curadoria` apagada.
- Os 6 checks do CI da `main` estão verdes no commit `46dffc3`.
