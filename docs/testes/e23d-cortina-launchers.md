# Cortina de transição: lojas à frente e aviso A/B

- ID ou PR: E23d (#418)
- Versão: —
- Situação: a automatizar
- Destino: S-ADB (tablet)
- Último resultado: 2026-12-12, AP4, aprovado nos passos 1 a 4 (JR3 e JR4 com a loja minimizada; A e B com uma loja de teste; conexão com loja insistindo)

**Antes:** extensão 1.6.0 do Playnite; a cortina (PV13f) e os avisos do Playnite (PV13e) não têm mais
interruptor.

Com `transitions.curtainExit` ligado (CE2), o aviso do passo 4 vem aos 15 s, **B** volta ao Playnite nos passos 2 e 4, e a cortina que volta depois
da loja já mostra a saída. A loja e a saída têm caso próprio no teste do tablet: `tools/tablet_e2e.ps1 -Only saida`.

No tablet (AP4), o Claude conduz com o controle virtual:

1. [ ] **Dado** o Playnite na tela, **quando** iniciar JR3 e JR4, **então** a janela da loja é minimizada atrás da cortina e o
   jogo chega à frente (`app.log`: `curtain#6304: minimized …`).
2. [ ] **Dada** uma janela com o nome de processo de uma loja que insiste em voltar, **quando** passarem 8 s de "jogo
   iniciando", **então** o aviso aparece; **A** mostra a janela com a etiqueta "Cortina recolhida" e a cortina volta quando a
   janela some; **B** tira o aviso e não pergunta de novo.
3. [ ] **Dada** a mesma janela na frente, **quando** conectar pelo Moonlight, **então** o Playnite chega à frente e a cortina
   sai.
4. [ ] **Dada** uma janela com o nome de processo de uma loja que é minimizada e não volta, **quando** passarem 20 s de
   "jogo iniciando" sem o jogo, **então** o aviso aparece; **A** traz a janela de volta à frente; **B** tira o aviso.

**Se algo falhar:** linhas `curtain` do `app.log`; o perfil do aparelho sem cortina não a mostra.
