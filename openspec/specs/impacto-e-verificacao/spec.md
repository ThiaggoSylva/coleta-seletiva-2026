# impacto-e-verificacao Specification

## Purpose

Define os fatores de impacto globais e versionados, a estimativa por período com fonte e versão, a
transparência pública opcional, a verificação de organizações com auditoria e o selo e a prioridade
na consulta pública, sem expor dados pessoais.

## Requirements

### Requirement: Fatores de impacto versionados

O Administrador da plataforma SHALL manter fatores de impacto globais por tipo, com valor, unidade,
fonte, versão e vigência. Corrigir um fator MUST criar nova versão e encerrar a anterior, sem editar
o fator já usado, e MUST NOT permitir versão repetida nem vigência sobreposta para o mesmo tipo.
(RF-17; DT-30)

#### Scenario: Administrador da plataforma cria a primeira versão

- **WHEN** o Administrador da plataforma informa tipo, valor positivo, unidade, fonte, versão e início
- **THEN** a API responde 201 com o fator criado e o fator passa a valer a partir do início informado

#### Scenario: Versão repetida é recusada

- **WHEN** o Administrador da plataforma tenta criar uma versão já existente para o mesmo tipo
- **THEN** a API responde 409 e nenhum fator é gravado

#### Scenario: Nova versão encerra a anterior

- **WHEN** o Administrador da plataforma cria uma versão com início posterior
- **THEN** a versão anterior é encerrada na véspera e o valor antigo permanece inalterado

#### Scenario: Administrador da organização não cria fator global

- **WHEN** um Administrador de organização chama a rota de fatores da plataforma
- **THEN** a API responde 403

### Requirement: Estimativa de impacto com fonte e versão

O sistema SHALL estimar o impacto por período e tipo usando `quantidade real × fator vigente na data
local de cada registro`, SHALL agrupar totais por unidade do fator sem somar unidades diferentes e
SHALL identificar a estimativa, a fonte e a versão usadas. Tipo sem fator MUST NOT gerar estimativa.
Ajustes de volume SHALL corrigir a estimativa, e um fator novo MUST NOT reescrever estimativas
passadas. (RF-18; RN-09; RNF-07)

#### Scenario: Estimativa usa o fator vigente

- **WHEN** existem 10.000 kg de um tipo e o fator vigente é 1,500 kgCO2e/kg
- **THEN** a estimativa do período mostra 15.000 kgCO2e, com fonte e versão

#### Scenario: Tipo sem fator fica fora

- **WHEN** um tipo tem volume no período mas nenhum fator vigente
- **THEN** ele não aparece nos itens e é listado em `tiposSemFator`

#### Scenario: Ajuste corrige a estimativa

- **WHEN** um ajuste negativo é registrado no período
- **THEN** a estimativa cai na proporção do ajuste

#### Scenario: Fator novo não reescreve o passado

- **WHEN** uma nova versão do fator entra em vigor depois do período consultado
- **THEN** a estimativa do período anterior permanece igual

### Requirement: Transparência pública opcional

A organização SHALL poder publicar ou ocultar a estimativa agregada de impacto, e a página pública
MUST exibir a estimativa somente quando a organização estiver publicada e tiver habilitado a
transparência, sempre com o aviso de estimativa, a fonte e a versão, e sem dados pessoais. (RF-19;
RNF-07)

#### Scenario: Organização habilita a transparência

- **WHEN** o Administrador da organização publica a estimativa
- **THEN** a rota pública passa a devolver o agregado do período, sem dados pessoais

#### Scenario: Transparência desabilitada responde 404

- **WHEN** um visitante consulta uma organização sem transparência habilitada
- **THEN** a API responde 404

### Requirement: Verificação de organizações com auditoria

O Administrador da plataforma SHALL analisar, verificar, rejeitar e revogar a verificação de uma
organização, com estados Não verificada, Em análise, Verificada e Rejeitada. Rejeitar e revogar MUST
exigir motivo, e toda decisão MUST ser append-only e auditada. Nenhuma outra pessoa SHALL alterar a
verificação. (RF-20; RF-21; RN-10; DT-31; DT-32)

#### Scenario: Aprovação após análise

- **WHEN** o Administrador da plataforma coloca a organização Em análise e depois a verifica
- **THEN** o estado passa a Verificada e a decisão fica auditada

#### Scenario: Rejeição sem motivo é recusada

- **WHEN** o Administrador da plataforma tenta rejeitar sem motivo
- **THEN** a API responde 400 e o estado não muda

#### Scenario: Revogação exige motivo e audita

- **WHEN** o Administrador da plataforma revoga uma verificação com motivo
- **THEN** o estado volta a Não verificada e a auditoria guarda o motivo

#### Scenario: Fila da plataforma não expõe dados pessoais

- **WHEN** o Administrador da plataforma lista as organizações
- **THEN** a resposta não contém e-mail, telefone, contato ou dado de cidadão

### Requirement: Selo e prioridade na consulta pública

Organizações verificadas SHALL exibir selo e aparecer antes na consulta pública, e as demais SHALL
continuar consultáveis com a indicação de não verificadas. (RF-22)

#### Scenario: Verificada aparece primeiro

- **WHEN** um visitante lista as organizações públicas
- **THEN** as verificadas vêm antes e com `verificada` verdadeiro

#### Scenario: Não verificada continua consultável

- **WHEN** uma organização publicada não está verificada
- **THEN** ela continua na lista, com `verificada` falso

### Requirement: Placeholder substituído pela entrega real

O sistema SHALL remover `transparencia-impacto` do catálogo de "em breve" quando a transparência real
for entregue, mantendo o índice de roadmap público e vazio e respondendo 404 no detalhe removido.
(RF-24; DT-40)

#### Scenario: Índice vazio após a F10

- **WHEN** um visitante consulta o índice de roadmap
- **THEN** a API responde 200 com lista vazia

#### Scenario: Detalhe removido responde 404

- **WHEN** um visitante consulta o detalhe de transparência em "em breve"
- **THEN** a API responde 404 sem ecoar a entrada
