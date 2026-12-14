# importacao-e-curadoria-de-pontos Specification

## Purpose

Define como a plataforma importa bases existentes de pontos de coleta (planilhas de secretarias e
recortes do OpenStreetMap) em candidatos, e como o Administrador cura esses candidatos antes de
qualquer publicação, preservando o contrato de `PontoDeColeta` do RF-08, o isolamento por
organização e a privacidade de dados pessoais.

## Requirements

### Requirement: Planilha importada vira candidatos, nunca ponto

O sistema SHALL aceitar a importação de planilha CSV ou XLSX contendo colunas mapeadas (nome,
endereço, tipo de resíduo, coordenadas e horário de funcionamento) e SHALL gerar um `LoteImportacao`
com `PontoImportado` em situação Pendente para cada linha válida. O sistema MUST NOT criar
`PontoDeColeta` durante a importação, nem expor candidato pendente na consulta pública,
em `GET /pontos/opcoes`, em relatórios, retiradas ou volumes. (RF-28; RN-14; CA-17; DT-43)

#### Scenario: Importação cria apenas candidatos

- **WHEN** o Administrador envia uma planilha válida dentro dos limites configurados
- **THEN** o sistema cria um lote com candidatos Pendentes e nenhum ponto de coleta é criado

#### Scenario: Candidato pendente não aparece publicamente

- **WHEN** um cidadão consulta pontos ou opções de ponto
- **THEN** nenhum candidato Pendente ou Rejeitado é retornado

#### Scenario: Arquivo excede limite

- **WHEN** o arquivo excede o tamanho ou o número de linhas configurados
- **THEN** a API responde 413 com `ProblemDetails` e nenhum candidato é gravado

### Requirement: Validação de planilha antes da leitura

O sistema SHALL validar extensão, assinatura, codificação e cabeçalho antes de ler qualquer linha, e
SHALL recusar arquivos inválidos com 400, sem gravar lote nem candidato. Células com fórmula SHALL
ser tratadas como texto, nunca avaliadas. (RNF-12; CA-17; DT-43)

#### Scenario: Extensão inválida é recusada

- **WHEN** o Administrador envia arquivo com extensão não suportada
- **THEN** a API responde 400 e nenhum lote é criado

#### Scenario: Cabeçalho ausente é recusado

- **WHEN** o arquivo não contém as colunas mapeadas obrigatórias
- **THEN** a API responde 400 listando as colunas ausentes

#### Scenario: Fórmula não é avaliada

- **WHEN** uma célula contém fórmula
- **THEN** o valor é lido como texto literal e nenhuma execução ocorre

### Requirement: Curadoria exclusiva do Administrador

O sistema SHALL permitir que apenas o Administrador aprove, corrija ou rejeite candidatos, com motivo
obrigatório na rejeição. Operador e Cidadão MUST NOT acessar a fila nem executar essas operações.
(RF-28; RN-14; CA-17; DT-43)

#### Scenario: Administrador aprova candidato válido

- **WHEN** o Administrador aprova um candidato sem pendência
- **THEN** o ponto é criado e o candidato passa a Aprovado

#### Scenario: Operador é negado

- **WHEN** um Operador tenta aprovar, corrigir ou rejeitar um candidato
- **THEN** a API responde 403 e o candidato permanece inalterado

#### Scenario: Rejeição exige motivo

- **WHEN** o Administrador tenta rejeitar sem motivo
- **THEN** a API responde 400 e o candidato permanece Pendente

### Requirement: Aprovação reusa validações de ponto

A aprovação SHALL rodar as validações do RF-08 (município atendido, tipos habilitados, coordenadas,
horário no mesmo dia, nome único por organização) e SHALL criar o `PontoDeColeta` com `OrigemTipo`
e `LoteImportacaoId` na mesma transação que marca o candidato como Aprovado e registra `Auditoria`.
Se qualquer validação falhar, MUST NOT criar ponto nem alterar o candidato. (RF-28; RN-14; CA-18;
DT-43)

#### Scenario: Aprovação cria ponto e audita

- **WHEN** o Administrador aprova um candidato sem pendência
- **THEN** o ponto é criado com origem e lote, o candidato fica Aprovado e a auditoria é gravada
  na mesma transação

#### Scenario: Validação falha bloqueia tudo

- **WHEN** a aprovação falha em uma validação do RF-08
- **THEN** nenhum ponto é criado, o candidato permanece Pendente e nenhum registro de auditoria
  é gravado

#### Scenario: Colisão de nome devolve 409

- **WHEN** a aprovação colide com o índice único de nome por organização
- **THEN** a API responde 409, o candidato permanece Pendente e o Administrador deve corrigir o nome

### Requirement: Tipo não reconhecido bloqueia aprovação

Quando o tipo de resíduo do candidato não corresponder a um tipo habilitado da organização, o
sistema SHALL marcar `PendenciaDeTipo` e MUST NOT permitir aprovação até a correção. O sistema MUST
NOT criar tipo novo automaticamente. (RF-28; RN-14; CA-18; DT-43)

#### Scenario: Tipo desconhecido gera pendência

- **WHEN** a linha informa tipo não habilitado na organização
- **THEN** o candidato é criado com `PendenciaDeTipo` e a aprovação é bloqueada

