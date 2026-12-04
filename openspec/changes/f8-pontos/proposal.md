# F8 — Pontos de reconhecimento (proposta)

- **Status:** em implementação (incremento 1: domínio e política de pontos).
- **Fase do roadmap:** F8 — pontos e fotos; este incremento cobre apenas pontos.
- **Requisitos:** `docs/prd-desafios.md:RF-04`–`RF-08`, `RN-01`–`RN-04`; `docs/tdd.md:DT-25`, `DT-34`.
- **Casos de aceite:** `docs/prd-desafios.md:CA-02`, `CA-03`.

## Problema

A v1 entrega coleta e volume, mas não reconhece o cidadão que participa. Sem livro-razão não há
como creditar pontos por volume real, corrigir um ajuste de volume sem reescrever histórico nem
explicar ao cidadão de onde vem o saldo. O módulo `extrato-pontos` existe apenas como placeholder
(F12 exige removê-lo quando a fase real for entregue).

## Escopo deste incremento

1. Fator de pontos por organização e tipo de resíduo, com vigência e sem sobreposição.
2. Livro-razão append-only `LancamentoPontos` com crédito por volume, correção compensatória e
   pendência do excedente que não cabe no saldo.
3. Política de cálculo pura (`piso(quantidade × fator)`) e limite de saldo, verificáveis sem banco.
4. Faixas de nível globais configuráveis pela plataforma, sem valores fixos no código.
5. Código pessoal opaco do cidadão em Crockford Base32 com dígito verificador, com regeneração que
   invalida o anterior.

## Fora de escopo deste incremento

- Endpoints, persistência, migration e tela de extrato (incremento 2).
- Fotos de pontos, moderação e remoção de metadados (incremento 3).
- Resgate, ranking público e valor monetário: fora de escopo do produto (RN-04).

## Critérios de aceite do incremento

- `piso(4,250 × 2) = 8` e `piso(3,000 × 5) = 15`.
- Ajuste de −1,000 kg sobre 4,250 kg produz diferença de −2 pontos sem alterar o crédito original.
- Correção maior que o saldo gera desconto até zero e pendência com o excedente negativo.
- Código gerado é sempre válido, único no formato e a regeneração invalida o anterior.
