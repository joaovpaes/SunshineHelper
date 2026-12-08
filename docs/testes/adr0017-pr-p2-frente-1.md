# O overlay pega a frente sobre um jogo de administrador

- ID ou PR: PR P2 do adendo do ADR 0017
- Versão: —
- Situação: a automatizar
- Destino: E48g

**Antes:** **Atualizar** na tela Geral ([adr0017-pr-p1-focus](adr0017-pr-p1-focus.md)); um jogo de administrador aberto pelo Playnite na transmissão.

1. [ ] **Dado** sem pausa, **quando** abrir o overlay (L3 + R3), **então** vem à frente em cerca de 1 s e recebe os botões: `opened without the focus: the program in front runs as administrator; asking the administrator task for the front` e `took the front over '…' through the administrator task (when it opened)`.
2. [ ] **Dado** a pausa ligada, **quando** abrir, **então** o jogo congela e o overlay vem logo depois (cerca de 1,5 s); **B** devolve o jogo.
3. [ ] **Dado** a tela **Janelas**, **quando** **A** em outra janela, **então** ela vem à frente.
4. [ ] **Dado** HDR mudado em Ajustes, **quando** o Playnite pegar a frente, **então** 1 s depois há `took the front back after the change (…)` ou `… through the administrator task (after the change)`; fechar o overlay devolve o jogo; a linha `focus: in front before the change…` continua.
5. [ ] **Dado** a permissão removida, **quando** abrir o overlay, **então** abre sem a frente e o log manda usar "Permitir fechar jogos de administrador". Permita de novo no fim.
