# sinalizacao-de-roadmap Specification

## Purpose

Define como o produto sinaliza, na API e na interface, recursos do roadmap que ainda não foram
implementados, mantendo um catálogo previsível, sem dados fictícios e sem expor dados pessoais.
A F12 anunciou quatro módulos (F7–F10); cada um foi retirado do catálogo quando a fase
correspondente foi entregue, então o catálogo está vazio desde a F10.

## Requirements

### Requirement: Catálogo somente leitura dos módulos em breve

O sistema SHALL manter um catálogo imutável em tempo de execução com os módulos ainda não
implementados. Cada item MUST conter identificador, título, descrição, fase, rota da interface e
situação `em_breve`, sem dados pessoais ou identificadores de organização. Quando uma fase é
entregue, o item MUST ser removido do catálogo na mesma entrega; quando todos os itens forem
entregues, o catálogo SHALL ficar vazio. (RF-24; RNF-10; CA-16; DT-38)

#### Scenario: Catálogo não contém dados sensíveis

- **WHEN** um cliente inspeciona todas as propriedades do catálogo
- **THEN** não há nome, e-mail, telefone, endereço, identificador de cidadão ou identificador de organização

#### Scenario: Fase entregue sai do catálogo

- **WHEN** um módulo anunciado é implementado e a fase correspondente é entregue
- **THEN** o item deixa de constar no catálogo e a consulta pública passa a usar o recurso real

#### Scenario: Catálogo vazio após a F10

- **WHEN** todos os módulos anunciados pela F12 foram entregues
- **THEN** o catálogo permanece válido e vazio, sem módulos fictícios

### Requirement: Índice público de placeholders

A API SHALL expor `GET /api/v1/em-breve` sem exigir sessão e SHALL responder `200` com o catálogo
em português do Brasil, inclusive quando a lista estiver vazia. O contrato OpenAPI MUST documentar
a operação e a resposta `200`. (RF-24; CA-13; DT-36)

#### Scenario: Visitante consulta o índice

- **WHEN** um cliente sem sessão chama `GET /api/v1/em-breve`
- **THEN** a API responde `200` com a lista de módulos, sem dado pessoal ou de organização

#### Scenario: Índice vazio continua válido

- **WHEN** todos os módulos anunciados já foram entregues
- **THEN** a API responde `200` com lista vazia

#### Scenario: Operação aparece no contrato

- **WHEN** um cliente consulta o documento OpenAPI da API
- **THEN** `GET /api/v1/em-breve` aparece com resposta `200` documentada

### Requirement: Operação de módulo catalogado responde 501

Enquanto houver módulo no catálogo, a API SHALL expor `GET /api/v1/em-breve/{modulo}` e SHALL
responder `501 Not Implemented` com `ProblemDetails` contendo `status=501`, `title`, `detail`,
`code=em_breve`, `modulo`, `fase` e `traceId`. A operação MUST NOT devolver sucesso, dado fictício,
formulário utilizável, persistência ou efeito colateral. (RF-25; RN-13; CA-14; DT-37)

#### Scenario: Cliente chama módulo catalogado

- **WHEN** um cliente autorizado chama `GET /api/v1/em-breve/{modulo}` com um identificador do catálogo
- **THEN** a API responde `501` com `code=em_breve`, `modulo`, `fase`, `detail` e `traceId`

#### Scenario: Nenhum resultado enganoso é produzido

- **WHEN** a operação de um módulo em breve é chamada
- **THEN** não há resposta `2xx`, dado de demonstração, gravação ou efeito colateral

### Requirement: Módulo fora do catálogo responde 404

A API MUST responder `404` com `code=nao_encontrado` para identificador fora do catálogo, inclusive
de módulo já entregue, e MUST NOT ecoar a entrada recebida. O contrato OpenAPI MUST documentar essa
resposta na operação de detalhe. (RF-25; RN-13; CA-14; DT-37)

#### Scenario: Módulo desconhecido ou já entregue não é aceito

- **WHEN** um cliente chama a operação com identificador fora do catálogo
- **THEN** a API responde `404` com `code=nao_encontrado`, sem ecoar conteúdo arbitrário

#### Scenario: Contrato documenta o 404

- **WHEN** um cliente consulta o documento OpenAPI da API
- **THEN** a operação de detalhe aparece com a resposta `404` documentada

