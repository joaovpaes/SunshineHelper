# Tela Controle no overlay: ver e gravar

- ID ou PR: PR J3 do ADR 0020
- Versão: —
- Situação: automatizado
- Destino: E48d: `--ui-test` (entra e volta da tela Controle), `OverlayModelControlTests` e `ControlModelTests` (combos, "global" ou "deste perfil", tempo de 0,5 em 0,5 s, gravar para todos, B cancela), `ComboRecordingTests` e `OverlayInputGateTests` (durante a gravação os combos ficam suspensos)

**Antes:** transmissão com o controle do celular (AP2). Só no overlay.

1. [ ] **Dado** o overlay, **quando** abrir **Controle** (entre Atalhos e Restaurar agora) com **A**, **então** abre; **B** volta.
2. [ ] **Dado** a tela, **quando** olhar, **então** mostra os dois combos com botões, tempo e "global" ou "deste perfil: ...".
3. [ ] **Dado** a linha de um combo, **quando** usar esquerda e direita, **então** o tempo muda de 0,5 em 0,5 s, "Salvo." e a tela do app mostra o novo.
4. [ ] **Dado** "Gravar para todos" no fechar o jogo, **quando** soltar, apertar LB + RB + Y e soltar, **então** mostra o combo com Salvar (A), Gravar de novo (X) e Cancelar (B); Salvar grava na hora.
5. [ ] **Dado** a gravação, **quando** gravar Select + Y ou L3 + R3, **então** o overlay não navega, o jogo não fecha e o overlay não fecha.
