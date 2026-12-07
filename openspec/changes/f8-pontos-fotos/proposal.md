# Proposal

## Why

A plataforma registra volume coletado desde F3/F4, mas o cidadão não recebe nada por isso: não há
fator por tipo, não há lançamento de pontos, não há extrato nem nível, e o recebimento em ponto não
tem como identificar quem entregou. Sem esta fase, a promessa de participação da v1.1 fica só no
registro de volume, e as organizações não têm como publicar fotos aprovadas dos seus pontos.

A fase F8 fecha esse trecho de v1.1. Ela é entregue em dois PRs coesos: **F8-A** (pontos, extrato,
níveis e código do cidadão) e **F8-B** (fotos de pontos). A fase só é considerada concluída com os
dois na `main` e `CA-02` a `CA-05` verificados.

## What Changes

- Criar `FatorPontos`, `LancamentoPontos`, `FaixaNivel`, `CodigoCidadao` e `FotoPonto` em
  `Domain/`, com configurações EF em `Infrastructure/Persistencia/Configuracoes` e migration
  aditiva e reversível (DT-45–DT-49).
- Calcular e gravar o crédito de pontos no mesmo caso de uso e na mesma transação que grava o
  `RegistroDeVolume`, com o fator vigente na `DataLocal`, fator copiado no lançamento e nenhum
  erro quando o tipo não tem fator (RF-04, RF-05; RN-01; DT-45).
- Creditar recebimento em ponto apenas quando o Operador identificar o cidadão pelo código pessoal;
  registro sem identificação nunca pontua (RF-05, RF-06; RN-03; DT-47).
- Corrigir pontos exclusivamente por lançamento compensatório em ajuste de volume, com saldo nunca
  negativo e excedente registrado como pendência; lançamentos são append-only (RF-08; RN-02;
  DT-45).
- Expor extrato paginado com saldo, lançamentos e nível derivado de faixas globais semeadas por
  configuração, sem valores fixos no código e sem gestão pela plataforma nesta fase (RF-07;
  RN-04; DT-46).
- Criar o código pessoal do cidadão em Crockford Base32 com dígito verificador, regenerável, sem
  dado pessoal e sem função de autenticação, além da rota de identificação usada pelo Operador
  (RF-06; DT-47).
- Implementar upload de fotos com validação de quantidade, tamanho, tipo por assinatura e
  decodificação, reencode com SkiaSharp removendo EXIF/GPS, hash contra duplicata e nome opaco em
  pasta configurada fora de `wwwroot` (RF-09; RNF-03; DT-48).
- Implementar aprovação, rejeição e remoção lógica de fotos com motivo e auditoria, e serving
  público anônimo apenas de fotos aprovadas, com `nosniff` e cache curto (RF-09, RF-10; DT-49).
- Entregar as telas de fatores de pontos (Administrador), extrato e nível (Cidadão), código do
  cidadão, identificação no recebimento, upload e decisão de fotos na organização e galeria
  pública no detalhe do ponto.
- Remover o placeholder `extrato-pontos` do catálogo e da navegação de F12 na mesma entrega que
  cria a rota real (DT-38; TDD 12.3).
- Registrar no TDD a revisão da fase (seção 14) e as decisões `DT-45` a `DT-49`.

## Capabilities

### New Capabilities

- `pontos-e-fotos`: fatores de pontos por tipo com vigência, crédito transacional e idempotente no
  registro de volume, correções compensatórias, extrato e nível do cidadão, código pessoal de
  identificação, e upload, aprovação, remoção e serving público de fotos de pontos, com isolamento
  por organização e privacidade do cidadão.

### Modified Capabilities

- Nenhuma. As policies, os guardas e a autorização existentes são reutilizados sem alterar os
  requisitos de `acesso-e-contas`, `equipe-da-organizacao`, `isolamento-de-organizacoes`,
  `catalogo-de-residuos` ou `auditoria`. O crédito acompanha os casos de uso de volume já
  existentes, sem mudar o contrato das rotas de retirada e recebimento além dos campos de pontos
  documentados.

## Out of Scope

- Resgate, desconto, prêmio, ranking público ou qualquer valor monetário para pontos (RN-04).
- Crédito retroativo e backfill de volumes registrados antes da entrada da fase (PRD 12.4).
- Gestão visual das faixas de nível pela plataforma: fica na F10; aqui as faixas são configuração
  semeada e somente leitura.
- Armazenamento em nuvem de imagens, edição de foto, detecção automática de conteúdo e moderação
  além da decisão do Administrador.
- Rota, PWA, execução offline e sincronização (F9) e impacto estimado, verificação de organização e
  administração da plataforma (F10).
- Novos segredos, variáveis de ambiente sensíveis ou mudanças de tenant.
- Publicar diretamente em produção: a entrega termina com PR e publicação manual.

## Impact

- **Código:** `ColetaSeletiva.Domain` (`Pontos/` com fator, lançamento, faixa e código; `Fotos/` com
  `FotoPonto`), `ColetaSeletiva.Application` (casos de uso de pontos, extrato, código e fotos,
  opções de configuração), `ColetaSeletiva.Infrastructure` (configurações EF, migration aditiva,
  storage de arquivos, SkiaSharp), `ColetaSeletiva.Api` (rotas de fatores, extrato, código,
  identificação e fotos), `app/frontend` (telas e galeria).
- **API:** rotas novas sob `/api/v1/organizacao/fatores-pontos`, `/api/v1/pontos/extrato`,
  `/api/v1/cidadania/codigo`, `/api/v1/operacao/codigos` e `/api/v1/pontos/{id}/fotos`, mais o
  serving público em `/api/v1/publico/pontos/{id}/fotos/{fotoId}`. Sem quebra de contrato
  existente.
- **Dados:** migration aditiva com cinco tabelas novas; nenhuma alteração destrutiva e nenhum dado
  existente reescrito.
- **Operação:** pasta de fotos configurável fora de `wwwroot`, com permissão de escrita e backup;
  limites de foto e faixas iniciais por configuração; nenhum segredo novo.
- **Dependência:** SkiaSharp para decodificação e reencode das imagens (DT-48).
- **Rastreabilidade:** PRD `docs/prd-desafios.md` 7.1 (RF-04–RF-10), 7.4 (RN-01–RN-04), 8
  (RNF-02–RNF-04), 9 (CA-02–CA-05) e 12.4; TDD seção 14, DT-45–DT-49, fase F8.
