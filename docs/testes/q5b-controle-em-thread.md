# Controle do overlay lido em thread própria

- ID ou PR: Q5b
- Versão: —
- Situação: a automatizar
- Destino: S-ADB

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Ler o controle do overlay em thread própria" (`overlay.inputThread`). Aparelho de teste: o tablet (AP4), pelo fluxo S-ADB. Abra o `app.log`.

1. [ ] **Dado** uma transmissão com jogo aberto, **quando** abrir o overlay pelo combo, **então** o `app.log` diz `reading the controller on its own thread`, e o botão do combo não conta como toque.
2. [ ] **Dado** o overlay aberto, **quando** navegar (direcional, A, B), **então** cada toque vale uma vez, o direcional repete segurando e B fecha o overlay.
3. [ ] **Dado** o overlay fechado, **quando** abrir de novo, **então** abre e fecha sem travar e o jogo volta a rodar (sem botão vazando para ele).
4. [ ] **Dado** o interruptor desligado, **quando** abrir o overlay, **então** não há a linha `reading the controller on its own thread` e tudo funciona como antes.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
