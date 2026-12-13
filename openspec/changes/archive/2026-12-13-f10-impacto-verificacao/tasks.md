# Tarefas — F10

## 1. Planejamento

- [x] 1.1 Validar a mudança (RF-17–RF-22; RN-09–10; RNF-06–07; DT-30–32), revisar as tarefas e registrar a aprovação no PR antes de tocar em código.

## 2. Domínio e persistência

- [x] 2.1 Criar `FatorImpacto` com valor, unidade, fonte, versão, vigência e encerramento, com testes de domínio.
- [x] 2.2 Criar `VerificacaoOrganizacao` append-only e as transições com motivo obrigatório, com testes de domínio.
- [x] 2.3 Adicionar `Organizacao.ImpactoPublico` e a migration aditiva `F10ImpactoEVerificacao`.

## 3. Papel e isolamento da plataforma

- [x] 3.1 Criar o papel `AdministradorDaPlataforma`, a policy `SomenteAdministradorDaPlataforma` e o escopo global no tenant.
- [x] 3.2 Provisionar o primeiro Administrador da plataforma por configuração, sem rota pública, e documentar as variáveis.
- [x] 3.3 Garantir que a área da plataforma não projete dados pessoais e testar a matriz de acesso por papel.

## 4. Impacto

- [x] 4.1 Implementar o serviço de fatores globais com encerramento de vigência e recusa de sobreposição.
- [x] 4.2 Implementar o cálculo por registro, com agrupamento por unidade, fontes, versões e tipos sem fator, com testes.
- [x] 4.3 Expor os endpoints de fatores da plataforma, estimativa da organização e publicação da transparência, com auditoria.
- [x] 4.4 Expor a lista pública de organizações e a transparência por organização, sem PII, e incluir selo e prioridade na busca de pontos.

## 5. Verificação

- [x] 5.1 Expor a fila da plataforma e as decisões de verificação com motivo e auditoria, com testes de integração.
- [x] 5.2 Cobrir CA-08, CA-09 e CA-10 em `ImpactoEVerificacaoApiTests`, incluindo 403 e ausência de PII.

## 6. Frontend

- [x] 6.1 Criar a área `/plataforma` com fila de verificação e fatores de impacto, protegida pelo papel da plataforma.
- [x] 6.2 Criar a página pública `/transparencia` e o detalhe com estimativa, fonte, versão e aviso.
- [x] 6.3 Adicionar a opção de publicar/ocultar a estimativa no perfil da organização.
- [x] 6.4 Remover o placeholder de transparência do roadmap e ajustar navegação, testes e E2E.

## 7. Verificação final e entrega

- [x] 7.1 Rodar build, testes unitários e de frontend, formatação e validar `openspec validate f10-impacto-verificacao --strict`.
- [x] 7.2 Abrir o PR para a `main` com rastreabilidade, testes executados, riscos e pendências (deploy fora de escopo).
- [x] 7.3 Arquivar a mudança OpenSpec após a entrega, consolidando a spec em `openspec/specs/impacto-e-verificacao/spec.md`.
