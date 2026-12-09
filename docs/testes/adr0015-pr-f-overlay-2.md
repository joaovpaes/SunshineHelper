# Janela do overlay: restaurar, fim e opções

- ID ou PR: PR F do ADR 0015
- Versão: —
- Situação: automatizado
- Destino: E48g: passo 1 por `OverlayHostOpenCloseTests.Restaurar_agora_mantem_o_overlay_aberto_mesmo_sem_sessao`, `OverlayModelTests.After_a_restore_nothing_is_left_to_select_or_confirm`, `TriggerChannelHandlerTests.SessionEnd_por_desconexao_restaura_a_tela_mas_deixa_o_launcher_aberto` (o Restaurar agora é esse pedido) e `ControllerWatcherTests.Fim_da_sessao_para_de_ler` (os combos param); passo 2 por `OverlayHostOpenCloseTests.Fim_da_transmissao_fecha_o_overlay_sozinho`; passo 3 por `ControllerSettingsTests.ActiveCombos_fica_vazio_com_os_dois_desligados` e `OverlayHostOpenCloseTests.Sem_tomar_o_foco_a_janela_abre_sem_pedir_o_foco`; passo 4 por `ControllerSettingsTests.ActiveCombos_traz_o_fechar_o_jogo_quando_ligado` e `CloseGameRoundTests`

**Antes:** o mesmo de [adr0015-pr-f-overlay-1](adr0015-pr-f-overlay-1.md).

1. [ ] **Dado** "Restaurar agora", **quando** confirmar com **A**, **então** resolução, HDR e FPS voltam, **a transmissão continua** e o launcher fica aberto; aparece "Pronto…" e "Ambiente restaurado · a transmissão continua"; a opção apaga e os combos param até a próxima transmissão.
2. [ ] **Dado** o overlay aberto (sem restaurar), **quando** encerrar a transmissão, **então** ele fecha sozinho e a tela volta ao normal.
3. [ ] **Dado** "Abrir o overlay segurando este combo…" desmarcada, **quando** segurar L3 + R3, **então** não abre. Com "Tirar o foco…" desligada, abre sem tirar o foco do jogo.
4. [ ] **Dado** o overlay ligado, **quando** segurar Select + Y, **então** fechar o jogo ainda funciona.
