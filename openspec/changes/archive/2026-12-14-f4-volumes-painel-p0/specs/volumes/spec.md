# Spec Delta

## MODIFIED Requirements

### Requirement: Registrar recebimento em ponto

Administrador e Operador SHALL registrar um recebimento em ponto com ponto ativo da organização,
tipo aceito pelo ponto e habilitado pela organização, quantidade maior que zero e data/hora. O
recebimento MUST NOT identificar o cidadão. (RF-15; RN-06, RN-07; CA-09)

#### Scenario: Recebimento válido é gravado
- **WHEN** o operador informa ponto ativo, tipo aceito e quantidade válida
- **THEN** a API grava o volume de origem RecebimentoEmPonto com a data local da organização

#### Scenario: Ponto de outra organização é rejeitado
- **WHEN** o operador informa ponto de outra organização
- **THEN** a API responde 404 e não grava o volume

#### Scenario: Tipo não aceito pelo ponto é rejeitado
- **WHEN** o tipo não consta entre os tipos do ponto
- **THEN** a API responde 400 e não grava o volume

#### Scenario: Recebimento aparece no painel do mesmo período
- **WHEN** o operador grava um recebimento em ponto e o Administrador consulta o painel do mesmo período
- **THEN** o volume aparece no total do tipo e da unidade, com origem RecebimentoEmPonto

#### Scenario: Recebimento não expõe o cidadão
- **WHEN** o Administrador lista o volume ou exporta o CSV do período
- **THEN** a resposta não contém nome, telefone, endereço nem identificador de cidadão
