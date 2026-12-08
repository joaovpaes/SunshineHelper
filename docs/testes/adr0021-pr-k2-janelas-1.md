# Tela Janelas do overlay

- ID ou PR: PR K2 do ADR 0021
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado"

**Antes:** transmissão com um jogo aberto pelo launcher e, se puder, um navegador aberto **antes** da transmissão.

1. [ ] **Dado** o overlay, **quando** **A** em **Janelas** (sem "em breve"), **então** abre; **B** volta.
2. [ ] **Dado** a lista, **quando** olhar, **então** está como o Alt+Tab, o jogo primeiro, com LAUNCHER, ABERTO ANTES, MINIMIZADA e ADMINISTRADOR; o overlay e o app não aparecem.
3. [ ] **Dado** uma janela, **quando** **A**, **então** o overlay fecha e ela vem à frente: `brought '...' to the front`.
4. [ ] **Dado** o navegador, **quando** **X**, **então** pergunta "Fechar '...'?"; B cancela; A fecha (ou pergunta se salva) e a lista atualiza.
5. [ ] **Dado** o navegador, **quando** **Y**, **então** não pergunta: "Aberto antes da transmissão: dá para fechar (X), não finalizar"; o Y fica apagado no rodapé.
