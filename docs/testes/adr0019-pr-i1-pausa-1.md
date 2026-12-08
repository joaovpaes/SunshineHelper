# Pausar o jogo com o overlay aberto

- ID ou PR: PR I1 do ADR 0019
- Versão: —
- Situação: automatizado
- Destino: E48d: `--ui-test` (congela ao abrir e solta ao fechar com B), `GamePauseServiceTests` e `OverlayHostActionsTests` (o atalho fecha o overlay, que solta o jogo, e só depois manda as teclas); sobra o que só se vê e ouve (jogo depois de trocar a resolução pausado, estalo no áudio), em `uso-do-dia-a-dia.md` (Som, Imagem e HDR)

**Antes:** versão de testes, transmissão, tela **Controle** com **"Pausar o jogo enquanto o overlay está aberto"** marcada (vem desmarcada). Veja as linhas `pause: …`. Jogo de administrador: [adr0019-pr-i2-pausa-admin-1](adr0019-pr-i2-pausa-admin-1.md).

1. [ ] **Dado** um jogo comum na frente, **quando** abrir o overlay, **então** o jogo para (imagem e som), os botões não o mexem, o topo diz "· jogo pausado" e o log `pause: paused '<jogo>' while the overlay is open`.
2. [ ] **Dado** o jogo pausado, **quando** fechar com **B**, **então** volta de onde parou, com som: `resumed '<jogo>' (overlay closed)`.
3. [ ] **Dado** o jogo pausado, **quando** mandar Alt + Tab pelo overlay, **então** o jogo volta **antes** de as teclas chegarem.
4. [ ] **Dado** o jogo pausado, **quando** trocar para um perfil de outra resolução e fechar o overlay, **então** anote se o jogo se ajusta, fica estranho ou fecha.
5. [ ] **Dado** pausar e voltar, **quando** ouvir, **então** anote se há estalo no áudio.
