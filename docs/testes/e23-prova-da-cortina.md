# Prova da cortina: abrir e fechar sem o Windows aparecer

- ID ou PR: E23 (critério de saída do 0.2, ADR 0034)
- Versão: v0.2.0-preview.8
- Situação: pendente

À mão por decisão do João (2026-12-22): o teste automático do tablet está suspenso até ser reformulado.

**Antes:** app na `v0.2.0-preview.8`, extensão 1.6.0 do Playnite, tablet AP4 com o controle ligado. São **10 voltas por jogo**,
de JR1 a JR4, cerca de 2 minutos cada. Dá para fazer um jogo por dia (uns 20 minutos). Uma volta são os passos 1 a 4.

**É falha:** aparecer, mesmo que por um instante, a área de trabalho, a barra de tarefas, uma janela do Windows ou a janela da
loja. **Não é falha:** a cortina, a tela preta, o Playnite, o jogo e a loja que você mesmo mandou mostrar com o A.

1. [ ] **Dado** o Moonlight na lista de apps, **quando** abrir o **Playnite**, **então** a cortina "Preparando" cobre tudo até o
   Playnite aparecer (`app.log`: `curtain#6301: shown (Connect)`).
2. [ ] **Dado** o Playnite na tela, **quando** abrir o jogo da vez pelo controle, **então** a cortina "Iniciando" cobre tudo até o
   jogo aparecer, e o jogo responde ao controle (`shown (Launch)`).
3. [ ] **Dado** o jogo no menu dele, **quando** fechar, **então** a cortina "Fechando" cobre tudo até o Playnite aparecer
   (`shown (Close)`). Nas voltas ímpares, feche pelo overlay: segure L3 + R3, **Fechar o jogo** e confirme. Nas pares, segure
   **View + Y** por 5 segundos.
4. [ ] **Dado** o Playnite na tela, **quando** apertar Voltar no tablet, segurar o Playnite na lista e tocar em **Sair do Jogo**,
   **então** a transmissão acaba e o PC volta ao que era (`session summary` com `reverted=ok`).
5. [ ] **Uma vez só, no fim, com o JR1: dado** o jogo aberto, **quando** apertar Voltar no tablet, abrir o Playnite de novo e
   fechar o jogo, **então** a cortina "Fechando" fica até o Playnite aparecer (D-CORTINA-FECHAR-APOS-RETOMADA).

**Falhou:** anote o jogo, a volta, o passo e o que apareceu. Três falhas seguidas no mesmo jogo: pare esse jogo e passe ao
próximo. O que deu certo não precisa anotar: o Claude conta as voltas no `app.log`.

**Resultado:** `JR1 10 ok; JR2 falhou na volta 3, passo 2: apareceu a barra`.
