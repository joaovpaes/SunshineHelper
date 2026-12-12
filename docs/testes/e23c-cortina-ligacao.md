# Cortina de transição ligada à transmissão

- ID ou PR: E23c
- Versão: —
- Situação: a automatizar
- Destino: S-ADB (tablet)
- Último resultado: 2026-12-12, AP4, aprovado (conexão; JR1 a JR4 ao abrir e fechar; JR4 saindo pelo menu do jogo; reteste de fluidez (180 quadros por segundo) e do fechamento de JR3 e JR4 sem a tela "em execução")

**Antes:** extensão 1.3.0 do Playnite instalada e Playnite reaberto. Na tela **Geral**, grupo **Recursos em teste**, ligar
"Cortina de transição" (`transitions.curtain`) e "Avisos do Playnite" (`playnite.notices`).

No tablet (AP4), o Claude conduz com o controle virtual, com prints do PC; vale para JR1 a JR4:

1. [ ] **Dado** o app aberto, **quando** conectar pelo Moonlight, **então** a cortina "Preparando <aparelho>" cobre a troca de
   tela e sai com o Playnite à frente (`app.log`: `curtain-shown`, `curtain-left`).
2. [ ] **Dado** o Playnite na tela, **quando** iniciar o jogo, **então** a cortina "Iniciando <jogo>" sai só com o jogo à
   frente, e o jogo responde ao controle.
3. [ ] **Dado** o jogo aberto, **quando** fechar pelo overlay ou segurando View + Y, **então** a cortina "Fechando <jogo>" sai
   com o Playnite à frente. Se o jogo não fechar (pergunta para salvar), a cortina sai na hora.
4. [ ] **Dado** o jogo aberto, **quando** sair pelo menu do próprio jogo, **então** o Playnite volta sem a área de trabalho
   aparecer.

**Se algo falhar:** pacote de diagnóstico (tela Log) e as linhas `curtain` do `app.log`. A cortina não toma o foco nem os
cliques; desligar o interruptor faz ela sair na hora.
