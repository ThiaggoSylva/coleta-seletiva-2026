# Tasks

## 1. Revisão do planejamento (gate F13)

- [x] 1.1 Validar a mudança com `openspec validate f13-importacao-curadoria --strict` e revisar proposal, specs, design e tasks com a equipe; verificar sucesso do comando e registro da revisão antes de tocar em código (RF-28; RN-14; CA-17–CA-19; DT-43, DT-44).

## 2. Domínio e persistência

- [x] 2.1 Criar `LoteImportacao` e `PontoImportado` em `Domain/Entidades`, com `Situacao`, `PendenciaDeTipo`, `DuplicadoDeId` e `PontoDeColetaId` anulável, e emendar `PontoDeColeta` com `OrigemTipo` e `LoteImportacaoId`; verificar com teste unitário que candidato não é ponto e que o enum `StatusPonto` não ganhou estado novo (RF-28; RN-14; DT-43).
- [x] 2.2 Criar `IEntityTypeConfiguration<T>` para as duas entidades em `Infrastructure/Persistencia/Configuracoes`, com índice único em `PontoImportado` para impedir dupla aprovação; verificar com `dotnet build` e inspeção da migration gerada (RN-14; DT-43).
- [x] 2.3 Gerar migration aditiva e reversível com as tabelas `LoteImportacao` e `PontoImportado` e as colunas em `PontoDeColeta`; verificar aplicação e reversão em banco de teste local (DT-43).

## 3. Importação de planilha

- [x] 3.1 Implementar `IImportadorDePontos` para CSV e XLSX via ClosedXML, com validação de extensão, assinatura, codificação e cabeçalho antes de ler linhas e limites configuráveis de tamanho e linhas; verificar com testes unitários de arquivo válido, extensão inválida, cabeçalho ausente e excesso de limite (RNF-12; CA-17; DT-43).
- [x] 3.2 Implementar o caso de uso de importação que cria `LoteImportacao` e `PontoImportado` Pendentes, marcando `PendenciaDeTipo` quando o tipo não for habilitado e descartando colunas não mapeadas; verificar com teste de integração que nenhum `PontoDeColeta` é criado e que coluna extra não aparece em log nem resposta (RF-28; RN-14; RNF-13; CA-17; DT-43).
- [x] 3.3 Implementar idempotência do lote pelo hash do arquivo e do candidato por origem, identificador na fonte e chave normalizada; verificar com teste de integração de reenvio do mesmo arquivo e da mesma origem (RN-14; CA-17; DT-44).

## 4. Semeadura por fonte pública

- [x] 4.1 Implementar o modo semeadura reusando `IFontePublicaDePontos`, habilitado por configuração, gerando apenas candidatos com atribuição ODbL; verificar com teste de integração que, com a flag desligada, a rota responde 404/409 e nenhum candidato é criado (RF-23 emenda; RF-28; RN-14; CA-17; DT-35; DT-43).
- [x] 4.2 Tratar indisponibilidade da fonte como aviso no lote, sem erro da curadoria, e gravar a atribuição por candidato; verificar com teste de integração com fonte indisponível (DT-43).

## 5. Fila de curadoria

- [x] 5.1 Implementar aprovação que roda as validações do RF-08 e cria `PontoDeColeta` com `OrigemTipo` e `LoteImportacaoId` na mesma transação, marcando o candidato como Aprovado e registrando `Auditoria`; verificar com teste de integração de sucesso e de falha de validação (RF-28; RN-14; CA-18; DT-43).
- [x] 5.2 Implementar correção de candidato (nome, endereço, tipo, coordenadas, horário) e rejeição com motivo obrigatório; verificar com testes de integração que correção remove `PendenciaDeTipo` e que rejeição sem motivo devolve 400 (RF-28; RN-14; CA-17; DT-43).
- [x] 5.3 Implementar tratamento de colisão de nome único com 409, mantendo o candidato Pendente; verificar com teste de integração (decisão Q4, 2026-12-06).
- [x] 5.4 Implementar concorrência na aprovação via índice único e checagem de situação; verificar com teste de integração de duas aprovações simultâneas (RN-14; CA-18; DT-43).

## 6. Deduplicação

- [x] 6.1 Implementar detecção de duplicata por 50 m somados a `ToleranciaMetros = 0,5`, com nome normalizado **ou** endereço normalizado, apontando o registro mais próximo em `DuplicadoDeId`; verificar com teste unitário de normalização e teste de integração de proximidade (RN-14; CA-19; DT-44).
- [x] 6.2 Bloquear aprovação de candidato com duplicata ativa e liberar quando o original for rejeitado; verificar com teste de integração (RN-14; CA-19; DT-44).

## 7. API e erros

- [x] 7.1 Expor rotas de importação e curadoria sob `/api/v1/pontos/importacoes`, com policies de Administrador, erros 400/403/404/409/413/422/429 em `ProblemDetails`, OpenAPI e filtro da fila por município; verificar com testes de integração por papel, filtro e asserção sobre o documento OpenAPI (RF-28; RN-14; CA-17; DT-43).
- [x] 7.2 Garantir que candidato Pendente ou Rejeitado não apareça na consulta pública, em `GET /pontos/opcoes`, relatórios, retiradas ou volumes; verificar com testes de integração (RN-14; RF-08 emenda).

## 8. Testes de integração e privacidade

- [x] 8.1 Cobrir isolamento A/B com identificadores conhecidos de outra organização para lotes e candidatos; verificar com testes de integração 404 e ausência de vazamento (RNF-05; CA-17).
- [x] 8.2 Cobrir privacidade: teste que falha se surgir campo não previsto em log, resposta ou relatório (RNF-13; CA-17).
- [x] 8.3 Cobrir auditoria append-only para aprovação, correção e rejeição; verificar com teste de integração (RNF-05; CA-18).

## 9. Coerência e entrega

- [x] 9.1 Executar `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` e registrar resultados; verificar ausência de regressão (CA-17–CA-19).
- [x] 9.2 Revisar o diff em relação à `main` para confirmar ausência de segredo, dado pessoal, dependência não autorizada ou alteração de contrato existente; verificar com inspeção do diff (RNF-10, RNF-11).
- [x] 9.3 Conferir rastreabilidade RF-28, RF-08 (emenda), RF-23 (emenda), RN-14, RNF-12, RNF-13, CA-17–CA-19, DT-43, DT-44, F13, com matriz no PR (F13).
- [x] 9.4 Arquivar a mudança OpenSpec após a entrega, consolidando a spec em `openspec/specs/importacao-e-curadoria-de-pontos/spec.md` e registrando as pendências no PR.

## Workflow follow-up

- PR #45 aberto da branch `feat/f13-importacao-curadoria` para `main` usando `.github/pull_request_template.md`, com as verificações e aprovações exigidas.
- Integrado na `main` por squash no commit `46dffc3`, respeitando revisões, checks e proteções da branch; a branch foi apagada.
- Mudança OpenSpec arquivada com o resultado e as pendências registrados no PR.