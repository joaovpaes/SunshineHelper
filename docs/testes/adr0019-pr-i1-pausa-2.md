# Pausa: launcher, fim e fechar o jogo

- ID ou PR: PR I1 do ADR 0019
- Versão: —
- Situação: automatizado
- Destino: E48f: passo 1 por `GamePauseServiceTests.Launcher_na_frente_congela_o_jogo_que_ele_abriu`; passo 2 por `Launcher_sozinho_diz_o_motivo` e `Launcher_sozinho_nao_congela`; passo 3 por `OverlayHostOpenCloseTests.Fim_da_transmissao_fecha_o_overlay_sozinho` (fecha e solta o jogo); passo 4: o pedido de fechar por `OverlayHostActionsTests.Fechar_ou_encerrar_o_jogo_retoma_antes_de_pedir` e `CloseGameServiceTests`, e o Select + Y soltar o jogo antes por `CloseGameRoundTests.Jogo_pausado_volta_antes_do_pedido_de_fechar` (E48g); passo 5 por `scripts/ci-smoke-restore.ps1` (cenário 3: Sair da bandeja com o jogo congelado)

**Antes:** o mesmo de [adr0019-pr-i1-pausa-1](adr0019-pr-i1-pausa-1.md).

1. [ ] **Dado** o Playnite em tela cheia na frente e um jogo aberto por ele, **quando** abrir o overlay, **então** pausa o **jogo**, nunca o Playnite.
2. [ ] **Dado** só o Playnite, **quando** abrir o overlay, **então** abre normal: `not paused: … is the launcher…`.
3. [ ] **Dado** o jogo pausado, **quando** encerrar a transmissão no celular, **então** o overlay fecha e o jogo volta.
4. [ ] **Dado** o jogo pausado, **quando** segurar Select + Y, **então** o jogo volta e o pedido de fechar funciona.
5. [ ] **Dado** o jogo pausado, **quando** sair do app pela bandeja, **então** o jogo volta.
