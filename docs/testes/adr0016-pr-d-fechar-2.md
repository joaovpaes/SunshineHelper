# Fechar o jogo pelo controle: confirmação e proteções

- ID ou PR: PR D do ADR 0016
- Versão: —
- Situação: automatizado
- Destino: E48g: passo 1 por `CloseGameSecondHoldTests.Confirmacao_expira_e_a_segurada_seguinte_comeca_do_zero`; passo 2 por `Jogo_que_fecha_ao_pedir_fecha_e_volta_ao_launcher` (o "tem certeza?" é do próprio jogo: uso do dia a dia); passo 3 por `Programa_aberto_antes_da_transmissao_e_protegido`; passo 4 por `Sem_transmissao_nao_fecha`; passo 5 por `Desligado_nao_olha_nada`, `ControllerWatcherTests.Com_fechar_o_jogo_desligado_nao_le_o_controle_nem_na_sessao` e `ControllerSettingsTests.ActiveCombos_so_tem_o_overlay_enquanto_fechar_o_jogo_esta_desligado`

**Antes:** o mesmo de [adr0016-pr-d-fechar-1](adr0016-pr-d-fechar-1.md).

1. [ ] **Dado** o aviso de segunda segurada, **quando** esperar mais de 15 s e segurar, **então** o log diz que a confirmação expirou e recomeça (pede para fechar, não encerra).
2. [ ] **Dado** um jogo que pergunta "tem certeza?", **quando** segurar o combo e confirmar com o controle, **então** o jogo fecha como no caso normal.
3. [ ] **Dado** um programa aberto antes da transmissão (navegador) na frente, **quando** segurar o combo, **então** nada fecha: `it was open before the stream began`.
4. [ ] **Dado** a função ligada e **sem transmissão**, **quando** segurar o combo no controle do PC, **então** nada acontece.
5. [ ] **Dado** a caixa desmarcada, **quando** segurar o combo, **então** nada acontece e não há linha `fired`.
