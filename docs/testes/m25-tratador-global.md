# Tratador global de exceções: erro na tela e erro fatal no meio da transmissão

- ID ou PR: M25
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA5c cobre o passo 1 sem transmissão real (`--ui-test`: erro na tela registrado com `[9001]`, overlay e pausa seguem); passos 2 a 5 (rajada, erro fatal, reabertura) seguem a automatizar

**Antes:** pacote de prévia instalado, um perfil que muda a resolução (e o HDR, se a TV tiver), a pausa do jogo ligada e uma
transmissão pelo Moonlight disponível. Saia do app pela bandeja (**Sair**) e abra o **PowerShell** na pasta do app.

1. [ ] **Dado** o app fechado, **quando** rodar `.\SunshineHelper.exe --crash-test ui`, iniciar a transmissão e abrir o overlay pelo combo, **então** aparece a notificação "Algo deu errado", o overlay e a transmissão continuam, e o `app.log` tem uma linha `crash: [9001]`.
2. [ ] **Dado** o passo 1, **quando** abrir o overlay mais 2 vezes em menos de 1 minuto, **então** o app fecha, a resolução e o HDR da TV voltam ao normal em até 10 s, o jogo não fica congelado, e o `app.log` tem `[9003]` seguido de `[9005]`.
3. [ ] **Dado** o app fechado, **quando** rodar `.\SunshineHelper.exe --crash-test fatal`, iniciar a transmissão e abrir o overlay (o jogo congela), **então** em cerca de 3 s o app fecha, o jogo volta a rodar, a tela volta ao normal e o `app.log` tem `[9003]` e `[9005]`.
4. [ ] **Dado** o passo 2 ou 3, **quando** abrir o app normalmente (sem `--crash-test`), **então** ele abre sem aviso de sessão presa e a próxima transmissão aplica o perfil normalmente.
5. [ ] **Dado** o app aberto normalmente, **quando** transmitir e abrir o overlay, **então** nada de diferente acontece e o `app.log` não tem nenhuma linha `crash:`.
