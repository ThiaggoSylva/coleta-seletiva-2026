# F10 — impacto, verificação e administração da plataforma

## Why

A v2 precisa de impacto ambiental estimado a partir dos volumes reais, de transparência pública
opcional por organização e de um papel global que verifique organizações e mantenha os fatores de
impacto. Sem isso, RF-17 a RF-22, RN-09, RN-10, RNF-06 e RNF-07 e CA-08 a CA-10 continuam sem
verificação, e o último placeholder de roadmap (`transparencia-impacto`) não pode ser substituído.

## What Changes

- Novo papel **Administrador da plataforma**, sem organização e sem acesso a dados pessoais,
  provisionado por configuração na inicialização.
- **Fatores de impacto** globais e versionados por tipo, com valor, unidade, fonte, versão e vigência.
  Corrigir cria nova versão e encerra a anterior; o fator nunca é editado.
- **Estimativa de impacto** por período e tipo, com fator vigente na data de cada registro, sempre
  rotulada, com fonte e versão; ajustes de volume corrigem a estimativa e tipos sem fator ficam fora.
- **Transparência pública** opcional por organização, com estimativa agregada e sem dados pessoais.
- **Verificação de organizações** com estados Não verificada, Em análise, Verificada e Rejeitada,
  motivo obrigatório em rejeição/revogação, histórico append-only e auditoria.
- **Selo e prioridade** na consulta pública, com organizações verificadas antes e não verificadas
  ainda consultáveis.
- Remoção do placeholder `transparencia-impacto` do catálogo de "em breve".
- Tela da plataforma para a fila de verificação e os fatores; tela pública de transparência; opção
  de publicação no perfil da organização.

## Impact

- PRD: `docs/prd-desafios.md` §7.2 (RF-17–RF-22), §7.3, §7.4 (RN-09, RN-10), §8 (RNF-06, RNF-07),
  §9 (CA-08–CA-10) e a revisão de produto §12.5.
- TDD: `docs/tdd.md` `DT-30`–`DT-32` e seção 15.
- Backend: nova migration aditiva (`FatorImpacto`, `VerificacaoOrganizacao`,
  `Organizacao.ImpactoPublico`), policy da plataforma, escopo global no tenant, endpoints de
  plataforma, organização e público.
- Frontend: rotas `/plataforma/*`, `/transparencia` e `/transparencia/:id`; link no cabeçalho e rodapé.
- Fora de escopo: deploy no MonsterASP.NET (`DT-33`), valores reais de fatores sem fonte validada,
  edição de fatores já usados, verificação automática e qualquer acesso da plataforma a PII.
