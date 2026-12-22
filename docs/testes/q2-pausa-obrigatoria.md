# Pausa obrigatória e exceções

- ID ou PR: Q2c
- Versão: —
- Situação: automatizado
- Destino: E48f: passo 1 por `OverlayFreezeFirstTests.Congela_antes_de_abrir_a_janela` e `ControllerPageTests.The_freeze_row_is_always_locked_on`; passo 2 por `GamePauseServiceTargetTests.Jogo_nas_excecoes_nao_pausa_e_o_log_diz_o_motivo`; passo 3 sem objeto desde o PV13c (a chave e a opção "Pausar" saíram)

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Congelar o jogo antes do overlay e achá-lo pelo Playnite". Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) para as conferências.

1. [ ] **Dado** a chave **ligada** e a caixa "Pausar o jogo enquanto o overlay está aberto" **desmarcada** na tela Controle, **quando** abrir o overlay sobre um jogo comum, **então** o jogo pausa do mesmo jeito (a pausa é obrigatória).
2. [ ] **Dado** o nome do jogo em `pauseExceptions` no `settings.json` (passo em `docs/preview-como-usar.md`, seção "Jogo que não deve ser pausado"), **quando** abrir o overlay sobre ele, **então** o jogo não pausa e o `app.log` diz `not paused: '<jogo>' is in the pause exceptions`.
3. [ ] **Dado** a chave **desligada** e a caixa desmarcada, **quando** abrir o overlay, **então** nada pausa, como na versão anterior.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
