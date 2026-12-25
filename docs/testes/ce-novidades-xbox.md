# Novidades do controle do estado no Xbox (CE1 a CE4)

- ID ou PR: CE1, CE2, CE3 e CE4 (#630)
- Versão: 0.2.0-preview.8 (main 1f33c52c)
- Situação: automatizado
- Destino: teste do tablet (`tools/tablet_e2e.ps1`), blocos `saida` (CE2), `encerrar` (CE3), `preso` (CE1) e `antes` (CE4): 0 falhas em 2026-12-25, na `main` f22289dc. O que só se percebe usando fica em `uso-do-dia-a-dia.md` (Cortina que pergunta)
- O que pode falhar: não apareceu a pergunta | fechou o programa errado | cortina ficou presa | a transmissão não acabou | outra coisa

**Antes:** a transmissão é pelo Xbox (AP1); o tablet fica só com este roteiro. Os 4 interruptores já estão ligados. Peça ao Claude
para abrir o **Programa de teste** antes de conectar: ele trava de propósito, fica minimizado no PC e é ele que você vai finalizar.

**Passo que não aconteceu** (nenhum jogo demorou, por exemplo): marque como certo só se tudo correu bem, e me diga depois quais não apareceram.

1. [ ] **Dado** um jogo aberto, **quando** abrir o overlay, ir com RB até **Janelas**, escolher o **Programa de teste** (etiqueta "Aberto antes") e usar **X** e **A**,
   **então** aparece "Pedido enviado", mas ele continua na lista, porque está travado.
2. [ ] **Dado** o mesmo lugar, **quando** apertar **Y**, **então** a pergunta avisa que ele já estava aberto antes. **B** não fecha nada. **Y** de novo e **A**: ele some da
   lista, e o jogo volta normal ao fechar o overlay. Se houver duas linhas iguais, use a que **não** diz "Administrador".
   No log: `windows#8108: ended 'ProgramaDeTeste', which was open before the stream; what it had started was left alone`.
3. [ ] **Dado** o jogo aberto, **quando** escolher **Fechar o jogo** no overlay, **então** ele fecha e o Playnite volta, como sempre. Se o jogo demorar mais de 15 s, a cortina
   pergunta: **A** "Encerrar agora" ou **B** "Ver o jogo".
4. [ ] **Dado** o Playnite na tela, **quando** abrir um jogo que costuma demorar, **então**, se passar de 15 s, a cortina diz "Está demorando mais que o normal", com
   **B** "Voltar ao Playnite". Sem apertar nada, o jogo aparece normalmente.
5. [ ] **Dado** um jogo de loja aberto, **quando** escolher **Encerrar sessão** no overlay, **então** a transmissão acaba sozinha e o Xbox volta à lista do Moonlight. Se uma loja
   demorar a fechar, a cortina diz o nome dela e resolve em uns 15 s.

**Se algo falhar:** anote a hora no relógio e o que viu. Linhas `windows`, `closeGame`, `curtain` e `endSession` do `app.log`.
