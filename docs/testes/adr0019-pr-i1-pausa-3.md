# Pausa: queda, limite e opção desmarcada

- ID ou PR: PR I1 do ADR 0019
- Versão: —
- Situação: a automatizar
- Destino: E48f

**Antes:** o mesmo de [adr0019-pr-i1-pausa-1](adr0019-pr-i1-pausa-1.md).

1. [ ] **Dado** o jogo pausado, **quando** encerrar o app pelo Gerenciador de Tarefas, **então** o jogo fica parado; ao abrir o app, volta: `resumed '<jogo>' (found paused when the app started)`.
2. [ ] **Dado** o overlay aberto por 10 minutos, **quando** passar o tempo, **então** o jogo volta sozinho e o overlay mostra "O jogo voltou: estava pausado havia 10 minutos."
3. [ ] **Dado** a opção desmarcada, **quando** abrir o overlay, **então** nada é pausado.
