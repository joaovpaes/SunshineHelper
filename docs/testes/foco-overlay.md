# Foco firme do overlay

- ID ou PR: depois da preview.7
- Versão: depois da preview.7
- Situação: automatizado
- Destino: E48d: `--ui-test` (pega o foco e devolve ao jogo, linha `open report` com `got-front=yes`), `OverlayFocusConfirmTests` e `OverlayOpenReportTests`; sobra ver, em jogos reais, se os botões ainda chegam ao jogo, em `uso-do-dia-a-dia.md` (Foco do overlay)

**Antes:** pacote de prévia, transmissão, "Tirar o foco do jogo…" ligada. Abra e feche o overlay umas 10 vezes em jogos diferentes (pelo menos um em Unreal) e veja a tela **Log**.

1. [ ] **Dado** cada abertura, **quando** olhar o log, **então** há `overlay: took the focus (…)` com o caminho (`first request`, `after an unassigned key press` ou `after joining the input…`). Anote quantas vezes sai `opened without the focus` (esperado: nenhuma; antes eram 2 de 6).
2. [ ] **Dado** cada fechamento, **quando** olhar o log, **então** há `gave the focus back to the game (…)` e o jogo responde ao controle.
3. [ ] **Dado** o overlay aberto, **quando** apertar botões em cada jogo, **então** anote em quais os botões param de chegar e em quais continuam (um jogo de administrador continuava; é o caso da pausa).
4. [ ] **Dado** a tecla sem uso que o app manda (código 0xE8), **quando** abrir o overlay, **então** nada acontece no jogo nem no Windows.
