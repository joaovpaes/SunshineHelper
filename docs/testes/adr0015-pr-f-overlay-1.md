# Janela do overlay: abrir e fechar

- ID ou PR: PR F do ADR 0015
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado"

**Antes:** pacote de prévia, **transmissão de verdade**, controle do aparelho visto pelo Windows (`gamepad` em `x360`). Depois de cada item, veja a tela **Log**.

1. [ ] **Dado** o jogo na frente, **quando** segurar L3 + R3 por 3 s, **então** aparece a faixa escura à direita, com "Transmitindo para <aparelho> · perfil <perfil>"; Perfis, Ajustes e Janelas apagadas com "EM BREVE" (Atalhos acesa a partir do PR H); **Restaurar agora** selecionada; log `overlay: opened`.
2. [ ] **Dado** "Tirar o foco do jogo…" ligada (tela Controle), **quando** apertar botões com o overlay aberto, **então** o jogo não reage. Se reagir, procure "opened without the focus" e conte (risco R8).
3. [ ] **Dado** o overlay aberto, **quando** apertar **B**, **então** fecha, o jogo volta à frente e nada muda na tela ou resolução.
4. [ ] **Dado** o overlay aberto, **quando** segurar L3 + R3 de novo, **então** não abre outro.
5. [ ] **Dado** "Restaurar agora", **quando** apertar **A** e depois **B**, **então** a pergunta é cancelada e volta ao menu (não fecha o overlay).
