# Design

## Context

A F3 grava `RegistroDeVolume` em `Domain/Retiradas`, com `OrigemDoVolume` (`Retirada`,
`RecebimentoEmPonto`, `Ajuste`), `Quantidade` com sinal apenas em ajuste, `RegistroOriginalId`,
`DataLocal` e `OperadorUsuarioId`; a F4 expõe recebimento em ponto e o painel. A F7 entrega outbox
de e-mail e é pré-requisito da fase. O cidadão é um usuário de Identity em
`Infrastructure/Identidade/Usuario`, sem organização; a equipe é isolada por `OrganizacaoId` e
`IEntidadeDaOrganizacao`.

O TDD já define o modelo em 4.2/4.3 e os fluxos em 6.7/6.8. Esta mudança implementa a fase F8 nas
decisões `DT-45` a `DT-49`, registradas em `docs/tdd.md` seção 14. Veja também
`docs/prd-desafios.md` 7.1, 7.4, 9 e 12.4.

## Goals / Non-Goals

**Goals:**

- Crédito de pontos na mesma transação do volume, idempotente e sem crédito retroativo.
- Correção somente por lançamento compensatório, com saldo nunca negativo.
- Extrato e nível derivados, sem campo de saldo editável e sem números de faixa no código.
- Código pessoal legível, regenerável e sem dado pessoal, usado só para identificação no
  recebimento.
- Fotos validadas, sem metadados de localização, aprovadas antes de qualquer exposição pública.
- Isolamento A/B e privacidade verificados por teste, não por convenção.

**Non-Goals:**

- Resgate, ranking, impacto estimado, verificação de organização e administração da plataforma.
- Backfill de volumes anteriores à fase e edição de lançamentos já gravados.
- Gestão de faixas pela plataforma (F10) e qualquer armazenamento externo de imagens.
- Migração de dados existentes ou alteração de contratos das rotas de retirada e recebimento.

## Decisions

### D1 — Ledger append-only e crédito dentro da transação do volume

`LancamentoPontos` é append-only (`ICollection` nunca exposta para edição; `UPDATE` e `DELETE`
negados quando a permissão do login permitir) e guarda cidadão, organização, `RegistroVolumeId`,
fator copiado, pontos inteiros, tipo (Crédito, Correção, Pendência), instante e motivo. O crédito é
calculado em `piso(Quantidade × fator vigente na DataLocal)` e gravado pelo mesmo `SaveChanges` que
persiste o `RegistroDeVolume`, com chave idempotente por registro. Sem fator, grava zero lançamento
e não falha a operação. Motivo: volume e extrato não podem divergir, e o critério de saída da fase
exige crédito na mesma transação. Alternativa (worker assíncrono) foi descartada porque o painel e o
extrato poderiam divergir e porque o único efeito realmente assíncrono já é coberto pela outbox de
F7. Alternativa (calcular na leitura) foi descartada porque a mudança de fator reescreveria pontos
passados, contra RN-02.

### D2 — Elegibilidade e identificação do cidadão no recebimento

Crédito existe apenas para `Retirada` com `SolicitacaoId` de cidadão identificado e para
`RecebimentoEmPonto` vinculado a um cidadão identificado pelo `CodigoCidadao`. A identificação
acontece antes do registro, grava o vínculo no volume e não cria pontos por si só. Ajuste nunca
credita; ele corrige. Motivo: RN-03 e RF-05. Alternativa (pontuar o recebimento anônimo e ajustar
depois) foi descartada por criar pontos sem dono e por dificultar contestação.

### D3 — Correção compensatória com limite em zero

Ajuste recalcula os pontos do registro original e grava a diferença como `Correção`; o lançamento
original permanece. Se o total corrigido ficar negativo, o saldo é limitado a zero e o excedente é
gravado como `Pendência`, que não entra no saldo nem no nível e exige tratamento administrativo. A
transação usa lock na linha do registro original. Motivo: RN-02. Alternativa (apagar ou editar
lançamento) foi descartada por quebrar auditoria e por contrariar o caráter append-only.

### D4 — Faixas de nível por configuração, nível derivado

`FaixaNivel` (nome, pontos mínimos, ordem) é global e semeada na inicialização por configuração
versionada, de forma idempotente, com validação de mínimos únicos e crescentes. O nível é calculado
na consulta sobre os pontos acumulados (créditos menos correções, sem pendências e sem o saldo de
resgates, que não existe). Na F8 as faixas são somente leitura; a gestão visual fica na F10. Motivo:
RN-04 e PRD 12.4. Alternativa (faixas em migration com números fixos) foi descartada por engessar
ajuste de produto; alternativa (nível gravado no usuário) foi descartada por exigir recálculo em
toda correção.

### D5 — Código do cidadão em Crockford Base32

