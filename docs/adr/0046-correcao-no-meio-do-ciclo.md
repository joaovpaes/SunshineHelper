# 0046. Faixa de correção no meio do ciclo

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação
- Relacionados: 0040 (gravidade), 0055 (orçamento do ciclo)

## Contexto

Defeitos aparecem no meio do ciclo, às vezes durante um PR do plano. Sem regra, ou o PR do plano se mistura com a
correção, ou a correção espera uma semana.

## Decisão

- **Bloqueante:** (1) guardar o PR atual como rascunho; (2) abrir uma correção pequena a partir da `main` (ID **F-N**),
  com teste que reproduz o problema; (3) depois de mesclar, retomar o PR guardado.
- **Importante:** primeira tarefa do próximo ciclo. **Menor:** fila.
- No máximo **1 PR do plano e 1 de correção** abertos ao mesmo tempo.
- A correção sai do orçamento de construção (75%), sem reserva à parte (ADR 0055); bloqueante primeiro. Bloqueante
  achado na fase de teste é a primeira tarefa do próximo ciclo.
- No ROADMAP a correção aparece como F-N ao lado do item afetado. Toda correção tem issue com gravidade e o rótulo
  `correcao`, linha no `problemas.log` e passagem de bastão.

## Alternativas consideradas

- **Corrigir dentro do PR em andamento:** mistura riscos e atrasa os dois.
- **Reserva fixa para correções:** somava mais de 100% com as fases do ciclo (ADR 0055).

## Consequências

O `CLAUDE.md` tem a seção "Correções no meio do ciclo".
