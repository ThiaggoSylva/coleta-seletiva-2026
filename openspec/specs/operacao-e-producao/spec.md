# operacao-e-producao Specification

## Purpose

Define a publicação manual da aplicação no MonsterASP.NET, a configuração por ambiente sem segredo
versionado, a aplicação idempotente do schema, o armazenamento de fotos e a reversão por binário.

## Requirements

### Requirement: Publicação manual com verificação

A aplicação SHALL ser publicada no MonsterASP.NET por pacote gerado no repositório e enviado por
MSDeploy ou ZIP, com a SPA e a API na mesma origem. A CI MUST NOT publicar. Após cada publicação, a
operação SHALL verificar `/health`, a SPA, a raiz da API, o Swagger e o OpenAPI antes de anunciar a
versão. (DT-21, DT-33; F6)

#### Scenario: Publicação por pacote
- **WHEN** a operação envia o pacote gerado por `app/scripts/publicar-monsterasp.sh`
- **THEN** o site serve a SPA e a API na mesma origem, com o schema já aplicado

#### Scenario: CI não publica
- **WHEN** um push ou pull request executa a CI
- **THEN** nenhum deploy é feito no provedor

#### Scenario: Saúde falha após publicar
- **WHEN** `/health` não responde `ok` depois da publicação
- **THEN** a versão não é anunciada e a operação reinvestiga configuração e banco

### Requirement: Configuração por ambiente sem segredo versionado

A aplicação SHALL receber connection string, chave de assinatura, origem permitida e credenciais
por variáveis de ambiente do provedor ou por user-secrets no desenvolvimento. Nenhum segredo MUST
ser versionado, e a aplicação MUST falhar ao iniciar quando a connection string ou a chave de
assinatura estiverem ausentes ou inseguras. (DT-22; F6)

#### Scenario: Falta de segredo impede a inicialização
- **WHEN** a aplicação inicia sem connection string ou sem `Jwt__SigningKey`
- **THEN** ela não atende requisições e registra a falha sem expor o valor

#### Scenario: Repositório não contém segredo
- **WHEN** o repositório é inspecionado
- **THEN** não há senha, chave ou connection string real em arquivo versionado

#### Scenario: Troca de configuração exige reinício
- **WHEN** a operação altera uma variável de ambiente
- **THEN** o novo valor passa a valer após reiniciar a aplicação

### Requirement: Schema aplicado por script idempotente

O schema SHALL ser aplicado pelo script `app/backend/migrations-monsterasp.sql` ou por migration na
inicialização, quando `Database__AplicarMigrationsNoInicio=true`. O script MUST ser idempotente e
as migrations MUST ser aditivas, para que a reversão do binário não exija reverter o banco.
(DT-21, DT-33; F6)

#### Scenario: Script executado duas vezes
- **WHEN** o script de schema é executado novamente no mesmo banco
- **THEN** ele termina sem erro e não apaga dados

#### Scenario: Reversão do binário
- **WHEN** a operação republica o pacote anterior
- **THEN** o schema atual continua compatível e nenhum dado é perdido

### Requirement: Fotos fora de wwwroot e no backup

A pasta de fotos SHALL ficar fora de `wwwroot`, com permissão de escrita do processo, e MUST entrar
no backup do site. Somente foto aprovada SHALL ser servida pela API. (DT-49; F6)

#### Scenario: Pasta de fotos configurada
- **WHEN** `Fotos__Pasta` aponta para uma pasta fora de `wwwroot`
- **THEN** a API grava e lê as fotos nessa pasta, sem expor o arquivo diretamente pelo site

#### Scenario: Foto não aprovada não é servida
- **WHEN** um visitante pede uma foto pendente ou rejeitada
- **THEN** a API responde 404

### Requirement: Reversão documentada por binário

A operação SHALL reverter uma publicação republicando o pacote anterior, sem alterar o schema
aditivo, e SHALL registrar o pacote usado. (DT-21, DT-33; F6)

#### Scenario: Reversão para o pacote anterior
- **WHEN** a versão publicada apresenta falha e a operação republica o pacote anterior
- **THEN** o site volta a responder e os dados permanecem íntegros
