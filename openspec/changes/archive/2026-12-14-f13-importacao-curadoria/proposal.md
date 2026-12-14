# Proposal

## Why

A plataforma chega à prefeitura sem catálogo de pontos: eles existem em planilhas de secretarias e no
OpenStreetMap, com endereço sem coordenada, nome repetido e o mesmo tipo escrito de várias formas.
Cadastrar ponto a ponto pelo formulário do RF-08 consome semanas e é o principal motivo de a
plataforma não sair do piloto. Esta mudança entrega a fase F13: importar a base existente e curar
candidatos antes de qualquer publicação, de modo que nenhum ponto exista sem decisão humana.

## What Changes

- Criar `LoteImportacao` e `PontoImportado` em `Domain/Entidades`, com configurações EF em
  `Infrastructure/Persistencia/Configuracoes` e migration aditiva e reversível (DT-43).
- Adicionar `IImportadorDePontos` para CSV e XLSX (ClosedXML), com validação de extensão,
  assinatura, codificação e cabeçalho antes de ler as linhas, e limites configuráveis de tamanho e
  de linhas por lote (RNF-12; DT-43).
- Reusar `IFontePublicaDePontos` no modo semeadura, produzindo candidatos a partir de recorte do
  OpenStreetMap, com atribuição ODbL preservada e degradação com aviso em caso de indisponibilidade
  (RF-23 emenda; DT-35; DT-43).
- Criar a fila de curadoria com aprovar, corrigir e rejeitar (com motivo), exclusiva do
  Administrador; a aprovação roda as validações do RF-08 e cria o ponto na mesma transação, com
  `OrigemTipo` e `LoteImportacaoId` no `PontoDeColeta` (RF-28; RN-14; DT-43).
- Implementar deduplicação por 50 m somados a `ToleranciaMetros = 0,5`, com nome normalizado **ou**
  endereço normalizado, apontando o registro mais próximo entre pontos da organização e candidatos
  pendentes; candidato duplicado não pode ser aprovado enquanto o original estiver Pendente ou o
  ponto correspondente existir (RN-14; DT-44).
- Garantir idempotência do lote pelo hash do arquivo e do candidato por origem, identificador na
  fonte e chave normalizada (RN-14; DT-44).
- Registrar auditoria append-only em `Auditoria` para aprovação, correção e rejeição, na mesma
  transação (RNF-05; DT-43).
- Garantir que candidato Pendente ou Rejeitado nunca apareça na consulta pública, em
  `GET /pontos/opcoes`, em relatórios, retiradas ou volumes (RN-14; RF-08 emenda).
- Preservar privacidade: somente colunas mapeadas são lidas e persistidas; colunas extras
  (CPF, telefone, nome) são descartadas sem entrar em log, resposta ou relatório; candidato e lote
  não são acessíveis a outra organização (RNF-13; RNF-05).
- Tratar tipo não reconhecido com `PendenciaDeTipo`, bloqueando a aprovação até a correção, sem
  criar tipo novo (RF-28; RN-14).
- Tratar colisão com o índice único de nome por organização do RF-08 com 409, mantendo o candidato
  Pendente e exigindo correção do nome (decidido na validação de 2026-12-06, Q4).

## Capabilities

### New Capabilities

- `importacao-e-curadoria-de-pontos`: importação de planilha CSV/XLSX e de recorte do OpenStreetMap
  em candidatos, fila de curadoria com aprovar/corrigir/rejeitar, deduplicação, idempotência do
  lote, auditoria e semeadura opcional por fonte pública, com isolamento por organização e
  privacidade de dados pessoais.

### Modified Capabilities

- Nenhuma. As policies, os guardas e a autorização existentes são reutilizados sem alterar os
  requisitos de `acesso-e-contas`, `equipe-da-organizacao`, `isolamento-de-organizacoes` ou
  `auditoria`. A aprovação reusa as validações de RF-08 sem mudar seu contrato.

## Out of Scope

- Importar ponto direto para `PontoDeColeta` ou criar estado novo no enum de ponto.
- Geocodificar endereço sem coordenada; atualizar automaticamente ponto já aprovado; usar candidato
  em retirada, recebimento, relatório ou transparência.
- Mapear automaticamente tipo não reconhecido ou criar tipo novo.
- Alterar a leitura em tempo real do DT-35 (o modo padrão continua sendo a leitura em tempo real).
- Novos pacotes além de ClosedXML, novos segredos, variáveis de ambiente ou mudanças de tenant.
- Publicar diretamente em produção: a entrega termina com PR e publicação manual.

## Impact

- **Código:** `ColetaSeletiva.Domain` (entidades `LoteImportacao`, `PontoImportado` e emenda a
  `PontoDeColeta`), `ColetaSeletiva.Application` (`IImportadorDePontos`, casos de uso de
  importação, curadoria e semeadura), `ColetaSeletiva.Infrastructure` (configurações EF, migration
  aditiva, ClosedXML), `ColetaSeletiva.Api` (rotas de importação e curadoria, erros 400/403/404/
  409/413/422/429).
- **API:** novas rotas sob `/api/v1/pontos/importacoes` e `/api/v1/pontos/importacoes/fonte-publica`;
  nenhuma alteração de contratos existentes. Sem quebra de compatibilidade.
- **Dados:** migration aditiva com duas tabelas novas e colunas `OrigemTipo`/`LoteImportacaoId` em
  `PontoDeColeta`; sem alteração de dados existentes.
- **Operação:** sem segredo novo; limites de upload configuráveis; atribuição ODbL registrada por
  candidato e por ponto.
- **Rastreabilidade:** PRD seção 14, RF-28, RF-08 (emenda), RF-23 (emenda), RN-14, RNF-12,
  RNF-13, CA-17 a CA-19; TDD seção 13, DT-43, DT-44, fase F13. Validação pela ferramenta
  `question` em 2026-12-06 (9 perguntas, opção recomendada em todas).