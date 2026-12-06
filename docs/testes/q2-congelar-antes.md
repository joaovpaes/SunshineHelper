# Congelar o jogo antes de mostrar o overlay

- ID ou PR: Q2b
- Versão: —
- Situação: pendente

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Congelar o jogo antes do overlay e achá-lo pelo Playnite". Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) para as conferências.

1. [ ] **Dado** a transmissão no tablet com um jogo comum na frente, **quando** abrir o overlay pelo controle, **então** o jogo para de reagir ao controle desde o primeiro instante (nenhum botão do combo chega ao jogo) e o overlay aparece sem aviso. No log, a linha `open report:` traz `freeze-ms=` (menos de 300) e `freeze-before-show=yes`.
2. [ ] **Dado** o overlay aberto, **quando** fechar com **B**, **então** o jogo volta a andar e o foco volta para ele (igual ao que era sem a chave).
3. [ ] **Dado** um jogo que roda como administrador e a permissão da tela Geral já dada, **quando** abrir o overlay, **então** o overlay aparece em até cerca de 1,5 s; se passar disso, mostra o aviso "Jogo não pausado: a pausa demorou demais" e, se a pausa terminar depois, o aviso some sozinho. No log, `freeze-before-show=yes` ou `timeout`.
4. [ ] **Dado** o overlay aberto com o aviso de pausa que falhou (jogo com anticheat que recusa), **quando** fechar, **então** nada fica congelado e o jogo continua normal (confira no Gerenciador de Tarefas que o jogo não está "Suspenso").
5. [ ] **Dado** a chave **ligada** e a caixa "Pausar o jogo enquanto o overlay está aberto" **desmarcada** na tela Controle, **quando** abrir o overlay sobre um jogo comum, **então** o jogo pausa do mesmo jeito (Q2c: a pausa é obrigatória).
6. [ ] **Dado** o nome do jogo em `pauseExceptions` no `settings.json` (passo no `docs/preview-como-usar.md`), **quando** abrir o overlay, **então** o jogo não pausa e o `app.log` diz `not paused: '<jogo>' is in the pause exceptions`.
7. [ ] **Dado** a chave **desligada**, **quando** abrir o overlay, **então** tudo se comporta como na versão anterior e a linha `open report:` não tem `freeze-ms=`.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