Código com 8 símbolos do alfabeto Crockford (sem `I`, `L`, `O` e `U`) mais 1 dígito verificador
calculado por módulo 37, gerado com `RandomNumberGenerator`, gravado sem dado pessoal. Unicidade
global por índice, com nova tentativa em colisão. Regeneração marca o anterior como inativo na
mesma transação e devolve 409 em concorrência perdida. O código não autentica, não substitui senha
e não é aceito em rota de leitura de dados; a identificação pelo Operador devolve apenas o mínimo
necessário para o recebimento, com limite de taxa. O QR é renderizado no cliente a partir do código.
Motivo: legível por câmera e por digitação, com detecção de erro. Alternativa (GUID impresso) foi
descartada por ser longo e sujeito a erro; alternativa (derivar de CPF ou e-mail) foi descartada por
expor dado pessoal.

### D6 — Storage de fotos em pasta configurável

`FotoPonto` guarda organização, ponto, nome opaco do arquivo, tipo normalizado, tamanho, largura e
altura, hash, estado (Pendente, Aprovada, Rejeitada, Removida), motivo, autor e datas. O arquivo vai
para pasta configurada fora de `wwwroot`, com nome gerado pelo servidor (nunca o nome enviado). O
upload é multipart em área temporária, valida quantidade por ponto, tamanho, tipo por assinatura e
decodificação real, reencoda com SkiaSharp removendo EXIF/GPS, calcula hash e descarta original e
temporários. Motivo: CA-04. Alternativa (apagar apenas o bloco EXIF) foi descartada por deixar GPS
em outros contêineres e por não normalizar a imagem; alternativa (storage externo) foi descartada
por adicionar custo e credencial sem necessidade da fase.

### D7 — Serving público e ciclo de vida

`GET /api/v1/publico/pontos/{pontoId}/fotos/{fotoId}` é anônimo, serve apenas `Aprovada`, responde
404 nos demais estados, envia `X-Content-Type-Options: nosniff`, tipo derivado do arquivo
normalizado e cache curto. Aprovar, rejeitar e remover exigem Administrador, motivo em rejeitar e
remover, e gravam `Auditoria` na mesma transação. Remoção é lógica e tira a foto do público
imediatamente. Órfãos só são apagados por rotina administrativa auditada, e a pasta entra no backup.
Motivo: RF-10 e rastreabilidade. Alternativa (apagar o arquivo na remoção) foi descartada por
inviabilizar revisão e denúncia; alternativa (filtrar no cliente) foi descartada por expor foto não
aprovada.

### D8 — API, frontend e remoção do placeholder

As rotas seguem o padrão existente (`PoliticasDeAcesso`, `ProblemDetails`, OpenAPI) e derivam a
organização do token, nunca do corpo. O placeholder `extrato-pontos` do catálogo e da navegação de
F12 sai na mesma entrega que cria `GET /api/v1/pontos/extrato`, sem redirecionamento silencioso.
Motivo: TDD 12.3 e coerência de navegação. Alternativa (manter o placeholder até o fim da fase) foi
descartada por deixar link morto ao lado de recurso real.

## Risks / Trade-offs

- [Faixas semeadas erradas ou ausentes] → seed idempotente, validação de mínimos únicos e
  crescentes e teste que falha com faixa inválida; produto define os valores iniciais.
- [Fator alterado com lançamentos existentes] → fator copiado no lançamento, encerramento em vez de
  edição e teste de CA-02 para mudança posterior.
- [Código do cidadão adivinhável] → alfabeto amplo com verificador, limite de taxa na identificação,
  resposta mínima e auditoria de uso.
- [Foto com metadado residual] → reencode obrigatório, teste que inspeciona o binário servido e
  recusa de formatos não normalizáveis.
- [Pasta de fotos sem backup ou com permissão ampla] → caminho fora de `wwwroot`, permissão mínima,
  backup no runbook e verificação antes do PR.
- [Crédito fora da transação do volume] → teste de integração com falha forçada e rollback conjunto.
- [Retenção de fotos ainda em aberto no PRD] → nenhuma rotina de expurgo automático nesta fase;
  decidir com produto e segurança antes de produção.

## Migration Plan

1. Migration aditiva: `FatorPontos`, `LancamentoPontos`, `FaixaNivel`, `CodigoCidadao` e
   `FotoPonto`, com índices únicos e FKs; reversível por contração.
2. Seed idempotente das faixas iniciais na inicialização, a partir de configuração; nenhuma faixa
   com valor fixo no código.
3. Deploy da API e da SPA; criar a pasta de fotos com permissão de escrita e incluir no backup.
4. Rollback: republicar o binário anterior e reverter a migration; arquivos de foto não são
   apagados e a rotina de órfãos só remove arquivo sem registro após auditoria.

## Open Questions

- Valores iniciais das faixas de nível: definidos por produto em configuração, não neste documento e
  não no repositório.
- Política de retenção das fotos: pendência do PRD 12.2, não bloqueia o desenho; nenhuma rotina de
  expurgo é criada na F8.
