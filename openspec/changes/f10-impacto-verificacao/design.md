# Design — F10

## Contexto

Os volumes são imutáveis e os ajustes entram como registros negativos. A estimativa precisa mudar
quando o volume muda e não pode mudar quando um fator novo entra em vigor. O Administrador da
plataforma é global, mas não pode enxergar dados pessoais nem operar dados de organização além da
verificação.

## Decisões

### Fator de impacto global e versionado

`FatorImpacto` guarda tipo, valor, unidade do fator, fonte, versão, vigência e criação. É global, sem
`OrganizacaoId`. Criar uma versão encerra a vigência anterior na véspera; versões repetidas ou
vigências sobrepostas respondem 409. O cálculo usa o fator vigente na `DataLocal` de cada registro e
agrupa totais por unidade, sem somar unidades diferentes. Tipo sem fator não gera item e aparece em
`tiposSemFator`.

### Escopo da plataforma

`Papeis.AdministradorDaPlataforma` é um papel sem organização. `TenantContext` ganhou
`DefinirEscopoDaPlataforma`; a guarda de tenant libera esse escopo (as rotas são restritas por policy),
e os serviços globais usam `IgnoreQueryFilters` de forma explícita. As respostas da plataforma não
projetam e-mail, telefone ou qualquer dado de cidadão. O primeiro usuário é criado na inicialização
por `Plataforma:Administrador:Email` e `Senha`; sem as variáveis, nada é criado e não há rota pública.

### Verificação append-only

`VerificacaoOrganizacao` guarda organização, estado, motivo, ator e data. O estado atual é a última
decisão. Transições: Não verificada/Rejeitada → Em análise; Em análise → Verificada ou Rejeitada;
Verificada → Não verificada (revogação). Rejeitar e revogar exigem motivo. Toda decisão grava
auditoria com organização, ator global, correlação e motivo.

### Transparência e consulta pública

`Organizacao.ImpactoPublico` é alterado apenas pelo Administrador da organização e auditado. A rota
pública devolve 404 quando a organização não está publicada ou não habilitou a transparência. A lista
pública de organizações e a busca de pontos trazem `verificada`/`organizacaoVerificada` e ordenam as
verificadas antes. Nenhuma resposta pública carrega PII.

### Placeholder

Com a entrega real, o item `transparencia-impacto` sai do catálogo de "em breve" no backend e no
espelho do frontend. O índice continua público e responde 200 com lista vazia; o detalhe responde 404.

## Riscos

- Fonte dos fatores ainda sem validação de domínio para uso real: o produto deve validar antes de
  publicar números; a estimativa é sempre rotulada e não é certificação.
- Ordenar verificadas antes pode reduzir a relevância por distância; a decisão atende RF-22 e fica
  explícita no campo e na ordenação.
- O deploy da v2 no MonsterASP.NET continua um gate operacional separado, com backup, restore e
  migrations ensaiados no provedor.
