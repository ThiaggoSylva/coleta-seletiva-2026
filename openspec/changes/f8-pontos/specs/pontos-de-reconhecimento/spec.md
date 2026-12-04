# Especificação — pontos de reconhecimento

Rastreia `docs/prd-desafios.md:RF-04`–`RF-08`, `RN-01`–`RN-04`, `CA-02`, `CA-03` e `docs/tdd.md:DT-25`, `DT-34`.

## Fator de pontos

- O fator é definido por organização e tipo habilitado, com vigência inicial e final opcional.
- O fator deve ser positivo, com até três casas decimais, e o fim da vigência não pode anteceder o
  início.
- Um fator vale na data local do registro quando `início <= data <= fim` (ou sem fim).
- Sem fator vigente, o tipo não gera pontos.

## Crédito

- Pontos do registro = `piso(quantidade × fator vigente)`, em inteiros.
- O fator é copiado no lançamento; alterações posteriores não modificam pontos já creditados.
- Crédito ocorre na mesma transação do registro de volume de origem retirada.
- Recebimento em ponto só credita com código do cidadão identificado e confirmado pelo operador.
- Registro sem cidadão identificado nunca gera pontos.

## Correção e pendência

- Lançamentos não são editados nem apagados.
- Ajuste de volume gera lançamento compensatório com a diferença entre os pontos recalculados e os
  já lançados do registro.
- Se a diferença deixaria o saldo negativo, o desconto é limitado ao saldo e o excedente é
  registrado como pendência, que não afeta acumulado nem saldo.

## Extrato e nível

- O cidadão consulta saldo, acumulado, lançamentos (data, origem, tipo, pontos) e nível.
- O nível é função do acumulado (créditos menos correções), nunca do saldo gasto.
- Faixas de nível são globais e configuradas pela plataforma; nenhum valor é fixado no código.
- Pontos não têm valor monetário nem resgate.

## Código do cidadão

- O código é gerado pelo servidor em Crockford Base32 com dígito verificador, único e sem dado
  pessoal.
- A leitura aceita separadores e ambiguidades (`I`/`L` → `1`, `O` → `0`, `U` → `V`).
- A regeneração invalida o código anterior e preserva o histórico.
- O código não autentica e a consulta pelo operador não expõe o cadastro do cidadão.

## Cenários

| Cenário | Resultado esperado |
| --- | --- |
| Fator 2 pontos/kg, 4,250 kg | 8 pontos |
| Fator 5 pontos/L, 3,000 L | 15 pontos |
| Ajuste de −1,000 kg sobre 4,250 kg | Correção de −2 pontos, crédito original intacto |
| Ajuste maior que o saldo | Saldo limitado a zero e pendência do excedente |
| Tipo sem fator vigente | Nenhum lançamento |
| Recebimento em ponto sem código | Nenhum lançamento |
