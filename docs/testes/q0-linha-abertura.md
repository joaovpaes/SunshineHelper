# Linha de diagnóstico por abertura do overlay

- ID ou PR: Q0
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: TA5c (passo 1) e E48g: passo 2 por `OverlayOpenReportTests.Espera_a_pausa_terminar_antes_de_escrever` (`pause=Elevated`) e `OverlayHostOpenCloseTests.Foco_recusado_por_programa_de_administrador_pausa_e_depois_pede_a_frente_a_tarefa`; passo 3 por `OverlayOpenReportTests.A_parte_da_pausa_traz_o_resultado_e_o_motivo` e `GamePauseServiceTests.Launcher_sozinho_diz_o_motivo`; passo 4 por `OverlayOpenReportTests.Overlay_fechado_antes_da_leitura_aparece_na_linha` e `OverlayHostOpenCloseTests.Fechar_com_B_retoma_o_jogo_e_depois_devolve_o_foco`

**Antes:** pacote de prévia, transmissão ligada, "Tirar o foco do jogo…" e "Pausar o jogo…" ligadas. Depois de cada passo, veja a tela **Log**.

1. [ ] **Dado** um jogo comum (JR1) à frente, **quando** abrir o overlay, esperar 2 s e fechar, **então** há uma linha `overlay: open report: focus=…; before='…'; 100ms=overlay; 300ms=overlay; got-front=yes; pause=Paused`.
2. [ ] **Dado** um jogo de administrador (JR2), **quando** abrir e fechar, **então** há a linha `open report`; anote o que veio em `focus=`, `got-front=` e `pause=`.
3. [ ] **Dado** só o Playnite à frente, sem jogo, **quando** abrir e fechar, **então** a linha traz `pause=Protected (the launcher started no game with a window)`.
4. [ ] **Dado** o overlay, **quando** abrir e apertar B na mesma hora, **então** a linha pode trazer `closed` e `got-front=unknown` (e `focus=closed`, se o Windows ainda não tinha respondido ao pedido de foco; REF4), e o jogo volta como antes.
