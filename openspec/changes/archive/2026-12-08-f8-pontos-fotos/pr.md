# PR — F8: pontos e fotos dos pontos

## Resumo

Entrega da F8 em dois blocos coesos: **F8-A** (pontos, extrato, níveis e código do cidadão) e **F8-B**
(fotos dos pontos), somando as correções que deixaram a suíte de integração e o E2E verdes. Os dois
blocos foram entregues no mesmo PR ([#25](https://github.com/ThiaggoSylva/coleta-seletiva-2026/pull/25)),
mesclado no commit `9076b10`.

Este documento fecha a tarefa **6.3** do `tasks.md`: a matriz de rastreabilidade do PR.

## Rastreabilidade

Fontes: PRD `docs/prd-desafios.md` §7.1 (RF-04–RF-10), §7.4 (RN-01–RN-04), §8 (RNF-02–RNF-04),
§9 (CA-02–CA-05) e §12.4; TDD `docs/tdd.md` seção 14 com `DT-45`–`DT-49`; SDD em
`openspec/changes/f8-pontos-fotos` (`proposal.md`, `design.md`, `specs/pontos-e-fotos/spec.md` e
`tasks.md`).

Divisão: **F8-A** cobre `tasks.md` grupos 1 a 4 (mais 2.5–2.7 na parte de pontos); **F8-B** cobre o
grupo 5 (mais 2.5–2.7 na parte de fotos). Os grupos 6 e 7 valem para os dois blocos.

### 1. Requisitos funcionais (RF-04–RF-10)

| Requisito (PRD §7.1) | Bloco | Requisito da spec | Implementação | Verificação |
| --- | --- | --- | --- | --- |
| **RF-04** — Configurar pontos: fator por tipo habilitado, com vigência; sem fator o tipo não gera pontos | F8-A | Fator de pontos por tipo habilitado | `Domain/Pontos/FatorDePontos.cs`; `Application/Pontos/FatoresDePontosHandlers.cs`, `ValidadoresDePontos.cs`; rotas `GET/PUT /api/v1/organizacao/fatores-pontos` em `Api/Controllers/OrganizacaoController.cs`; tela `fatores-pontos.page.ts` | `Domain.Tests/Pontos/FatorDePontosTests.cs` (6 testes); `Application.Tests/Pontos/FatoresDePontosHandlersTests.cs` (6); `fatores-pontos.page.spec.ts` |
| **RF-05** — Creditar pontos no volume de retirada; recebimento em ponto só com código | F8-A | Crédito de pontos na mesma transação do volume; Elegibilidade e identificação no recebimento em ponto | `Domain/Pontos/CalculoDePontos.cs`; `Infrastructure/Volumes/VolumesService.cs`; manipulação de recebimento em `Api/Controllers/OperacaoController.cs` | `Domain.Tests/Pontos/CalculoDePontosTests.cs` (11); `Application.Tests/Pontos/PontosHandlersTests.cs` (10); `IntegrationTests/Retiradas/RetiradasVolumesApiTests.cs` |
| **RF-06** — Código pessoal exibível, legível por câmera e sem dado pessoal | F8-A | Código pessoal do cidadão | `Domain/Pontos/CodigoDoCidadao.cs`, `GeradorDeCodigoDoCidadao.cs`; `Application/Pontos/CodigosDeCidadaoHandlers.cs`; rotas `GET /api/v1/cidadania/codigo`, `POST /api/v1/cidadania/codigo/regenerar` (`CidadaniaController.cs`) e `POST /api/v1/operacao/codigos/{codigo}/identificar` (`OperacaoController.cs`); tela `codigo-do-cidadao.page.ts` com QR no cliente | `Domain.Tests/Pontos/GeradorDeCodigoDoCidadaoTests.cs` (7); `Application.Tests/Pontos/CodigoDoCidadaoHandlersTests.cs` (8); `codigo-do-cidadao.page.spec.ts`; E2E `roadmap.spec.ts` |
| **RF-07** — Extrato, saldo e nível por faixas configuradas pela plataforma | F8-A | Extrato, saldo e nível do cidadão; Faixas de nível configuradas pela plataforma | `Domain/Pontos/FaixaDeNivel.cs`; `Application/Pontos/ExtratoDePontosHandlers.cs`, `ConfiguracaoDeNiveis.cs`; rotas `GET /api/v1/pontos/extrato` e `GET /api/v1/pontos/extrato/{lancamentoId}` (`PontosController.cs`); tela `extrato-pontos.page.ts` | `Application.Tests/Pontos/ExtratoDePontosHandlersTests.cs` (7); `ConfiguracaoDeNiveisTests.cs` (9); `extrato-pontos.page.spec.ts`; E2E `roadmap.spec.ts` (fluxo do cidadão) |
| **RF-08** — Corrigir pontos por ajuste de volume, sem editar nem apagar lançamentos | F8-A | Correção somente por lançamento compensatório | `Domain/Pontos/CalculoDePontos.cs` (recálculo, pendência); `VolumesService.AjustarAsync` com lock de linha na transação do handler | `CalculoDePontosTests.cs` (ajuste de −1 kg no papel e pendência); `RetiradasVolumesApiTests.cs` (`Ajuste_de_volume_gera_correcao_sem_alterar_o_credito`) |
| **RF-09** — Fotos de pontos: limite por ponto, aprovação do administrador, só aprovadas no público | F8-B | Upload de foto com validação e remoção de metadados; Aprovação, rejeição e remoção de fotos (parte de decisão) | `Domain/Fotos/FotoDePonto.cs`; `Infrastructure/Fotos/ArmazenamentoDeFotosEmPasta.cs`, `ValidadorDeImagemComSkia.cs`, `FotosDePontosService.cs`; `Application/Fotos/HandlersDeFotos.cs`; rotas em `PontosController.cs` (`POST/GET {pontoId}/fotos`, `aprovar`, `rejeitar`) e serving em `PublicoController.cs`; telas `fotos-ponto.page.ts` e galeria | `Domain.Tests/Fotos/FotoDePontoTests.cs` (8); `Application.Tests/Fotos/HandlersDeFotosTests.cs` (9); `IntegrationTests/Fotos/FotosDoPontoApiTests.cs` (9); `ValidadorDeImagemComSkiaTests.cs` (6); `ArmazenamentoDeFotosEmPastaTests.cs` (4); `fotos-ponto.page.spec.ts` |
| **RF-10** — Remover foto com efeito imediato | F8-B | Aprovação, rejeição e remoção de fotos | `FotosDePontosService.cs` (remoção lógica + auditoria); rota `POST {pontoId}/fotos/{fotoId}/remover`; serving público só de aprovadas | `FotosDoPontoApiTests.cs`; `FotoDePontoTests.cs` (transições) |

### 2. Regras de negócio (RN-01–RN-04)

| Regra (PRD §7.4) | Bloco | Onde está implementada | Verificação |
| --- | --- | --- | --- |
| **RN-01** — pontos = `piso(total × fator vigente na data)`, fator copiado no lançamento | F8-A | `CalculoDePontos.cs`; `LancamentoDePontos.cs` (fator copiado, sem setter de correção) | `CalculoDePontosTests.cs` (`Papel_usa_o_piso_do_total`, `Oleo_credita_por_litro`); `LancamentoDePontosTests.cs` (4) |
| **RN-02** — lançamentos imutáveis; correção compensatória; saldo nunca negativo e excedente em pendência | F8-A | `CalculoDePontos.cs`; `LancamentoDePontos.cs`; `VolumesService.AjustarAsync` | `CalculoDePontosTests.cs` (`Correcao_maior_que_o_saldo_zera_o_saldo_e_gera_pendencia` e correlatos); `LancamentoDePontosTests.cs`; `RetiradasVolumesApiTests.cs` |
| **RN-03** — só retirada com cidadão identificado ou recebimento com código geram pontos | F8-A | `VolumesService`/casos de uso de recebimento com identificação por código; `CalculoDePontos.cs` (tipo sem fator não pontua) | `PontosHandlersTests.cs`; `CalculoDePontosTests.cs` (`Total_menor_que_um_ponto_credita_zero`, `Fator_zero_credita_zero`); `CodigoDoCidadaoHandlersTests.cs` |
| **RN-04** — nível pelo acumulado (créditos − correções), sem valor monetário nem resgate | F8-A | `ConfiguracaoDeNiveis.cs`; `ExtratoDePontosHandlers.cs`; `FaixaDeNivel.cs` (somente leitura na F8) | `ConfiguracaoDeNiveisTests.cs` (9); `ExtratoDePontosHandlersTests.cs` |

### 3. Requisitos não funcionais (RNF-02–RNF-04)

| Requisito (PRD §8) | Bloco | Onde está atendido | Verificação |
| --- | --- | --- | --- |
| **RNF-02** — privacidade: código sem dado pessoal, extrato só do próprio cidadão, nada de PII em resposta/log | F8-A e F8-B | `CodigoDoCidadao`/`GeradorDeCodigoDoCidadao` (código opaco); `ExtratoDePontosHandlers` (isolamento por cidadão); auditoria de pontos sem PII; DTOs de foto sem dado do cidadão | `RetiradasVolumesApiTests.cs` (`Credito_e_correcao_geram_auditoria_sem_dado_pessoal`); `ExtratoDePontosHandlersTests.cs`; `CodigoDoCidadaoHandlersTests.cs`; `FotosDoPontoApiTests.cs` (isolamento A/B) |
| **RNF-03** — fotos: formatos e tamanhos limitados, metadados removidos, conteúdo não executado | F8-B | `ValidadorDeImagemComSkia.cs` (assinatura, decodificação real, reencode sem EXIF/GPS, hash de duplicata); `ArmazenamentoDeFotosEmPasta.cs` (pasta fora de `wwwroot`, nome opaco, proteção contra path traversal); `appsettings.json` → `Fotos` | `ValidadorDeImagemComSkiaTests.cs` (6); `ArmazenamentoDeFotosEmPastaTests.cs` (4, incluindo caminho manipulado); `FotosDoPontoApiTests.cs` |
| **RNF-04** — consistência e idempotência: crédito e volume na mesma operação; reprocessar não duplica | F8-A | `VolumesService` grava volume e lançamento na mesma transação (a transação pertence ao handler; a transação aninhada removida no PR #25 era a causa do HTTP 500); unicidade lógica do crédito por `RegistroVolumeId` | `RetiradasVolumesApiTests.cs`; `PontosHandlersTests.cs`; `LancamentoDePontosTests.cs` |

### 4. Critérios de aceite (CA-02–CA-05)

| Critério (PRD §9) | Bloco | Cenário verificável | Evidência | Situação |
| --- | --- | --- | --- | --- |
| **CA-02** — papel a 2 pontos/kg e óleo a 5 pontos/L: 4,250 kg → 8; 3,000 L → 15; tipo sem fator não pontua; mudar o fator não altera pontos já creditados | F8-A | Cálculo com piso, fator copiado e vigência | `CalculoDePontosTests.cs`; `RetiradasVolumesApiTests.cs` (créditos 8 e 15); `FatoresDePontosHandlersTests.cs` (encerrar/substituir fator) | Coberto por testes unitários e de integração |
| **CA-03** — ajuste de −1,000 kg em 4,250 kg recalcula para 6 e cria correção de −2; original permanece; recebimento sem código não pontua; nível pelo acumulado | F8-A | Correção compensatória, elegibilidade e nível | `CalculoDePontosTests.cs`; `RetiradasVolumesApiTests.cs` (`Ajuste_de_volume_gera_correcao_sem_alterar_o_credito`); `ConfiguracaoDeNiveisTests.cs`; `CodigoDoCidadaoHandlersTests.cs` | Coberto por testes unitários e de integração |
| **CA-04** — foto aprovada aparece e a não aprovada não; inválida/grande/corrompida é recusada; GPS removido; removida some imediatamente | F8-B | Ciclo de vida e serving público | `FotosDoPontoApiTests.cs` (9); `ValidadorDeImagemComSkiaTests.cs`; `ArmazenamentoDeFotosEmPastaTests.cs`; `fotos-ponto.page.spec.ts` | Coberto por testes de integração e de componente e pelo cenário E2E `fotos-ponto.spec.ts` (J-03, PR #29) |
| **CA-05** — reprocessar o mesmo evento não duplica pontos; extrato de um cidadão não é visível a outro | F8-A | Idempotência e isolamento do extrato | `RetiradasVolumesApiTests.cs`; `ExtratoDePontosHandlersTests.cs`; `PontosHandlersTests.cs` | Coberto por testes de handler e de integração |

### 5. Decisões técnicas (DT-45–DT-49)

| Decisão (TDD §14) | Bloco | Onde está aplicada | Verificação |
| --- | --- | --- | --- |
| **DT-45** — crédito de pontos transacional, fator copiado, correção compensatória e lock de linha | F8-A | `CalculoDePontos.cs`; `VolumesService.AjustarAsync`; migration `20261206103723_F8APontosECodigo` | `CalculoDePontosTests.cs`; `RetiradasVolumesApiTests.cs` |
| **DT-46** — faixas de nível semeadas por configuração, idempotentes, sem números no código | F8-A | `ConfiguracaoDeNiveis.cs`; `FaixaDeNivel.cs`; configuração de faixas em `appsettings.json` | `ConfiguracaoDeNiveisTests.cs` |
| **DT-47** — código Crockford Base32 com dígito verificador, unicidade global e regeneração | F8-A | `CodigoDoCidadao.cs`; `GeradorDeCodigoDoCidadao.cs`; migration `20261206121008_F8ACodigoDoCidadaoNoRecebimento` | `GeradorDeCodigoDoCidadaoTests.cs`; `CodigoDoCidadaoHandlersTests.cs` |
| **DT-48** — storage em pasta fora de `wwwroot`, nome opaco, validação por assinatura, reencode com SkiaSharp e hash de duplicata | F8-B | `ArmazenamentoDeFotosEmPasta.cs`; `ValidadorDeImagemComSkia.cs`; `FotosDePontosService.cs`; `appsettings.json` → `Fotos:Pasta` (documentado em `app/README.md`); migration `20261206142633_F8BFotosDosPontos` | `ArmazenamentoDeFotosEmPastaTests.cs`; `ValidadorDeImagemComSkiaTests.cs`; `FotosDoPontoApiTests.cs` |
| **DT-49** — upload nasce Pendente, decisão só do Administrador com motivo, auditoria e serving apenas de aprovadas | F8-B | `FotoDePonto.cs` (estados e transições); `FotosDePontosService.cs`; `PontosController.cs` (aprovar/rejeitar/remover); `PublicoController.cs` (serving com `nosniff`) | `FotoDePontoTests.cs` (8); `HandlersDeFotosTests.cs` (9); `FotosDoPontoApiTests.cs` |

### 6. Divisão F8-A / F8-B no `tasks.md`

| Bloco | Grupos de tarefas | Conteúdo |
| --- | --- | --- |
| **F8-A** | 1 a 4 (e 2.5–2.7 na parte de pontos); 6 e 7 | Fatores, crédito transacional, correções, extrato, níveis, código do cidadão e identificação no recebimento |
| **F8-B** | 5 (e 2.5–2.7 na parte de fotos); 6 e 7 | Storage e validação de fotos, upload, aprovação/rejeição/remoção e galeria pública |

Os dois blocos foram entregues no mesmo PR #25; não houve PR separado de F8-B.

## Como verificar

```bash
# Backend
cd app/backend
dotnet build ColetaSeletiva.slnx
dotnet test tests/ColetaSeletiva.Domain.Tests
dotnet test tests/ColetaSeletiva.Application.Tests
dotnet test tests/ColetaSeletiva.IntegrationTests   # exige Docker + SQL Server
dotnet format ColetaSeletiva.slnx --verify-no-changes --no-restore

# Frontend e E2E
cd app/frontend && npm ci && npm test && npm run build && npm run format:check
cd app/e2e && npm ci && npx playwright test
```

CI: workflow `ci.yml` (jobs de backend, frontend, integração, vulnerabilidades e E2E). Execuções verdes
da entrega: branch `47943921422`, PR #25 `47944806201` e `main` `47945513903`.

## Lacunas e observações

- **E2E de fotos (J-03) — fechada:** o cenário `app/e2e/tests/fotos-ponto.spec.ts` (PR #29, branch
  `test/f8-e2e-fotos`) cobre upload de um PNG real, foto nascendo Pendente e fora da galeria pública,
  aprovação pelo Administrador e a galeria pública acessada como visitante anônimo, validando que o
  binário realmente carrega (`naturalWidth > 0`). Roda nos dois projetos do Playwright (desktop e
  mobile). A lacuna registrada na entrega do PR #25 fica encerrada.
- **E2E de pontos (J-02):** coberto de forma indireta pelo caso do cidadão em `roadmap.spec.ts`
  (extrato e código), sem verificar valores de saldo na interface.
- **Faixas de nível:** somente leitura nesta fase, conforme o `proposal.md`; a gestão pela plataforma
  fica na F10.
- **Tarefas 6.1 e 6.2:** OpenAPI gerado em `/openapi/v1.json` (com asserção em `RaizDaApiTests`) e
  configuração documentada em `app/README.md`.