#### Scenario: Correção libera aprovação

- **WHEN** o Administrador corrige o tipo para um habilitado
- **THEN** a pendência é removida e a aprovação passa a ser permitida

#### Scenario: Tipo novo não é criado

- **WHEN** a planilha informa tipo inexistente no catálogo da organização
- **THEN** nenhum tipo de resíduo é criado e o candidato permanece com pendência

### Requirement: Deduplicação por proximidade e nome/endereço

O sistema SHALL detectar candidatos duplicados por raio de 50 m somado a `ToleranciaMetros = 0,5`,
com nome normalizado **ou** endereço normalizado, considerando pontos da organização e candidatos
pendentes, e SHALL apontar o registro mais próximo em `DuplicadoDeId`. Candidato com duplicata
MUST NOT ser aprovado enquanto o original estiver Pendente ou o ponto correspondente existir.
(RN-14; CA-19; DT-44)

#### Scenario: Duplicata é apontada

- **WHEN** um candidato novo está a até 50 m de um ponto ou candidato pendente com nome ou
  endereço normalizado igual
- **THEN** o candidato recebe `DuplicadoDeId` apontando para o registro mais próximo

#### Scenario: Aprovação de duplicata é bloqueada

- **WHEN** o Administrador tenta aprovar um candidato com duplicata ativa
- **THEN** a API responde 409 e o candidato permanece Pendente

#### Scenario: Original rejeitado libera a duplicata

- **WHEN** o registro original é rejeitado
- **THEN** a duplicata deixa de estar bloqueada e pode ser aprovada

### Requirement: Idempotência do lote e do candidato

O sistema SHALL identificar o lote pelo hash do arquivo e o candidato por origem, identificador na
fonte e chave normalizada, de modo que reenvio do mesmo arquivo ou da mesma origem não gere
duplicatas. (RN-14; CA-17; DT-44)

#### Scenario: Reenvio do mesmo arquivo não duplica

- **WHEN** o Administrador reenvia o mesmo arquivo
- **THEN** o sistema retorna o lote existente sem criar novos candidatos

#### Scenario: Mesma origem não duplica candidato

- **WHEN** a mesma origem e identificador na fonte são importados novamente
- **THEN** o candidato existente é reutilizado em vez de criar outro

### Requirement: Semeadura opcional por fonte pública

O sistema SHALL oferecer a importação por recorte do OpenStreetMap apenas quando habilitada por
configuração, gerando candidatos (nunca pontos) com atribuição ODbL preservada. Indisponibilidade
da fonte SHALL virar aviso no lote, nunca erro da curadoria. (RF-23 emenda; RF-28; RN-14; CA-17;
DT-35; DT-43)

#### Scenario: Semeadura desligada por padrão

- **WHEN** a configuração de semeadura está desligada
- **THEN** a rota de importação por fonte pública responde 404 ou 409 e nenhum candidato é criado

#### Scenario: Semeadura cria candidatos com atribuição

- **WHEN** a semeadura está habilitada e a fonte responde
- **THEN** candidatos são criados com atribuição ODbL gravada no candidato e no futuro ponto

#### Scenario: Fonte indisponível vira aviso

- **WHEN** a fonte pública não responde
- **THEN** o lote é criado com aviso e a curadoria permanece disponível

### Requirement: Privacidade de colunas não mapeadas

O sistema SHALL ler e persistir somente as colunas mapeadas. Colunas extras (CPF, telefone, nome de
contato, endereço de retirada) MUST ser descartadas sem entrar em log, resposta, relatório ou
auditoria. Candidato e lote MUST NOT ser acessíveis a outra organização. (RNF-13; RNF-05; CA-17;
DT-43)

#### Scenario: Coluna extra é descartada

- **WHEN** a planilha contém coluna não mapeada com dado pessoal
- **THEN** o valor não aparece em log, resposta ou relatório do lote

#### Scenario: Isolamento entre organizações

- **WHEN** o Administrador da organização A tenta ler ou alterar lote ou candidato da organização B
- **THEN** a API responde 404 e nenhum dado da organização B é retornado

### Requirement: Auditoria append-only da curadoria

O sistema SHALL registrar em `Auditoria`, na mesma transação, a aprovação, a correção e a rejeição
de candidatos, com autor e data, sem permitir alteração ou exclusão posterior. (RNF-05; CA-18;
DT-43)

#### Scenario: Aprovação gera auditoria

- **WHEN** o Administrador aprova um candidato
- **THEN** um registro de auditoria é gravado com autor e data, na mesma transação

#### Scenario: Rejeição gera auditoria com motivo

- **WHEN** o Administrador rejeita um candidato com motivo
- **THEN** um registro de auditoria é gravado contendo o motivo

### Requirement: Concorrência na aprovação

O sistema SHALL impedir a aprovação concorrente do mesmo candidato por meio de índice único em
`PontoImportado` e checagem de situação na transação. (RN-14; CA-18; DT-43)

#### Scenario: Segunda aprovação concorrente falha

- **WHEN** duas requisições de aprovação do mesmo candidato chegam simultaneamente
- **THEN** apenas uma é bem-sucedida e a outra responde 409 ou 404 sem criar ponto duplicado
