# Pausa obrigatória e exceções

- ID ou PR: Q2c
- Versão: —
- Situação: a automatizar
- Destino: E48f

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Congelar o jogo antes do overlay e achá-lo pelo Playnite". Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) para as conferências.

1. [ ] **Dado** a chave **ligada** e a caixa "Pausar o jogo enquanto o overlay está aberto" **desmarcada** na tela Controle, **quando** abrir o overlay sobre um jogo comum, **então** o jogo pausa do mesmo jeito (a pausa é obrigatória).
2. [ ] **Dado** o nome do jogo em `pauseExceptions` no `settings.json` (passo em `docs/preview-como-usar.md`, seção "Jogo que não deve ser pausado"), **quando** abrir o overlay sobre ele, **então** o jogo não pausa e o `app.log` diz `not paused: '<jogo>' is in the pause exceptions`.
3. [ ] **Dado** a chave **desligada** e a caixa desmarcada, **quando** abrir o overlay, **então** nada pausa, como na versão anterior.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
