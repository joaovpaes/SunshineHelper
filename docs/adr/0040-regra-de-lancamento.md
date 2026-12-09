# 0040. Regra de lançamento: degraus preview, candidata e estável; critérios, gravidade, volta atrás e correção urgente

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação (A1, A4, A5, A8, A10) e 0.1 · C6 (A11)
- Relacionados: 0036 (esteira), 0037 (teste da semana), 0046 (correções), 0051 (pré-requisitos nas notas)

## Contexto

As previews saíam sem critério fixo de aprovação e sem degraus até a estável.

## Decisão

**Princípio:** testar antes de promover. Uma versão só sobe de degrau depois de passar no teste do degrau anterior.
Publicar a preview antes do teste é normal: ela é o veículo do teste. O detalhe está na skill `sh-notas-release`.

| Degrau | Etiqueta | Quando | Aprovação |
|---|---|---|---|
| 1 · Pacote de PR | — | PR arriscado com rótulo `testar-pr` (artefato da CI por 7 dias; não é versão) | — |
| 2 · Preview | `vX.Y.0-preview.N` | Fechamento de cada ciclo (antes de a cota acabar), como pré-versão | "pode publicar" |
| 3 · Candidata | `vX.Y.0-rc.N` | Itens do marco feitos e última preview aprovada; daqui em diante só correções | "pode promover" |
| 4 · Estável | `vX.Y.0` | Candidata aprovada no teste de 15 min no AP4; mesmo commit | "pode promover" |

- **Gravidade:** rótulos `bloqueante`, `importante`, `menor`; bloqueante impede subir de degrau.
- **Volta atrás:** desligar o interruptor ou voltar à preview anterior; número de versão nunca é reaproveitado.
- **Correção urgente:** segue o ADR 0046.
- **Notas:** `docs/releases/<etiqueta>.md` no formato do `_modelo.md`, **`## English` primeiro e `## Português`
  depois**, pelo menos 800 caracteres, com Requirements, Known limits, Devices tested e Games tested. O workflow recusa
  notas fora disso; `tools/checar_publicacao.py` confere antes.
- **Primeira aplicação:** `v0.1.0-preview.21` (ciclo C1); `v0.1.0-rc.1` no fim do C6; `v0.1.0` só depois do teste de 15 min da
  candidata no AP4 (sem espera de uso; adendo de 2026-12-09).

## Adendo (2026-12-09, aceito pelo autor): o fluxo `promover` (A11)

**Problema:** o release-please criaria a estável em um commit diferente do testado (adendo do ADR 0036).

**Decisão:**

- `promover.yml` roda à mão, na `main`, com a etiqueta da candidata. Só aceita a candidata **mais nova** da versão, já
  publicada como pré-versão.
- Recompila **o commit da etiqueta da candidata**, carimba `vX.Y.Z` e cria a release como **rascunho**. As notas vêm da
  `main` (`docs/releases/vX.Y.Z.md`), porque são escritas depois da candidata.
- Publicar o rascunho é um passo à parte, depois do "pode promover".
- As três etiquetas (preview, candidata e estável) usam a mesma compilação, `build-package.yml`.

**Risco aceito:** recompilar não garante um arquivo idêntico byte a byte (a versão carimbada muda, e a imagem do runner
pode mudar). A conferência do commit pelo `promover.yml` e o teste de 15 min da candidata cobrem isso.

## Alternativas consideradas

- **Publicar estável direto da `main`:** sem teste no PC, contraria P10.
- **release-please para tudo:** não lida bem com pré-versões (risco C11 do ADR 0036).

## Consequências

- `preview-release.yml` passa a aceitar `-rc.N` no A10; release-please e o workflow `promover` entram no A11.
- Promover, publicar e mesclar exigem as palavras exatas do autor (ADR 0059).

## Adendo (2026-12-09, decisão do autor): sem espera de uso

- Nenhuma versão espera uma semana de uso real, nem relato de uso. O único teste manual do autor é o **teste livre de 15 min**
  no AP4 (`docs/testes/regressao-15min.md`); o resto é automático (CI, S-ADB, autoverificação).
- Relatos de uso o autor envia quando quiser; **nenhuma issue, portão ou promoção fica presa a eles**.
- A estável não tem teste manual extra: é o mesmo commit da candidata (o `promover.yml` confere).
