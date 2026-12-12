# Cortina de transição: lojas à frente e aviso A/B

- ID ou PR: E23d (#418)
- Versão: —
- Situação: a automatizar
- Destino: S-ADB (tablet)
- Último resultado: 2026-12-12, AP4, aprovado nos passos 1 a 3; passo 4 (E23-LOJA-QUIETA) ainda não rodou (JR3 e JR4 com a loja minimizada; A e B com uma loja de teste; conexão com loja insistindo)

**Antes:** extensão 1.3.0 do Playnite e os interruptores "Cortina de transição" (`transitions.curtain`) e "Avisos do
Playnite" (`playnite.notices`) ligados.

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

**Se algo falhar:** linhas `curtain` do `app.log`; desligar o interruptor faz a cortina sair na hora.
