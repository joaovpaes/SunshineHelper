# Combos por perfil pelo settings.json

- ID ou PR: PR J1 do ADR 0020
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** sem tela ainda; edite o `settings.json` com o app fechado.

1. [ ] **Dado** o perfil do celular com `"controller": { "closeGameCombo": { "buttons": ["leftShoulder", "rightShoulder", "y"], "holdMs": 5000 } }`, **quando** abrir o app, **então** abre sem erro.
2. [ ] **Dado** uma transmissão pelo celular, **quando** olhar o log, **então** há `watching the controllers for 2 combo(s): closeGame (profile 'celular'), overlay (global)`.
3. [ ] **Dado** a transmissão, **quando** segurar Select + Y (o do pareamento) e depois LB + RB + Y por 5 s, **então** o primeiro não fecha o jogo e o segundo fecha.
4. [ ] **Dado** o overlay → Ajustes, **quando** trocar para um perfil sem `controller`, **então** em até 1 s o log mostra `closeGame (global)` e Select + Y volta a fechar.
5. [ ] **Dado** um `closeGameCombo` igual ao do overlay (`leftThumb`, `rightThumb`), **quando** abrir o app, **então** recusa o arquivo: "No perfil 'celular', o combo de fechar o jogo e o do overlay não podem ter os mesmos botões."
