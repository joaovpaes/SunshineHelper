# Tela Controle: gravar os combos

- ID ou PR: PR E do ADR 0015
- Versão: —
- Situação: automatizado
- Destino: E48d: FlaUI (`Tela_Controle_mostra_o_estado_e_os_combos`), `ControllerSettingsTests` (combos de fábrica Select + Y 5 s e L3 + R3 3 s; recusas), `ComboRecorderTests` (a barra enche e zera), `ComboRecordingTests` e `ComboCheckTests` (grava, salva e recusa com o motivo); sobra o controle físico, em `uso-do-dia-a-dia.md` (Controle físico)

**Antes:** pacote de prévia e um controle visto pelo Windows (real, ou o virtual do Sunshine com `gamepad` em `x360`).

1. [ ] **Dado** o app aberto, **quando** olhar o menu, **então** há **Controle** entre Dispositivos e Log; com controle diz "Controle conectado.", sem, "Nenhum controle visto agora.".
2. [ ] **Dado** os combos de fábrica, **quando** abrir a tela, **então** "Fechar o jogo" mostra Select + Y e 5,0 s; "Abrir o overlay", L3 + R3 e 3,0 s.
3. [ ] (fora de transmissão ou com o combo desligado em Geral) **Dado** Select + Y, **quando** segurar, **então** a barra enche em 5 s e diz "Pronto: é esse o tempo."; soltar ou apertar mais um botão zera.
4. [ ] **Dado** "Gravar" no "Fechar o jogo", **quando** segurar LB + RB + A e soltar tudo, **então** aparece "Salvo: LB + RB + A. Vale na hora."; fechar e abrir mantém; na transmissão o novo fecha o jogo e o antigo não.
5. [ ] **Dado** a gravação, **quando** gravar um botão só, cinco botões, Menu + View juntos ou os botões do outro combo, **então** há aviso ("um combo precisa de pelo menos 2 botões" etc.) e o antigo fica.
