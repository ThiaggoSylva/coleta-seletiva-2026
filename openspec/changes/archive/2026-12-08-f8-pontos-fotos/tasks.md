# Tasks

A fase é entregue em dois PRs coesos: **F8-A** (grupos 1 a 4) e **F8-B** (grupo 5). Os grupos 6 a 8
fecham cada PR e a fase.

## 1. Revisão do planejamento (gate F8)

- [x] 1.1 Validar a mudança com `openspec validate f8-pontos-fotos --strict` e revisar proposal, spec, design e tasks com a equipe; verificar o sucesso do comando e registrar a revisão antes de tocar em código (RF-04–RF-10; RN-01–RN-04; CA-02–CA-05; DT-45–DT-49).

## 2. Domínio e persistência (F8-A)

- [x] 2.1 Criar `FatorPontos` em `Domain/Pontos`, com organização, tipo, fator `decimal(12,3)` e vigência, validando sobreposição por `(OrganizacaoId, TipoResiduoId)` e fator maior ou igual a zero; verificar com teste unitário de vigência sobreposta e de fator negativo (RF-04; RN-01; DT-45).
- [x] 2.2 Criar `LancamentoPontos` append-only com cidadão, organização, `RegistroVolumeId`, fator copiado, pontos inteiros, tipo Crédito/Correção/Pendência, instante e motivo, com unicidade lógica do crédito por registro e sem setters públicos de correção; verificar com teste unitário de soma de saldo e de tentativa de alteração recusada (RF-05, RF-08; RN-02; DT-45).
- [x] 2.3 Criar `FaixaNivel` global com nome, pontos mínimos e ordem, validando mínimos únicos e crescentes; verificar com teste unitário de faixa inválida (RF-07; RN-04; DT-46).
- [x] 2.4 Criar `CodigoCidadao` com código Crockford Base32 e dígito verificador, unicidade global, estado ativo e data de geração, invalidando o anterior na regeneração; verificar com teste unitário de geração, verificação do dígito e regeneração (RF-06; DT-47).
- [x] 2.5 Criar `FotoPonto` em `Domain/Fotos` com ponto, organização, nome opaco, tipo, tamanho, dimensões, hash, estado Pendente/Aprovada/Rejeitada/Removida, motivo, autor e datas; verificar com teste unitário de transições permitidas e proibidas (RF-09, RF-10; DT-48; DT-49).
- [x] 2.6 Criar `IEntityTypeConfiguration<T>` das cinco entidades em `Infrastructure/Persistencia/Configuracoes`, com índices únicos de fator por vigência, código, hash por ponto e crédito por registro, e FKs sem cascade físico; verificar com `dotnet build` e inspeção da migration (RN-01–RN-04; DT-45–DT-49).
- [x] 2.7 Gerar migration aditiva e reversível das cinco tabelas; verificar aplicação e reversão em banco SQL real de teste (DT-45–DT-49).

## 3. Motor de pontos (F8-A)

- [x] 3.1 Implementar o cálculo de pontos com o fator vigente na `DataLocal`, piso do total e zero pontos quando não há fator; verificar com testes unitários dos números de CA-02 (4,250 kg de papel a 2 pontos/kg = 8; 3,000 L de óleo a 5 pontos/L = 15) e de tipo sem fator (RF-04, RF-05; RN-01; CA-02; DT-45).
- [x] 3.2 Integrar o crédito ao caso de uso que grava o registro de retirada na mesma transação, com chave idempotente e rollback conjunto; verificar com teste de integração de sucesso, de falha forçada e de reprocessamento do mesmo registro (RF-05; RNF-02; CA-02; CA-05; DT-45).
- [x] 3.3 Integrar a identificação por código ao recebimento em ponto, creditando somente com cidadão identificado; verificar com teste de integração com código ativo, sem código e com código inativo (RF-05, RF-06; RN-03; CA-03; DT-47).
- [x] 3.4 Implementar a correção por ajuste com recálculo, lançamento compensatório, lock na linha do registro original e limite de saldo em zero com pendência do excedente; verificar com teste de integração dos números de CA-03 e de concorrência entre dois ajustes (RF-08; RN-02; CA-03; DT-45).
- [x] 3.5 Registrar auditoria de crédito, correção e pendência na mesma transação, sem dado pessoal; verificar com teste de integração que o registro existe e não contém PII (RN-02; RNF-05; CA-03).

## 4. Extrato, níveis e código (F8-A)

- [x] 4.1 Implementar a semeadura idempotente de faixas por configuração e a derivação do nível na consulta; verificar com teste de integração de inicialização repetida e de nível pelo acumulado, não pelo saldo (RF-07; RN-04; CA-03; DT-46).
- [x] 4.2 Expor `GET /api/v1/pontos/extrato` e `GET /api/v1/pontos/extrato/{lancamentoId}` com paginação e isolamento do cidadão; verificar com teste de integração por papel, de paginação e de acesso a lançamento de outro cidadão com 404 (RF-07; RNF-04; CA-03; CA-05; DT-46).
- [x] 4.3 Expor `GET/PUT /api/v1/organizacao/fatores-pontos` somente para Administrador, com validação de vigência e de tipo habilitado, e fator usado apenas encerrado e substituído; verificar com teste de integração por papel, vigência sobreposta e alteração de fator já usado (RF-04; RN-01; CA-02; DT-45).
- [x] 4.4 Expor `GET /api/v1/cidadania/codigo` e `POST /api/v1/cidadania/codigo/regenerar` para o próprio cidadão e `POST /api/v1/operacao/codigos/{codigo}/identificar` para Administrador e Operador, com limite de taxa e resposta mínima; verificar com teste de integração de regeneração, código inativo e ausência de PII na resposta (RF-06; DT-47).
- [x] 4.5 Implementar as telas de fatores de pontos, extrato com saldo e nível, exibição e regeneração do código com QR renderizado no cliente e identificação no recebimento; verificar com testes de componente e E2E de J-02, navegação por papel e estados vazios (RF-04–RF-07; CA-02; CA-03; DT-46; DT-47).
- [x] 4.6 Remover o placeholder `extrato-pontos` do catálogo e da navegação de F12 e ajustar os testes afetados; verificar com a suíte de placeholders e com a navegação por papel (DT-38; TDD 12.3).

