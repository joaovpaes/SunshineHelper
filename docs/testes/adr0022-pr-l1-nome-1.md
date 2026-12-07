# Nome do jogo pela extensão do Playnite

- ID ou PR: PR L1 do ADR 0022
- Versão: —
- Situação: arquivado
- Destino: extensão em uso diário desde a preview.22

**Antes:** instale a extensão pelo botão do L2 ([adr0022-pr-l2-botao-1](adr0022-pr-l2-botao-1.md)) ou copie `playnite-extension\SunshineHelper.PlayniteBridge` para `%AppData%\Playnite\Extensions\` (portátil: `Extensions` na pasta do Playnite) e **reinicie o Playnite**.

1. [ ] **Dado** um jogo aberto pelo Playnite, **quando** ver `%LocalAppData%\SunshineHelper\playnite-game.json`, **então** tem nome, `processId` e pasta; ao fechar o jogo, o arquivo some.
2. [ ] **Dado** uma transmissão, **quando** segurar o combo de fechar, **então** o aviso e o resultado ("fechado") usam o nome do Playnite, não o do processo.
3. [ ] **Dado** overlay → Janelas, **quando** X ou Y no jogo (comum ou de administrador), **então** a pergunta usa o nome do Playnite ("Finalizar '<nome do jogo>'?").
4. [ ] **Dado** o `app.log`, **quando** olhar, **então** aparece uma vez `'<processo>' is the game '...' in Playnite`.
5. [ ] **Dado** a extensão apagada e o Playnite reiniciado, **quando** repetir, **então** tudo como antes, com o nome do processo.
