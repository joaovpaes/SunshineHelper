# Tela Controle no overlay: recusas e combo do overlay

- ID ou PR: PR J3 do ADR 0020
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0020-pr-j3-overlay-1](adr0020-pr-j3-overlay-1.md).

1. [ ] **Dado** a gravação, **quando** gravar um botão só ou Start + Select, **então** é recusado com o motivo; A ou X grava de novo, B cancela.
2. [ ] **Dado** o combo do outro (ex.: L3 + R3 para fechar o jogo), **quando** gravar, **então** "o outro combo já usa estes botões".
3. [ ] **Dado** a gravação, **quando** não apertar nada por 10 s, **então** cancela sozinho.
4. [ ] **Dado** o combo do **overlay** salvo, **quando** segurar o novo até o fim, **então** salvo; sem segurar por 15 s ou fechando o overlay, fica o antigo ("não confirmado").
5. [ ] **Dado** o combo novo do overlay, **quando** fechar e abrir com ele, **então** abre.
