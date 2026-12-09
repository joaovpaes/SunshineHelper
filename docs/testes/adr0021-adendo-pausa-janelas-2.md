# Janelas: quando o Windows recusa o foco

- ID ou PR: adendo do ADR 0021
- Versão: —
- Situação: automatizado
- Destino: E48f: passo 1 por `OverlayHostActionsTests.Foco_recusado_na_janela_escolhida_deixa_o_overlay_aberto` (texto `Overlay.Windows.FocusRefused`) e `OverlayFocusConfirmTests.Windows_recusa_e_o_log_diz`; passo 2 (jogo de administrador) vai para a E48g, junto com a frente sobre jogo de administrador (p2)

**Antes:** o mesmo de [adr0021-adendo-pausa-janelas-1](adr0021-adendo-pausa-janelas-1.md).

1. [ ] **Dado** um jogo em que o overlay abre sem o foco, **quando** **A** numa janela, **então** o overlay fica aberto: "O Windows não deixou trazer essa janela para a frente. Use Alt+Tab no PC."
2. [ ] **Dado** um jogo de administrador, **quando** a janela vier à frente, **então** o log não mostra mais "did not bring".
