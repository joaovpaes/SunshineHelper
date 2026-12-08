# Janela do overlay: restaurar, fim e opções

- ID ou PR: PR F do ADR 0015
- Versão: —
- Situação: a automatizar
- Destino: E48g

**Antes:** o mesmo de [adr0015-pr-f-overlay-1](adr0015-pr-f-overlay-1.md).

1. [ ] **Dado** "Restaurar agora", **quando** confirmar com **A**, **então** resolução, HDR e FPS voltam, **a transmissão continua** e o launcher fica aberto; aparece "Pronto…" e "Ambiente restaurado · a transmissão continua"; a opção apaga e os combos param até a próxima transmissão.
2. [ ] **Dado** o overlay aberto (sem restaurar), **quando** encerrar a transmissão, **então** ele fecha sozinho e a tela volta ao normal.
3. [ ] **Dado** "Abrir o overlay segurando este combo…" desmarcada, **quando** segurar L3 + R3, **então** não abre. Com "Tirar o foco…" desligada, abre sem tirar o foco do jogo.
4. [ ] **Dado** o overlay ligado, **quando** segurar Select + Y, **então** fechar o jogo ainda funciona.
