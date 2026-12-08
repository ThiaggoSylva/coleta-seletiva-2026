# pontos-e-fotos Specification

## Purpose

Define como a plataforma converte volume registrado em pontos, mostra extrato e nível ao cidadão,
identifica o cidadão no recebimento em ponto pelo código pessoal e publica fotos aprovadas dos
pontos, preservando o caráter append-only dos lançamentos, a imutabilidade dos registros de volume, o
isolamento por organização e a privacidade do cidadão.

## Requirements

### Requirement: Fator de pontos por tipo habilitado

O sistema SHALL permitir que o Administrador da organização defina, por tipo habilitado, o fator de
pontos por unidade com vigência, e MUST NOT permitir vigências sobrepostas para o mesmo tipo nem
fator negativo. Tipo sem fator vigente MUST NOT gerar pontos e MUST NOT causar erro no registro de
volume. (RF-04; RN-01; CA-02; DT-45)

#### Scenario: Administrador define fator

- **WHEN** o Administrador cadastra fator para um tipo habilitado com vigência válida
- **THEN** o fator passa a valer para registros cuja data local esteja dentro da vigência

#### Scenario: Vigência sobreposta é recusada

- **WHEN** o Administrador tenta cadastrar fator que se sobrepõe a outro do mesmo tipo
- **THEN** a API responde 400 e nenhum fator é gravado

#### Scenario: Operador não configura fator

- **WHEN** um Operador tenta ler ou alterar fatores de pontos
- **THEN** a API responde 403 e nada é alterado

#### Scenario: Tipo sem fator não gera pontos

- **WHEN** um volume é registrado para tipo sem fator vigente
- **THEN** o volume é gravado normalmente e nenhum ponto é creditado

### Requirement: Crédito de pontos na mesma transação do volume

O sistema SHALL calcular e gravar o crédito na mesma transação que grava o `RegistroDeVolume`, com
o fator vigente na data local copiado no lançamento. Falha no lançamento MUST desfazer o volume, e
reenvio do mesmo registro MUST NOT duplicar pontos. (RF-05; RN-01; RNF-02; CA-02; CA-05; DT-45)

#### Scenario: Crédito usa o piso do total

- **WHEN** um registro de retirada de 4,250 kg de papel é gravado com fator 2 pontos/kg
- **THEN** são creditados 8 pontos, e o lançamento guarda o fator usado

#### Scenario: Crédito de óleo em litros

- **WHEN** um registro de 3,000 L de óleo é gravado com fator 5 pontos/L
- **THEN** são creditados 15 pontos

#### Scenario: Falha no crédito desfaz o volume

- **WHEN** a gravação do lançamento falha durante o registro do volume
- **THEN** o volume não é gravado e nenhum ponto fica parcialmente creditado

#### Scenario: Reenvio não duplica pontos

- **WHEN** o mesmo registro de volume é processado novamente
- **THEN** o sistema devolve o resultado original e não cria novo lançamento

#### Scenario: Mudança posterior de fator não altera pontos

- **WHEN** o Administrador encerra o fator e cadastra outro para o mesmo tipo
- **THEN** os lançamentos já gravados permanecem com o fator copiado e os pontos não mudam

### Requirement: Elegibilidade e identificação no recebimento em ponto

O sistema SHALL creditar pontos apenas para registros de origem retirada com solicitação de cidadão
identificado e para recebimentos em ponto vinculados a cidadão identificado pelo código pessoal.
Recebimento sem identificação MUST NOT gerar pontos. (RF-05; RF-06; RN-03; CA-03; DT-47)

#### Scenario: Recebimento com código credita

- **WHEN** o Operador identifica o cidadão pelo código antes de registrar o recebimento
- **THEN** o volume é vinculado ao cidadão e os pontos são creditados conforme o fator do tipo

#### Scenario: Recebimento sem código não pontua

- **WHEN** um recebimento em ponto é registrado sem identificação do cidadão
- **THEN** o volume é gravado e nenhum ponto é creditado

#### Scenario: Código inativo não identifica

- **WHEN** o Operador informa código inexistente ou inativo
- **THEN** a API responde 404 sem revelar dados de outro cidadão e nenhum vínculo é criado

