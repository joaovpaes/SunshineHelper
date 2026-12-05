# Overlay igual depois das tomadas (PC2a-1)

- ID ou PR: PC2a
- Versão: v0.1.0-preview.22
- Situação: passou (2026-12-05, preview.22; relato do autor)

**Antes:** pacote de prévia instalado, transmissão aberta no celular (AP2) com um jogo em tela cheia e as opções
"Pausar o jogo" e "Pegar o foco" do overlay ligadas. Nada aqui é novo: o comportamento deve ser **o mesmo** da `preview.21`.

1. [x] **Dado** o jogo na frente, **quando** abrir o overlay pelo combo, **então** ele aparece com o nome do perfil no topo, o jogo congela e o `app.log` tem a linha `open report:` com `pause=Paused`.
2. [x] **Dado** o overlay aberto, **quando** apertar B, **então** o overlay fecha, o jogo volta a andar só depois de soltar o B e o `app.log` tem `gave the focus back to the game`.
3. [x] **Dado** o overlay aberto na tela Janelas, **quando** escolher outra janela com A, **então** ela vem para a frente, o overlay fecha e o `app.log` diz `the game stays paused while`; ao voltar ao jogo (Alt+Tab), ele volta a andar.
4. [x] **Dado** o overlay aberto, **quando** usar um atalho (ex.: Alt+Enter), **então** o overlay fecha e o atalho chega ao jogo; os textos do overlay aparecem no idioma escolhido (nenhuma chave como `Overlay.Status.Streaming` na tela).
5. [x] **Dado** o overlay aberto, **quando** encerrar a transmissão no celular, **então** o overlay fecha sozinho em até 1 s.
