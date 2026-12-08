# Atalhos no overlay

- ID ou PR: PR H1 do ADR 0015
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** pacote de prévia, transmissão, um jogo ou o Bloco de Notas na frente. Veja as linhas `shortcut: …`. Atalhos de fábrica: Fechar janela (Alt + F4), Trocar de janela (Alt + Tab), Mostrar a área de trabalho (Win + D), Escape (Esc).

1. [ ] **Dado** o overlay aberto, **quando** **A** em Atalhos, **então** aparecem os quatro com as teclas à direita; **B** volta.
2. [ ] **Dado** o Bloco de Notas e outra janela, **quando** **A** em "Trocar de janela", **então** o overlay fecha, a outra vem à frente: `shortcut: sent 'Trocar de janela' (Alt + Tab)`.
3. [ ] **Dado** o overlay em Atalhos, **quando** **A** em "Mostrar a área de trabalho", **então** aparece a área de trabalho (Win + D).
4. [ ] **Dado** um menu aberto no jogo, **quando** **A** em "Escape", **então** o menu fecha.
5. [ ] **Dado** o Bloco de Notas na frente, **quando** **A** em "Fechar janela", **então** ele fecha (pergunta se salva, se houver texto).