### Requirement: Autorização das operações de detalhe

O índice SHALL permanecer público. Enquanto houver módulo no catálogo, a operação de
`transparencia-impacto` SHALL ser pública; as de `preferencias-email` e `extrato-pontos` SHALL
exigir o papel Cidadão; a de `rotas-coletor` SHALL exigir Administrador ou Operador. Sem sessão a
API MUST responder `401`; com papel incompatível MUST responder `403`. Mensagens de erro MUST NOT
conter dados pessoais. (RF-27; RNF-10; CA-15; DT-39)

#### Scenario: Detalhe público é acessível sem sessão

- **WHEN** um visitante chama a operação de um módulo público catalogado
- **THEN** a API responde `501` com os metadados do módulo

#### Scenario: Detalhe protegido exige sessão

- **WHEN** um visitante chama a operação de um módulo protegido catalogado
- **THEN** a API responde `401` sem revelar metadados do módulo

#### Scenario: Papel incompatível é negado

- **WHEN** um usuário autenticado chama a operação de um módulo catalogado fora do seu papel
- **THEN** a API responde `403` sem revelar metadados do módulo

### Requirement: Página de roadmap na interface

A interface SHALL manter a rota estável `/em-breve/{modulo}`. Com módulo catalogado, a página MUST
apresentar título, descrição, fase, aviso explícito de que o recurso ainda não está disponível e
ação de retorno, em português do Brasil. Sem módulo catalogado, a página MUST apresentar aviso
genérico de indisponibilidade e a mesma ação de retorno, sem formulário habilitado, dado de exemplo
ou data prometida. (RF-26; RN-13; CA-15; DT-40)

#### Scenario: Rota abre com conteúdo em breve

- **WHEN** um usuário autorizado acessa a rota de um módulo catalogado
- **THEN** a página mostra título, descrição, fase, aviso "em breve" e link de retorno funcional

#### Scenario: Rota de módulo já entregue não engana

- **WHEN** um usuário acessa a rota de um módulo que saiu do catálogo
- **THEN** a página mostra aviso genérico de indisponibilidade e o link de retorno, sem dado fictício

#### Scenario: Nenhuma ação de recurso pronto é oferecida

- **WHEN** um usuário visualiza a página de roadmap
- **THEN** não há formulário habilitado, botão de envio, dado de exemplo ou data de lançamento

### Requirement: Navegação coerente com o catálogo

O cabeçalho SHALL exibir links apenas para os módulos que existem no catálogo e que o usuário pode
abrir, considerando papel e troca de senha pendente. Nenhum link MUST ser oferecido a quem não pode
acessar o módulo nem para módulo já entregue, que passa a ser acessado pela rota real. (RF-27; DT-41)

#### Scenario: Catálogo vazio não gera links

- **WHEN** o catálogo está vazio e qualquer usuário consulta a navegação
- **THEN** nenhum link de módulo em breve é exibido no cabeçalho

#### Scenario: Troca de senha pendente restringe links

- **WHEN** um usuário com troca de senha pendente consulta o cabeçalho
- **THEN** nenhum link de módulo em breve é oferecido

### Requirement: Responsividade e privacidade da interface

A página SHALL ser utilizável em desktop 1280×720 e celular 390×844, sem rolagem horizontal, com
hierarquia de títulos, foco visível e texto alternativo adequado quando houver ícones. A interface
MUST usar somente o catálogo estático e MUST NOT registrar dados pessoais em log, screenshot ou
mensagem de erro. (RNF-09, RNF-10, RNF-11; CA-15, CA-16; DT-42)

#### Scenario: Layout desktop permanece legível

- **WHEN** a página em breve é aberta em 1280×720
- **THEN** título, descrição, fase, aviso e retorno são visíveis sem rolagem horizontal

#### Scenario: Layout mobile permanece legível

- **WHEN** a página em breve é aberta em 390×844
- **THEN** o conteúdo se adapta à largura da tela, sem rolagem horizontal ou corte de texto

#### Scenario: Nenhum dado pessoal é registrado

- **WHEN** testes automatizados ou inspeção manual executam os fluxos de roadmap
- **THEN** logs, falhas e evidências visuais não contêm nome, contato, endereço ou identificador de cidadão
