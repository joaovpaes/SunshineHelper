# Fechar o jogo pelo controle: fecha e protege o launcher

- ID ou PR: PR D do ADR 0016
- Versão: —
- Situação: automatizado
- Destino: E48d: TA3: `CloseGameServiceTests`, `CloseGameTargetTests` e `CloseGameSecondHoldTests` (fecha e volta ao launcher; launcher na frente fecha o jogo que ele abriu e não adivinha entre dois; pausa depois de fechar; launcher sozinho protegido; segunda segurada encerra)

**Antes:** `gamepad` em `x360`; em **Geral**, o launcher na lista de programas (ex.: `Playnite.FullscreenApp`) e **Fechar o jogo que está na frente...** marcado (vale na hora). Combo padrão Select + Y por 5 s. Linhas do `app.log` começam com `closeGame`. Use um jogo que **não** rode como administrador.

1. [x] **Dado** um jogo aberto pelo Playnite numa transmissão, **quando** segurar o combo por 5 s, **então** o jogo fecha, o Playnite volta e o log mostra `asked '<jogo>' to close`, `'<jogo>' closed` e `brought 'Playnite...' to the front`. _2026-11-27, jogo comum: fechou em 1,6 s; o Windows não deixou trazer o Playnite, mas ele já estava na frente._
2. [ ] **Dado** o Playnite em tela cheia com o foco (falhou em 2026-11-27 com `'Playnite.FullscreenApp' is protected (it is the launcher)`), **quando** segurar o combo, **então** o log diz `'Playnite.FullscreenApp' (the launcher) is in front; closing the game it started, '<jogo>'` e o jogo fecha. Se aparecer `started 2 programs with a window ... (nomes)` ou `started no game with a window`, mande a linha.
3. [ ] **Dado** o jogo recém-fechado e o Playnite na frente, **quando** segurar o combo de novo, **então** nada fecha: `combo ignored: pause after the last round` (primeiros 5 s) ou `'Playnite...' is protected (it is the launcher)`.
4. [ ] **Dado** o Playnite na frente sem jogo aberto, **quando** segurar o combo, **então** nada fecha e o log diz que o launcher é protegido.
5. [ ] **Dado** um jogo que ignora o pedido de sair, **quando** segurar o combo, esperar 5 s (`did not close; hold the combo again within 15 s to end it`) e segurar de novo dentro de 15 s, **então** o jogo é encerrado (`ended '<jogo>'`) e o Playnite volta.
