# Fechar o jogo pelo controle: confirmação e proteções

- ID ou PR: PR D do ADR 0016
- Versão: —
- Situação: a automatizar
- Destino: E48g

**Antes:** o mesmo de [adr0016-pr-d-fechar-1](adr0016-pr-d-fechar-1.md).

1. [ ] **Dado** o aviso de segunda segurada, **quando** esperar mais de 15 s e segurar, **então** o log diz que a confirmação expirou e recomeça (pede para fechar, não encerra).
2. [ ] **Dado** um jogo que pergunta "tem certeza?", **quando** segurar o combo e confirmar com o controle, **então** o jogo fecha como no caso normal.
3. [ ] **Dado** um programa aberto antes da transmissão (navegador) na frente, **quando** segurar o combo, **então** nada fecha: `it was open before the stream began`.
4. [ ] **Dado** a função ligada e **sem transmissão**, **quando** segurar o combo no controle do PC, **então** nada acontece.
5. [ ] **Dado** a caixa desmarcada, **quando** segurar o combo, **então** nada acontece e não há linha `fired`.
