# F8 — Desenho técnico do livro-razão de pontos

## Decisões

| # | Decisão | Justificativa |
| --- | --- | --- |
| D1 | Namespace próprio `Domain.Pontuacao`, distinto de `Pontos` (pontos de coleta) | Evita ambiguidade com o módulo de pontos de coleta já existente |
| D2 | `LancamentoPontos` append-only, saldo calculado por soma | `DT-25`; correção não edita nem apaga |
| D3 | O fator vigente é copiado no lançamento | Mudança posterior de fator não altera pontos já creditados (`CA-02`) |
| D4 | Política pura em `PoliticaDePontos` | Piso, correção e limite de saldo testáveis sem banco nem relógio |
| D5 | `FaixaNivel` global, sem valor fixo no código | `RN-04`; a plataforma define as faixas por configuração (`DT-25`) |
| D6 | Código em Crockford Base32 com dígito verificador `mod 36` | `DT-34`; o alfabeto de verificação não usa `U` porque a leitura normalizada o converte em `V` |
| D7 | Regeneração invalida o código anterior e preserva o histórico | `DT-34`; permite auditoria sem reaproveitar código |

## Modelo de dados (incremento 2)

| Tabela | Campos |
| --- | --- |
| `FatorPontos` | Organização, tipo, `PontosPorUnidade decimal(12,3)`, vigência inicial e final; sem sobreposição por tipo |
| `LancamentoPontos` | Cidadão, organização, `RegistroVolumeId`, fator copiado, pontos inteiros com sinal, tipo, instante e motivo |
| `FaixaNivel` | Nome, pontos mínimos, ordem; global |
| `CodigoCidadao` | Cidadão, código opaco único, ativo, gerado em, invalidado em |

## Regras de cálculo

- Crédito: `piso(quantidade × fator vigente na data local do registro)`; resultado zero não gera
  lançamento e tipo sem fator não gera pontos.
- Correção: `piso(total atual × fator copiado) − pontos já lançados no registro`.
- Limite: se `saldo + diferença < 0`, lança a correção até zero e registra o excedente como
  `Pendencia` (não afeta acumulado nem saldo).
- Nível: derivado do acumulado (crédito + correção), nunca do saldo gasto.

## Segurança e privacidade

- O código do cidadão não contém dado pessoal, não autentica e só é aceito após confirmação do
  operador.
- Extrato é acessível apenas pelo próprio cidadão; a consulta por código não devolve cadastro.
