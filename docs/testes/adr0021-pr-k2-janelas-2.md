# Janelas: launcher, jogo e privacidade

- ID ou PR: PR K2 do ADR 0021
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0021-pr-k2-janelas-1](adr0021-pr-k2-janelas-1.md).

1. [ ] **Dado** o launcher, **quando** **X** ou **Y**, **então** recusa ("O launcher não é fechado por aqui").
2. [ ] **Dado** o jogo, **quando** **Y** e confirmar com **A**, **então** "Finalizar ...?", o jogo fecha e o overlay fica na lista.
3. [ ] **Dado** um jogo de administrador, **quando** usar X e Y, **então** funcionam com a permissão; sem ela, a tela manda permitir em Geral. Com a pausa ligada, X ou Y no jogo pausado funciona (ele volta a rodar antes).
4. [ ] **Dado** o overlay aberto, **quando** abrir uma janela nova pelo PC, **então** em até 2 s ela entra e a seleção não muda.
5. [ ] **Dado** o `app.log`, **quando** olhar as linhas de `windows`, **então** mostram o programa, **nunca o título da janela**.