## 5. Fotos de pontos (F8-B)

- [x] 5.1 Implementar o adaptador de storage em pasta configurável fora de `wwwroot`, com nome opaco gerado pelo servidor, proteção contra path traversal e descarte de temporários; verificar com teste unitário de nome gerado e de caminho manipulado (RF-09; RNF-03; DT-48).
- [x] 5.2 Implementar a validação de upload por assinatura e decodificação real, limites de formato, tamanho, dimensões e quantidade por ponto, reencode com SkiaSharp sem EXIF/GPS e hash contra duplicata; verificar com testes de arquivo válido, assinatura falsa, corrompido, acima do limite, com GPS e duplicado (RF-09; RNF-03; CA-04; DT-48).
- [x] 5.3 Expor `POST /api/v1/pontos/{pontoId}/fotos` e `GET /api/v1/pontos/{pontoId}/fotos` para Administrador e Operador da organização, com upload nascente Pendente; verificar com teste de integração por papel, de limite de fotos e de isolamento A/B (RF-09; CA-04; DT-48).
- [x] 5.4 Expor aprovar, rejeitar e remover somente para Administrador, com motivo obrigatório em rejeitar e remover, auditoria na mesma transação e remoção lógica de efeito imediato; verificar com teste de integração de cada transição, de ausência de motivo e de auditoria (RF-09, RF-10; CA-04; DT-49).
- [x] 5.5 Expor `GET /api/v1/publico/pontos/{pontoId}/fotos/{fotoId}` anônimo, somente para foto Aprovada, com `nosniff` e cache curto; verificar com teste de integração que Pendente, Rejeitada e Removida respondem 404 e que o binário servido não contém EXIF/GPS (RF-09, RF-10; CA-04; DT-49).
- [x] 5.6 Implementar as telas de upload e lista administrativa, decisão de aprovação e galeria pública no detalhe do ponto; verificar com testes de componente e E2E de J-03, visibilidade por papel e teclado (RF-09, RF-10; CA-04; DT-49).

## 6. Contrato e documentação

- [x] 6.1 Documentar no OpenAPI as rotas da fase, os corpos e os erros 400/401/403/404/409/413/415/422/429; verificar com asserção sobre o documento gerado (RF-04–RF-10; DT-45–DT-49).
- [x] 6.2 Documentar a configuração de pasta e limites de foto e a semeadura de faixas, sem valores de faixa no repositório; verificar por inspeção do README e do arquivo de configuração de exemplo (RNF-03; DT-46; DT-48).
- [x] 6.3 Atualizar a matriz de rastreabilidade do PR com RF-04–RF-10, RN-01–RN-04, RNF-02–RNF-04, CA-02–CA-05, DT-45–DT-49 e a divisão F8-A/F8-B (F8). Matriz em `pr.md`.

## 7. Qualidade e verificação

- [x] 7.1 Executar `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, build e testes do frontend; registrar resultados e ausência de regressão (CA-02–CA-05).
- [x] 7.2 Cobrir isolamento A/B e privacidade em fotos, fatores e lançamentos; verificar com testes de integração que nenhuma resposta ou log contém dado pessoal nem conteúdo binário (RNF-02; RNF-04; CA-04; CA-05).
- [x] 7.3 Revisar o diff em relação à `main` para confirmar ausência de segredo, dado pessoal, dependência não autorizada e alteração de contrato existente; verificar por inspeção do diff (RNF-02; RNF-04).

## Workflow follow-up

- Abrir o PR de F8-A da branch `feat/f8-pontos-fotos` para `main` usando `.github/pull_request_template.md`, após as verificações e aprovações exigidas.
- Abrir o PR de F8-B na sequência, citando a dependência de F8-A e os critérios CA-04.
- Integrar na `main` somente por meio de PR, respeitando revisões, checks e proteções da branch.
- Arquivar a mudança OpenSpec após a entrega dos dois PRs e registrar o resultado e as pendências.

### Entrega registrada

- A F8-A e a F8-B foram entregues no mesmo PR, o [#25](https://github.com/ThiaggoSylva/coleta-seletiva-2026/pull/25) (`feat/f8-pontos-fotos` → `main`), mesclado no commit `9076b10`.
- CI verde na branch (run `47943921422`), no PR (run `47944806201`) e na `main` (run `47945513903`).
- Item 6.3 concluído: a matriz de rastreabilidade está em `pr.md`, com RF-04–RF-10, RN-01–RN-04, RNF-02–RNF-04, CA-02–CA-05, DT-45–DT-49 e a divisão F8-A/F8-B.
