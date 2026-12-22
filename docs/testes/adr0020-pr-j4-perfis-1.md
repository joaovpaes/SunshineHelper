# Combos por perfil na tela Perfis

- ID ou PR: PR J4 do ADR 0020
- Versão: —
- Situação: automatizado
- Destino: `ProfileCombosTabTests`, `ProfileComboDraftTests` e `ComboRecordingTests` (E18; a aba mudou: só vale depois de Salvar, sem − e +)

**Antes:** um controle ligado ao PC (ou grave pelo overlay, [adr0020-pr-j3-overlay-1](adr0020-pr-j3-overlay-1.md)).

1. [ ] **Dado** um perfil existente, **quando** abrir **Perfis**, **então** há **Combos do controle neste perfil** ("Usa o global: ... · segurar ... s"); num perfil novo, "Salve o perfil antes de gravar combos para ele".
2. [ ] **Dado** **Gravar para este perfil** no fechar o jogo, **quando** gravar LB + RB + Y, **então** "Combo deste perfil: LB + RB + Y" e "Salvo"; outros perfis e a tela Controle não mudam.
3. [ ] **Dado** o combo próprio, **quando** usar − e +, **então** muda o tempo só dele (apagados quando usa o global).
4. [ ] **Dado** o combo próprio, **quando** **Usar o global**, **então** ele é apagado.
5. [ ] **Dado** um combo igual ao outro em vigor (ex.: L3 + R3 para fechar), **quando** gravar, **então** é recusado com o motivo.
