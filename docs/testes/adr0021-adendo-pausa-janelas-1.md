# Pausa mantida e foco com o overlay aberto

- ID ou PR: adendo do ADR 0021
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (TA2 e --ui-test) e passar a "automatizado"

**Antes:** **pausa do jogo** ligada, um jogo aberto pelo launcher e o navegador aberto.

1. [ ] **Dado** overlay → Janelas, **quando** **A** no navegador, **então** ele vem à frente e o jogo **continua pausado**: `the game stays paused while 'msedge' is in front`.
2. [ ] **Dado** o jogo pausado atrás, **quando** voltar por Alt+Tab ou mouse, **então** em até 1 s roda: `resumed '...' (the game is in front again)`.
3. [ ] **Dado** o mesmo, **quando** voltar por Janelas → **A** no jogo, **então** despausa e vem à frente, sem ler o A como aperto dele.
4. [ ] **Dado** o jogo pausado atrás do navegador, **quando** abrir e fechar o overlay (**B**), **então** continua pausado e nada novo é pausado.
5. [ ] **Dado** o jogo pausado, **quando** **X** no navegador, **então** ele fecha e o jogo continua pausado.
