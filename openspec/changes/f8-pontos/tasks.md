# F8 — Tarefas

## Incremento 1 — domínio e política (este PR)

- [x] `FatorDePontos` com vigência, validação de valor e de intervalo.
- [x] `LancamentoPontos` append-only com crédito, correção e pendência.
- [x] `FaixaNivel` global configurável, sem valor fixo.
- [x] `CodigoDoCidadao` com geração, validação e invalidação por regeneração.
- [x] `CodigoCrockford` (geração, normalização de leitura e dígito verificador).
- [x] `PoliticaDePontos` (piso, diferença de correção e limite de saldo).
- [x] Testes de domínio cobrindo `CA-02` e `CA-03`.

## Incremento 2 — persistência, API e tela

- [ ] Configurações EF, `DbSet`s, filtros de leitor e migration `F8Pontos`.
- [ ] Serviços de aplicação: fator por organização, extrato do cidadão, código e consulta por código.
- [ ] Crédito na mesma transação do registro de volume de retirada e do recebimento com código.
- [ ] Correção automática no ajuste de volume, com pendência do excedente.
- [ ] Faixas de nível sincronizadas da configuração da plataforma.
- [ ] Endpoints: extrato, código, regeneração, fatores e consulta por código com limite de taxa.
- [ ] Tela de extrato do cidadão com saldo, nível, histórico e código; remoção do placeholder
      `extrato-pontos` do catálogo, do E2E e do `docs/tdd.md` (checklist do F12).
- [ ] Testes de aplicação e de integração dos cenários de `CA-02` e `CA-03`.

## Incremento 3 — fotos

- [ ] Upload, reencode sem EXIF/GPS, moderação e serving público (`RF-09`, `RF-10`, `DT-26`).
