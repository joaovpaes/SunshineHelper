# Pausa: queda, limite e opção desmarcada

- ID ou PR: PR I1 do ADR 0019
- Versão: —
- Situação: automatizado
- Destino: E48f: passo 1 por `scripts/ci-smoke-restore.ps1` (cenário 1, E48e: app derrubado e reaberto, o jogo volta) e `GamePauseServiceTests.Pausa_nova_solta_antes_a_que_ficou_de_uma_queda`; passo 2 por `GamePauseServiceTests.Limite_de_tempo_solta_depois_de_10_minutos` e `OverlayHostActionsTests.Pausa_de_10_minutos_acaba_com_o_overlay_aberto` (aviso `Overlay.PauseExpired`); passo 3 por `GamePauseServiceTests.Desligado_nao_congela_nada` e `OverlayFreezeTests.Sem_pausa_pedida_fechar_nao_retoma_nada`

**Antes:** o mesmo de [adr0019-pr-i1-pausa-1](adr0019-pr-i1-pausa-1.md).

1. [ ] **Dado** o jogo pausado, **quando** encerrar o app pelo Gerenciador de Tarefas, **então** o jogo fica parado; ao abrir o app, volta: `resumed '<jogo>' (found paused when the app started)`.
2. [ ] **Dado** o overlay aberto por 10 minutos, **quando** passar o tempo, **então** o jogo volta sozinho e o overlay mostra "O jogo voltou: estava pausado havia 10 minutos."
3. [ ] **Dado** a opção desmarcada, **quando** abrir o overlay, **então** nada é pausado.
