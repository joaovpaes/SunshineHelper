# Pausa: launcher, fim e fechar o jogo

- ID ou PR: PR I1 do ADR 0019
- Versão: —
- Situação: a automatizar
- Destino: E48f

**Antes:** o mesmo de [adr0019-pr-i1-pausa-1](adr0019-pr-i1-pausa-1.md).

1. [ ] **Dado** o Playnite em tela cheia na frente e um jogo aberto por ele, **quando** abrir o overlay, **então** pausa o **jogo**, nunca o Playnite.
2. [ ] **Dado** só o Playnite, **quando** abrir o overlay, **então** abre normal: `not paused: … is the launcher…`.
3. [ ] **Dado** o jogo pausado, **quando** encerrar a transmissão no celular, **então** o overlay fecha e o jogo volta.
4. [ ] **Dado** o jogo pausado, **quando** segurar Select + Y, **então** o jogo volta e o pedido de fechar funciona.
5. [ ] **Dado** o jogo pausado, **quando** sair do app pela bandeja, **então** o jogo volta.
