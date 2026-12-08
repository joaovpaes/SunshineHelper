# Pausar jogos de administrador

- ID ou PR: PR I2 do ADR 0019
- Versão: —
- Situação: automatizado
- Destino: E48d: TA3: `GamePauseServiceTests` (jogo de administrador congela e solta pela tarefa; sem a permissão não congela; tarefa antiga pede Atualizar) e `ElevatedCloseChainTests` (Suspend e Resume); passo 3 na E48e: `scripts/ci-smoke-restore.ps1` (app derrubado com o jogo congelado e reaberto: o jogo volta) e `GamePauseServiceTests.Jogo_de_administrador_que_ficou_pausado_e_solto_pela_tarefa_quando_o_app_abre`

**Antes:** permissão da tela Geral (se já dada, clique em **Atualizar** e confirme o aviso do Windows), "Pausar o jogo…" marcada, transmissão com um jogo de administrador aberto **pelo Sunshine/Playnite**.

1. [ ] **Dado** o jogo na frente, **quando** abrir o overlay, **então** o jogo para, os botões não chegam, log `paused '<jogo>' while the overlay is open` e topo "· jogo pausado".
2. [ ] **Dado** o jogo pausado, **quando** fechar com **B**, **então** volta: `resumed '<jogo>' (overlay closed)`. Anote o tempo (a tarefa agendada leva um instante).
3. [ ] **Dado** o jogo pausado, **quando** encerrar o app pelo Gerenciador de Tarefas e abrir de novo, **então** o jogo volta.
4. [ ] **Dado** a permissão removida, **quando** abrir o overlay, **então** não pausa: `use 'Allow closing administrator games' to pause it too`.
5. [ ] (se der) **Dado** a permissão de uma versão anterior sem Atualizar, **quando** abrir o overlay, **então** o log diz `use 'Update'` e não pausa.
