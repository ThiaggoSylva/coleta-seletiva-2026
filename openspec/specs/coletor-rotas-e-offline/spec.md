# coletor-rotas-e-offline Specification

## Purpose

Define o perfil Coletor, a montagem e os estados de rota, a área do coletor instalável e o caminho
offline de execução e sincronização das retiradas, preservando o contrato de execução da v1, o
isolamento por organização e a proteção dos dados guardados no dispositivo.

## Requirements

### Requirement: Papel Coletor vinculado à organização

O sistema SHALL prover o papel Coletor vinculado a uma organização, gerido por Administrador
(criar, editar e inativar), e MUST NOT permitir que Coletor, Operador ou Cidadão gerencie contas de
Coletor. Conta inativada MUST perder acesso imediatamente. (RF-11; RNF-06; CA-10; DT-27)

#### Scenario: Administrador cria coletor

- **WHEN** o Administrador cria uma conta de Coletor na própria organização
- **THEN** o Coletor acessa a área do coletor e vê apenas as rotas atribuídas a ele

#### Scenario: Operador não gerencia coletores

- **WHEN** um Operador tenta criar ou inativar uma conta de Coletor
- **THEN** a API responde 403 e nenhuma conta é alterada

#### Scenario: Coletor inativado perde acesso

- **WHEN** o Administrador inativa a conta de um Coletor com sessão aberta
- **THEN** as requisições seguintes respondem 401 ou 403 e a rota deixa de ser acessível

### Requirement: Rota por organização, data e período

O sistema SHALL permitir que Administrador e Operador montem uma rota por organização, data e
período, contendo apenas retiradas Agendadas da mesma organização, data e período, e SHALL recusar
retirada que já pertença a outra rota ativa. Cada retirada MUST pertencer a no máximo uma rota ativa.
(RF-12; RN-06; CA-07; DT-28)

#### Scenario: Montagem inclui apenas retiradas elegíveis

- **WHEN** o operador monta a rota de uma data e período
- **THEN** a rota contém apenas retiradas Agendadas daquela organização, data e período

#### Scenario: Retirada em duas rotas é recusada

- **WHEN** o operador tenta incluir uma retirada que já está em outra rota ativa
- **THEN** a API responde 409, a segunda rota não é gravada e a primeira permanece inalterada

#### Scenario: Retirada de outra organização é recusada

- **WHEN** o operador informa o identificador de uma retirada de outra organização
- **THEN** a API responde 404 e nenhum item é criado

### Requirement: Ordem sugerida por proximidade

O sistema SHALL sugerir a ordem dos itens por vizinho mais próximo a partir do primeiro item,
usando distância entre as coordenadas dos pontos, e SHALL posicionar ao final, destacadas, as
retiradas sem coordenadas. A ordem MUST ser determinística para o mesmo conjunto de entrada, e a
reordenação manual SHALL ser permitida e preservada. (RF-12; RN-05; CA-07; DT-28)

#### Scenario: Ordem esperada em coordenadas fixas

- **WHEN** a rota é montada com coordenadas conhecidas
- **THEN** a sequência dos itens corresponde ao vizinho mais próximo a partir do primeiro item

#### Scenario: Retirada sem coordenadas vai ao final

- **WHEN** uma retirada da janela não possui coordenadas
- **THEN** ela aparece ao final da rota, marcada como sem localização

#### Scenario: Reordenação manual é preservada

- **WHEN** o operador reordena os itens e salva
- **THEN** a ordem informada é mantida e registrada como manual

### Requirement: Estados da rota e atualização por mudança de retirada

O sistema SHALL manter os estados Planejada, Em andamento, Concluída e Cancelada com transições
fechadas (Planejada → Em andamento → Concluída; Planejada ou Em andamento → Cancelada) e MUST NOT
aceitar transição fora delas. Reagendar ou cancelar uma retirada que pertence a rota ativa SHALL
atualizar a rota e notificar o coletor atribuído. (RF-13; RN-06; CA-07; DT-28)

#### Scenario: Transição válida é aceita

- **WHEN** o coletor inicia a rota Planejada
- **THEN** a rota passa a Em andamento e a mudança fica registrada

#### Scenario: Transição inválida é recusada

- **WHEN** alguém tenta concluir uma rota Cancelada
- **THEN** a API responde 409 e o estado permanece Cancelada

#### Scenario: Reagendamento atualiza a rota e notifica

- **WHEN** uma retirada da rota é reagendada para outra data ou período
- **THEN** a rota deixa de listar a retirada, a versão é incrementada e o coletor recebe notificação

### Requirement: Área do coletor instalável e disponível sem conexão

O sistema SHALL disponibilizar a área do coletor como aplicativo web instalável, com carregamento e
navegação da rota baixada sem conexão, e MUST NOT cachear respostas autenticadas de `/api` no service
worker. Rota baixada SHALL abrir sem rede e a instalação SHALL ser opcional, mantendo a área web
funcional sem ela. (RF-14; RNF-05; RNF-08; CA-06; CA-11; DT-27)

#### Scenario: Rota baixada abre sem conexão

- **WHEN** o coletor baixa a rota, perde a conexão e abre a área do coletor
- **THEN** a rota continua visível com seus itens e a indicação de estado offline

#### Scenario: Service worker não serve API autenticada