### Requirement: Correção somente por lançamento compensatório

Ajustes de volume SHALL gerar lançamento de correção com a diferença entre os pontos recalculados e
os já creditados, sem editar nem apagar lançamentos existentes. Ajuste de −1,000 kg no registro de
4,250 kg de papel SHALL recalcular o registro para 6 pontos e gerar correção de −2. Se a correção
levar o saldo abaixo de zero, o sistema SHALL limitar o saldo a zero e registrar o excedente como
pendência, que MUST NOT entrar no saldo nem no nível. (RF-08; RN-02; CA-03; DT-45)

#### Scenario: Ajuste gera correção

- **WHEN** um ajuste de −1,000 kg é feito no registro de 4,250 kg de papel
- **THEN** o lançamento de correção é −2 pontos e o lançamento original permanece inalterado

#### Scenario: Saldo não fica negativo

- **WHEN** a correção excede os pontos disponíveis
- **THEN** o saldo fica em zero e o excedente é gravado como pendência separada

#### Scenario: Lançamento não pode ser editado nem apagado

- **WHEN** qualquer operação tenta alterar ou remover um lançamento de pontos
- **THEN** a operação é recusada e o lançamento permanece íntegro

### Requirement: Extrato, saldo e nível do cidadão

O sistema SHALL oferecer ao Cidadão consulta paginada do próprio extrato com data, origem, tipo de
resíduo, pontos e saldo corrente, além do nível derivado dos pontos acumulados. O saldo SHALL ser a
soma dos lançamentos, sem campo editável, e o nível SHALL considerar créditos menos correções, nunca
o saldo de resgates. O extrato de um cidadão MUST NOT ser acessível a outro. (RF-07; RN-04; RNF-04;
CA-03; CA-05; DT-46)

#### Scenario: Cidadão consulta o próprio extrato

- **WHEN** o Cidadão autenticado consulta o extrato
- **THEN** recebe saldo, nível e lançamentos do próprio histórico, paginados

#### Scenario: Extrato de outro cidadão não é visível

- **WHEN** um Cidadão tenta acessar lançamento de outro cidadão, mesmo com o identificador
- **THEN** a API responde 404 e nenhum dado do outro cidadão é retornado

#### Scenario: Nível depende do acumulado

- **WHEN** um ajuste reduz o saldo sem reduzir os pontos acumulados abaixo da faixa
- **THEN** o nível permanece o da faixa correspondente ao acumulado

### Requirement: Faixas de nível configuradas pela plataforma

O sistema SHALL derivar o nível de faixas globais com pontos mínimos únicos e crescentes, semeadas
por configuração e sem valores fixos no código. Na F8 as faixas SHALL ser somente leitura e MUST NOT
ser gerenciadas pela interface da plataforma. (RF-07; RN-04; CA-03; DT-46)

#### Scenario: Faixa inválida impede a inicialização

- **WHEN** a configuração de faixas traz mínimos repetidos ou fora de ordem
- **THEN** a semeadura falha de forma explícita e nenhuma faixa inconsistente é gravada

#### Scenario: Faixas não são editáveis na F8

- **WHEN** algum usuário tenta alterar faixas pela API
- **THEN** a rota não existe e a configuração só muda por implantação

### Requirement: Código pessoal do cidadão

O sistema SHALL gerar para cada Cidadão um código opaco em Crockford Base32 com dígito verificador,
único globalmente, exibível e regenerável, sem conter ou derivar de dado pessoal. A regeneração SHALL
invalidar o código anterior na mesma transação, e o código MUST NOT funcionar como credencial de
autenticação nem permitir leitura de dados do cidadão. (RF-06; CA-03; DT-47)

#### Scenario: Cidadão obtém o próprio código

- **WHEN** o Cidadão autenticado consulta o código
- **THEN** recebe o código ativo e a data de geração, sem dado pessoal

#### Scenario: Regeneração invalida o anterior

- **WHEN** o Cidadão regenera o código
- **THEN** um novo código é gerado e o anterior deixa de identificar o cidadão

#### Scenario: Código não autentica

