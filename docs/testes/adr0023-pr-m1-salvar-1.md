# Salvar no perfil pelo overlay

- ID ou PR: PR M1 do ADR 0023
- Versão: —
- Situação: automatizado
- Destino: E48d: `AdjustModelTests` (nada para salvar, aplique antes, pergunta só com o que mudou, B cancela), `ProfileSaveRuleTests` (só o item mudado vira valor fixo, o resto fica) e `--ui-test` (salva no perfil, na memória e no `settings.json`)

**Antes:** transmissão com um perfil em uso; overlay → **Ajustes**.

1. [ ] **Dado** nada mudado, **quando** olhar e apertar **X**, **então** aparece apagado no rodapé e diz "Nada para salvar".
2. [ ] **Dado** a resolução mudada sem aplicar, **quando** X, **então** "Aplique antes com A".
3. [ ] **Dado** aplicada, **quando** **X**, **então** "Salvar no perfil <nome>?" só com a linha da resolução; **B** cancela sem gravar.
4. [ ] **Dado** a pergunta, **quando** **A**, **então** "Salvo no perfil <nome>.", X apaga e o log `adjust: saved to profile '<nome>': resolution …`.
5. [ ] **Dado** a tela **Perfis**, **quando** olhar, **então** a resolução nova está em "Valor fixo" e HDR e FPS como estavam.
