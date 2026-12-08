# Tela Controle no overlay: padrão, pausa e queda

- ID ou PR: PR J3 do ADR 0020
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0020-pr-j3-overlay-1](adr0020-pr-j3-overlay-1.md).

1. [ ] **Dado** o combo global diferente do de fábrica, **quando** olhar, **então** aparece **Voltar ao padrão (todos)** e ele volta; se for o de fábrica, não aparece.
2. [ ] **Dado** a tela, **quando** ligar e desligar "Fechar o jogo pelo controle", **então** funciona (global); não há como desligar o combo do overlay.
3. [ ] **Dado** a pausa ligada, **quando** gravar, **então** o jogo fica pausado e volta ao fechar o overlay.
4. [ ] **Dado** a gravação, **quando** tirar a pilha do controle, **então** cancela ("o controle desconectou"), nada muda.