- **WHEN** o código é usado como credencial em qualquer rota autenticada
- **THEN** a autenticação falha e nenhum dado é retornado

### Requirement: Upload de foto com validação e remoção de metadados

O sistema SHALL aceitar upload de Administrador e Operador da organização do ponto, dentro dos
limites configurados de quantidade, tamanho e dimensões. O sistema SHALL validar o tipo por
assinatura e decodificação, reencodar sem EXIF/GPS e gravar nome opaco fora de `wwwroot`. Foto nova
SHALL nascer Pendente e MUST NOT aparecer publicamente. (RF-09; RNF-03; CA-04; DT-48)

#### Scenario: Foto válida nasce pendente

- **WHEN** o Operador envia uma foto válida dentro dos limites
- **THEN** a foto é gravada como Pendente e não aparece na consulta pública

#### Scenario: Metadados de localização são removidos

- **WHEN** a foto enviada contém EXIF com GPS
- **THEN** o arquivo gravado não contém o metadado e o binário servido posteriormente também não

#### Scenario: Arquivo inválido é recusado

- **WHEN** o arquivo tem assinatura falsa, está corrompido ou excede o limite
- **THEN** a API responde 415 ou 422 e nenhum arquivo definitivo é gravado

#### Scenario: Duplicata idêntica é recusada

- **WHEN** a mesma imagem já existe no ponto
- **THEN** a API responde 409 e nenhuma segunda foto é criada

#### Scenario: Limite de fotos por ponto

- **WHEN** o ponto já atingiu o número máximo de fotos ativas
- **THEN** a API recusa o novo upload e nenhuma foto é gravada

### Requirement: Aprovação, rejeição e remoção de fotos

O sistema SHALL permitir que apenas o Administrador da organização aprove, rejeite ou remova fotos,
exigindo motivo na rejeição e na remoção, e registrando auditoria na mesma transação. Somente foto
Aprovada SHALL ser servida publicamente; remoção SHALL ser lógica e retirar a foto do público
imediatamente, preservando o registro para auditoria. (RF-09; RF-10; CA-04; DT-49)

#### Scenario: Aprovação publica a foto

- **WHEN** o Administrador aprova uma foto Pendente
- **THEN** a foto passa a Aprovada e a consulta pública passa a devolvê-la

#### Scenario: Rejeição exige motivo

- **WHEN** o Administrador tenta rejeitar sem motivo
- **THEN** a API responde 400 e a foto permanece Pendente

#### Scenario: Foto não aprovada não aparece

- **WHEN** um visitante pede foto Pendente, Rejeitada ou Removida
- **THEN** a API responde 404 e nenhum binário é retornado

#### Scenario: Remoção tem efeito imediato

- **WHEN** o Administrador remove uma foto aprovada
- **THEN** a foto deixa de ser servida publicamente na mesma transação e a auditoria registra o motivo

#### Scenario: Operador não decide sobre foto

- **WHEN** um Operador tenta aprovar, rejeitar ou remover foto
- **THEN** a API responde 403 e a foto permanece no estado anterior

### Requirement: Isolamento entre organizações e privacidade do cidadão

O sistema SHALL derivar a organização do token em todas as rotas de equipe e MUST NOT aceitar
identificador de organização do corpo como autorização. Fotos, fatores, códigos e lançamentos MUST
NOT ser acessíveis a outra organização ou a outro cidadão, e nenhum log, resposta ou mensagem de
erro SHALL conter nome, e-mail, telefone, endereço, código do cidadão ou conteúdo binário da foto.
(RNF-02; RNF-04; CA-04; CA-05; DT-47; DT-49)

#### Scenario: Foto de outra organização

- **WHEN** a equipe da organização A tenta decidir sobre foto da organização B
- **THEN** a API responde 404 e nenhum dado da organização B é retornado

#### Scenario: Fator de outra organização

- **WHEN** o Administrador da organização A tenta usar fator da organização B
- **THEN** a operação não encontra o fator e responde 404

#### Scenario: Sem dado pessoal em resposta de erro

- **WHEN** uma requisição de identificação ou de foto falha
- **THEN** a resposta não contém nome, e-mail, telefone, endereço nem código do cidadão