- **WHEN** o navegador está offline e a aplicação tenta uma chamada de `/api`
- **THEN** a chamada falha como offline e nenhuma resposta autenticada anterior é servida do cache

#### Scenario: Instalação é opcional

- **WHEN** o coletor usa a área do coletor sem instalar o aplicativo
- **THEN** a rota e a execução funcionam normalmente no navegador

### Requirement: Dados locais cifrados, com expiração e remoção no logout

O sistema SHALL guardar os dados da rota e a fila de execuções em IndexedDB cifrado com AES-GCM e
chave não exportável mantida no dispositivo, SHALL expirar os dados após o período configurado e
MUST apagar banco e chave ao encerrar a sessão. (RNF-05; CA-06; DT-27)

#### Scenario: Encerrar sessão apaga os dados locais

- **WHEN** o coletor encerra a sessão
- **THEN** o banco local e a chave são removidos e a rota não abre mais sem novo download

#### Scenario: Dados vencidos são descartados

- **WHEN** o período de expiração é ultrapassado
- **THEN** os dados locais são apagados e a área pede novo download da rota

#### Scenario: Dados em repouso não são legíveis em claro

- **WHEN** o conteúdo do IndexedDB é inspecionado fora da aplicação
- **THEN** os registros de rota e execução aparecem cifrados e a chave não pode ser exportada

### Requirement: Execução offline com chave única por operação

O sistema SHALL registrar a execução de retirada sem conexão com quantidades por tipo, instante local
e uma chave única gerada no dispositivo antes da gravação local. Repetir a mesma chave MUST NOT criar
segundo registro de volume nem segundo crédito de pontos. (RF-15; RN-07; CA-06; DT-29)

#### Scenario: Execução offline fica pendente

- **WHEN** o coletor registra quantidades sem conexão
- **THEN** a execução é gravada no dispositivo como pendente e o contador de pendências aumenta

#### Scenario: Chave repetida não duplica

- **WHEN** a mesma execução é enviada duas vezes com a mesma chave
- **THEN** existe um único registro de volume e um único crédito de pontos

#### Scenario: Retirada fora da rota é recusada localmente

- **WHEN** o coletor tenta executar uma retirada que não está na rota baixada
- **THEN** a execução não é registrada e a tela informa que a retirada não pertence à rota

### Requirement: Sincronização idempotente em lote

O sistema SHALL enviar as execuções pendentes em lote ao recuperar a conexão, processando cada item
uma única vez por chave e devolvendo o resultado por item (aplicado, conflito ou erro com motivo).
A sincronização MUST ser idempotente e MUST aplicar cada execução na mesma transação da regra de
volume da v1. (RF-16; RN-07; RNF-04; CA-06; DT-29)

#### Scenario: Lote aplica as execuções pendentes

- **WHEN** o coletor reconecta e envia a fila
- **THEN** cada execução válida é aplicada e o resultado por item é exibido

#### Scenario: Reenvio do lote não duplica

- **WHEN** o mesmo lote é reenviado após falha de rede
- **THEN** os itens já aplicados voltam como aplicados sem novo volume nem novo crédito

#### Scenario: Item inválido não derruba o lote

- **WHEN** um item do lote viola uma regra de execução
- **THEN** esse item volta como erro com motivo e os demais são processados normalmente

### Requirement: Conflito de sincronização preservado

O sistema MUST NOT aplicar execução cuja retirada tenha mudado no servidor (cancelada, recusada,
coletada, reagendada ou fora da rota ativa do coletor) e SHALL devolvê-la como conflito, mantendo a
execução no dispositivo até decisão explícita do coletor. A ordem e a versão do servidor prevalecem.
(RN-08; RF-16; CA-06; DT-29)

#### Scenario: Retirada cancelada vira conflito

- **WHEN** a execução offline se refere a retirada cancelada no servidor
- **THEN** nada é aplicado, o item volta como conflito e permanece no dispositivo

#### Scenario: Conflito aguarda decisão

- **WHEN** o coletor vê um conflito
- **THEN** a execução não é descartada nem reaplicada até que ele decida o que fazer

#### Scenario: Retirada reagendada vira conflito

- **WHEN** a retirada foi movida para outra data ou período antes da sincronização
- **THEN** a execução não é aplicada e é devolvida como conflito com o motivo

### Requirement: Isolamento do coletor às próprias rotas

O sistema MUST limitar o Coletor às rotas atribuídas a ele na própria organização, mesmo quando ele
conhece identificadores de outra rota ou de outra organização, e MUST impedir que ele liste, baixe,
execute ou sincronize dados de terceiros. (RNF-06; CA-10; RN-06)

#### Scenario: Rota de outro coletor é negada

- **WHEN** um Coletor solicita a rota atribuída a outro Coletor da mesma organização
- **THEN** a API responde 404 e nenhum dado da rota é retornado

#### Scenario: Rota de outra organização é negada

- **WHEN** um Coletor solicita uma rota de outra organização conhecendo o identificador
- **THEN** a API responde 404 e nenhum dado é retornado

#### Scenario: Sincronização não aplica retirada alheia

- **WHEN** o lote traz uma retirada que não pertence à rota ativa do coletor
- **THEN** o item volta como conflito e nenhum volume é gravado
