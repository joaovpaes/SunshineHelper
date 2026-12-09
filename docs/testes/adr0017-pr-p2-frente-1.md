# O overlay pega a frente sobre um jogo de administrador

- ID ou PR: PR P2 do adendo do ADR 0017
- Versão: —
- Situação: automatizado
- Destino: E48g: passo 1 por `OverlayHostOpenCloseTests.Foco_recusado_por_programa_de_administrador_pausa_e_depois_pede_a_frente_a_tarefa` e `OverlayFrontServiceTests.Pede_a_frente_para_o_proprio_app_quando_o_jogo_roda_como_administrador`; passo 2 por `GamePauseServiceTests.Jogo_de_administrador_congela_e_solta_pela_tarefa`, `OverlayFreezeFirstTests.Pela_tarefa_elevada_o_limite_e_de_1_5_s` e `OverlayHostOpenCloseTests.Fechar_com_B_retoma_o_jogo_e_depois_devolve_o_foco`; passo 3 por `WindowsModelTests.A_traz_a_janela_selecionada_para_a_frente_sem_pergunta` e `OverlayHostActionsTests.Trazer_outra_janela_mantem_o_jogo_pausado_ate_ele_voltar_para_a_frente`; passo 4 por `OverlayHostActionsTests.Troca_de_perfil_que_perde_a_frente_pede_a_frente_de_volta_1_s_depois` e `OverlayFrontServiceTests.Recusa_da_tarefa_vai_para_o_log_com_o_motivo`; passo 5 por `OverlayFrontServiceTests.Sem_a_permissao_explica_onde_ligar`. O Windows real entre programa comum e de administrador: uso do dia a dia (linha Jogo de administrador)

**Antes:** **Atualizar** na tela Geral ([adr0017-pr-p1-focus](adr0017-pr-p1-focus.md)); um jogo de administrador aberto pelo Playnite na transmissão.

1. [ ] **Dado** sem pausa, **quando** abrir o overlay (L3 + R3), **então** vem à frente em cerca de 1 s e recebe os botões: `opened without the focus: the program in front runs as administrator; asking the administrator task for the front` e `took the front over '…' through the administrator task (when it opened)`.
2. [ ] **Dado** a pausa ligada, **quando** abrir, **então** o jogo congela e o overlay vem logo depois (cerca de 1,5 s); **B** devolve o jogo.
3. [ ] **Dado** a tela **Janelas**, **quando** **A** em outra janela, **então** ela vem à frente.
4. [ ] **Dado** HDR mudado em Ajustes, **quando** o Playnite pegar a frente, **então** 1 s depois há `took the front back after the change (…)` ou `… through the administrator task (after the change)`; fechar o overlay devolve o jogo; a linha `focus: in front before the change…` continua.
5. [ ] **Dado** a permissão removida, **quando** abrir o overlay, **então** abre sem a frente e o log manda usar "Permitir fechar jogos de administrador". Permita de novo no fim.
