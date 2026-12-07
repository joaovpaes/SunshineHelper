# Linha de diagnóstico por abertura do overlay

- ID ou PR: Q0
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA5c cobre o passo 1 (`--ui-test`: linha `open report` com `got-front=yes` e `pause=Paused`, jogo falso); passos 2 a 4 (jogo de administrador, sem jogo, B na hora) seguem a automatizar

**Antes:** pacote de prévia, transmissão ligada, "Tirar o foco do jogo…" e "Pausar o jogo…" ligadas. Depois de cada passo, veja a tela **Log**.

1. [ ] **Dado** um jogo comum (JR1) à frente, **quando** abrir o overlay, esperar 2 s e fechar, **então** há uma linha `overlay: open report: focus=…; before='…'; 100ms=overlay; 300ms=overlay; got-front=yes; pause=Paused`.
2. [ ] **Dado** um jogo de administrador (JR2), **quando** abrir e fechar, **então** há a linha `open report`; anote o que veio em `focus=`, `got-front=` e `pause=`.
3. [ ] **Dado** só o Playnite à frente, sem jogo, **quando** abrir e fechar, **então** a linha traz `pause=Protected (the launcher started no game with a window)`.
4. [ ] **Dado** o overlay, **quando** abrir e apertar B na mesma hora, **então** a linha pode trazer `closed` e `got-front=unknown`, e o jogo volta como antes.
