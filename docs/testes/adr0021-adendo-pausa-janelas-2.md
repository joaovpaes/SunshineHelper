# Janelas: quando o Windows recusa o foco

- ID ou PR: adendo do ADR 0021
- Versão: —
- Situação: a automatizar
- Destino: E48f

**Antes:** o mesmo de [adr0021-adendo-pausa-janelas-1](adr0021-adendo-pausa-janelas-1.md).

1. [ ] **Dado** um jogo em que o overlay abre sem o foco, **quando** **A** numa janela, **então** o overlay fica aberto: "O Windows não deixou trazer essa janela para a frente. Use Alt+Tab no PC."
2. [ ] **Dado** um jogo de administrador, **quando** a janela vier à frente, **então** o log não mostra mais "did not bring".
