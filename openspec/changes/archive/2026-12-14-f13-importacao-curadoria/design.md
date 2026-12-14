# Design

## Context

A F2 já entrega `PontoDeColeta` com `StatusPonto`, validações de RF-08 (município atendido, tipos
habilitados, coordenadas, horário no mesmo dia, nome único por organização) e isolamento por
`OrganizacaoId`. A F11 entrega `IFontePublicaDePontos` e a mesclagem na consulta pública. Esta
mudança reusa os dois, sem alterar contratos existentes, e adiciona a camada de curadoria. Veja
`docs/prd.md` §14 e `docs/tdd.md` §13 para o detalhe de produto e de decisão.

## Goals / Non-Goals

**Goals:**

- Separar candidato de ponto: `PontoImportado` nunca é um `PontoDeColeta` e nunca aparece na
  consulta pública.
- Aprovação como única porta de entrada, reusando as validações de RF-08 na mesma transação.
- Deduplicação determinística e idempotência do lote pelo hash do arquivo.
- Privacidade de colunas não mapeadas e isolamento A/B com identificadores conhecidos.
- Semeadura opcional por fonte pública, desligada por padrão, com degradação graciosa.

**Non-Goals:**

- Geocodificação, atualização automática de ponto aprovado, uso de candidato em retirada/relatório/
  transparência.
- Novo estado no enum `StatusPonto`.
- Novos pacotes além de ClosedXML, novos segredos ou variáveis de ambiente.
- Publicação em produção (termina com PR).

## Decisions

### D1 — Entidades em `Domain/Entidades`, configurações EF na Infrastructure

`LoteImportacao` e `PontoImportado` ficam em `Domain/Entidades`, seguindo `PontoDeColeta` e
`Auditoria`, com `IEntityTypeConfiguration<T>` em `Infrastructure/Persistencia/Configuracoes`.
Motivo: manter o domínio coeso e testável sem EF; a Infrastructure só adapta. Alternativa (entidades
na Infrastructure) foi descartada porque quebraria a arquitetura existente.

### D2 — Candidato separado do ponto, aprovação na mesma transação

`PontoImportado` carrega `Situacao` (Pendente/Aprovada/Rejeitada), `PendenciaDeTipo`,
`PontoDeColetaId` anulável e `DuplicadoDeId`. Aprovação grava `PontoDeColeta` com `OrigemTipo` e
`LoteImportacaoId`, atualiza o candidato para Aprovada e registra `Auditoria`, tudo em uma
transação. Candidato e lote não são apagados. Motivo: impede ponto incompleto no ar e mantém
auditoria. Alternativa (importar direto para `PontoDeColeta` com status próprio) foi descartada
porque exigiria estado novo em RF-08/RN-09.

### D3 — Deduplicação e idempotência (DT-44)

Raio de 50 m somado a `ToleranciaMetros = 0,5`, nome normalizado **ou** endereço normalizado,
escolhendo o registro mais próximo entre pontos da organização e candidatos pendentes. Normalização
persistida no candidato. Lote identificado pelo hash do arquivo; candidato por origem, identificador
na fonte e chave normalizada. Candidato duplicado não pode ser aprovado enquanto o original estiver
Pendente ou o ponto correspondente existir. Motivo: determinismo e reenvio sem duplicação.
Alternativa (comparar texto bruto no SQL) descartada por acento, caixa e abreviação; alternativa
(unicidade por coordenada exata) descartada por imprecisão de planilha.

### D4 — Leitura de planilha com ClosedXML

`IImportadorDePontos` para CSV e XLSX via ClosedXML, em área temporária descartada após a leitura.
Validação de extensão, assinatura, codificação e cabeçalho antes de ler linhas; célula com fórmula
tratada como texto, nunca avaliada; somente colunas mapeadas lidas. Motivo: biblioteca já prevista
no TDD. Alternativa (biblioteca genérica de planilha) descartada por risco de execução de fórmula.

### D5 — Semeadura por fonte pública

Reuso de `IFontePublicaDePontos` no modo semeadura, habilitado por configuração e limitado a
candidatos, nunca a pontos. Consulta à fonte ocorre antes da transação; indisponibilidade vira aviso
no lote, nunca erro da curadoria. Atribuição ODbL gravada por candidato e por ponto.

### D6 — Colisão de nome único

Aprovação que colida com o índice único de nome por organização do RF-08 devolve 409 e mantém o
candidato Pendente, exigindo correção do nome na curadoria (decidido na validação de 2026-12-06,
Q4).

### D7 — Concorrência na aprovação

Índice único em `PontoImportado` para impedir dupla aprovação do mesmo candidato, além da checagem
de situação na transação (decidido na validação de 2026-12-06).

## Risks / Trade-offs

- [Planilha heterogênea] → relatório por linha e mapeamento de tipos documentado; produto e
  engenharia ajustam com a prefeitura.
- [Deduplicação agressiva] → parâmetros em configuração, motivo visível no candidato, possibilidade
  de rejeitar o vínculo; revisar com dados reais.
- [Duas deduplicações (banco vs. Overpass)] → a leitura em tempo real do DT-35 deduplica contra os
  pontos cadastrados; teste de integração com ponto aprovado de origem pública.
- [Licença ODbL] → atribuição gravada por candidato e por ponto; revisão jurídica antes de produção
  (PRD 14.11).
- [Dado pessoal na planilha] → apenas colunas mapeadas, descarte do arquivo e teste que falha se
  surgir campo não previsto (RNF-13).
- [Fila sem dono] → filtro por município e situação, relatório do lote e revisão de capacidade no
  primeiro uso real.
- [F11 não arquivada] → confirmar que a mudança SDD `f11-pontos-fontes-publicas` está presente na
  `main` antes de marcar o pré-requisito como cumprido.

## Migration Plan

1. Migration aditiva: tabelas `LoteImportacao` e `PontoImportado`, colunas `OrigemTipo` e
   `LoteImportacaoId` anuláveis em `PontoDeColeta`. Reversível por contração.
2. Deploy da API com as novas rotas; limites de upload configuráveis com valores iniciais
   (5 MB e 5.000 linhas).
3. Rollback: reverter a migration e o deploy; candidatos e lotes são descartados, pontos aprovados
   permanecem como pontos manuais (OrigemTipo pode ser ajustado).

## Open Questions

Nenhuma que altere specs, abordagem ou tarefas. O mapeamento entre tipos de planilha e catálogo e
o formato de planilha aceito ficam como "A definir" com a primeira prefeitura parceira (decidido na
validação de 2026-12-06, Q9).