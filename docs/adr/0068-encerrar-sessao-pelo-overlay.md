# 0068. Encerrar a sessão pelo overlay

- Status: aceita (2026-12-21, pelo autor: linha apagada sem o porteiro)
- Data: 2026-12-21
- Pilares: P1 (experiência de transmissão), P2 (estado anterior), P4 (privilégio mínimo), P5 (orquestrador), P11 (segredos)
- Plano: I43a (o botão, este ADR); I43b (a cortina de saída, adendo abaixo)

## Contexto

Sair da transmissão depende do aparelho: no Android e no Fire TV exige um gesto ou um menu do Moonlight; no Xbox há um
atalho. Falta a saída pelo controle, igual em todos, como num console.

O Sunshine encerra a transmissão quando o comando do app termina. Com o porteiro (ADR 0062), isso acontece quando o
Playnite fecha. Evidência no PC do autor:
- 2026-12-21, fechando o Playnite à mão: 11:50:14.636 o porteiro termina; 11:50:14.784 `App exited with code [0]`;
  11:50:15.418 `Process terminated`. Menos de 1 s entre o porteiro sair e o Sunshine acabar.
- 2026-12-20: o `--shutdown` (opção oficial do Playnite, já usada pelo porteiro) fechou a tela cheia em 1,4 a 3,6 s,
  sem jogo rodando.
- Falta provar num aparelho a sequência inteira, saindo do overlay e com um jogo aberto (P10).

## Decisão

1. **Linha "Encerrar sessão" na aba Início**, a última, depois de "Fechar o jogo", atrás do interruptor
   `overlay.endSession`, **desligado** na primeira preview. Pergunta antes: **A** encerra, **B** cancela.
2. **A sequência**, depois do A:
   1. o overlay espera soltar o A, descongela o jogo e o Playnite (programa congelado não responde) e fecha (desde o FL4,
      fecha primeiro e descongela depois: ADR 0016, adendo 13);
   2. o app pede para o jogo fechar, como clicar no X dele, e espera até 15 s;
   3. espera o Playnite registrar o fim do jogo (até 5 s), para não perder o tempo de jogo;
   4. pede ao Playnite que saia pelo `--shutdown` e espera até 15 s;
   5. o porteiro termina, o Sunshine encerra a transmissão e o fim normal da sessão devolve o PC (P2). O app não
      desfaz nada por conta própria.
3. **Nada é encerrado à força**, nem com "encerrar sem confirmar" ligado, nem com uma confirmação pendente do "Fechar o
   jogo". Por isso a base é o pedido do "Sair do Jogo" (`QuitGameCloser`, ADR 0016, adendo 9), que só pede, e não a
   rodada do "Fechar o jogo", que pode forçar.
4. **Os casos difíceis:**

   | Caso | O que acontece |
   |---|---|
   | Nenhum jogo aberto | Vai direto ao Playnite |
   | O jogo não fecha em 15 s (por exemplo, pergunta se quer salvar) | Para ali: Playnite e transmissão continuam, e um aviso diz que o jogo ainda está aberto |
   | Mais de um candidato, ou jogo de administrador sem a permissão (ADR 0017) | Para ali, com aviso. O app não adivinha e não abre UAC (P4) |
   | O jogo já estava aberto antes da transmissão, ou está na lista de protegidos do usuário | O jogo fica aberto no PC e a sessão encerra |
   | Playnite em tela cheia aberto antes da transmissão | Fecha e não volta, igual a sair pelo menu do Playnite |
   | Playnite em modo janela aberto antes da transmissão | O modo janela volta no fim, pela marca que já existe (ADR 0062, adendo 10) |
   | O Playnite não fecha em 15 s | A transmissão continua, e um aviso manda sair pelo Moonlight |
   | Transmissão sem o porteiro (app Desktop, ou Playnite direto no Sunshine) | A linha não funciona: ver o item 5 |

5. **Só com o porteiro rodando:** sem ele, fechar o Playnite não garante o fim da transmissão, e no Desktop não há o que
   fechar. A linha **aparece apagada**, com o motivo: "Só quando a transmissão abre o Playnite pelo Sunshine Helper. Saia
   pelo Moonlight".
6. **Registro:** uma linha no `app.log` por etapa, com o tempo e o motivo quando parar, sem caminhos (P11).
7. **Testes:** a decisão de cada caso e a sequência com interfaces falsas, inclusive "nunca força"; depois, a prova num
   aparelho, com e sem jogo, antes de ligar o interruptor.

### Adendo I43b (cortina de saída, 2026-12-21, aceito pelo autor: opção A)

**Problema (`app.log` de 2026-12-21, 5 encerramentos no celular):** com jogo, a cortina "jogo parou" saía quando o
Playnite vinha à frente (12:48:30.0), o Playnite só fechava em 12:48:34.4, o porteiro terminava em 12:48:39.2 e a
transmissão acabava em 12:48:40.8: uns 9 a 11 s de Playnite ou área de trabalho à vista.

**Decisão:**
1. **Uma cortina só, do A ao fim** (`CurtainKind.EndSession`), com o cartão do aparelho, o mesmo da entrada, com ou sem
   jogo. Entra de uma vez, antes de pedir qualquer coisa ao jogo ou ao Playnite, e não espera janela nenhuma.
2. **Enquanto ela está na tela**, os avisos do jogo ("jogo parou", janela que some) não a trocam; só uma transmissão nova
   troca. Loja conhecida à frente é minimizada, sem a pergunta A/B.
3. **Sai antes da hora** se o encerramento parar (a pessoa precisa ver o motivo, no aviso que já existe) ou se uma caixa
   de pergunta do Windows vier à frente. Nesse caso não volta. Limite: 60 s, com aviso.
4. **Depois do fim da sessão fica mais 2 s:** o aparelho ainda recebeu a tela por até 1,0 s depois de o app devolver o PC.
5. **O cartão "Encerrando a sessão…"** não aparece quando a cortina cobre; sem a cortina (interruptor, perfil), aparece
   como antes.
6. **O app avisa o porteiro** que o Playnite fechou (ADR 0062, adendo 12), para não esperar de 4,4 a 4,9 s à toa.
7. **Interruptores:** o mesmo `overlay.endSession` (desligado) e o `transitions.curtain`, que já valem.

**Risco aceito:** uma pergunta desenhada dentro do próprio jogo (salvar?) fica coberta por até 15 s; depois a cortina sai
com o aviso.

### Adendo I43c (correções do teste e saída pelo Playnite, 2026-12-21, aceito pelo autor: opção A)

**Teste no celular (2026-12-21):** Wonder e Beast encerraram cobertos, e o porteiro saiu cerca de 10 ms depois do aviso
(antes, 4,4 a 4,9 s). Falhas: o mouse e o aviso da Steam apareceram no último segundo, e o Khazan não encerrou.

1. **Jogo que demora a sair (muda o limite do item 2.2 da Decisão):** aos 15 s, se o jogo ainda tem janela, para como
   antes (ele pode estar perguntando algo). Se a janela já sumiu, não há o que perguntar: espera até 45 s ao todo. O
   Khazan esconde a janela na hora e sai cerca de 30 s depois (`app.log` de 18, 20 e 21/12). Nada é forçado. O limite da
   cortina passa de 60 para 80 s.
2. **Mouse:** os ponteiros voltam quando a sessão é desfeita, cerca de 1 s antes de o aparelho parar de receber a tela.
   Adiar isso seguraria a volta do PC (P2). Em vez disso, a cortina de saída recebe o mouse e não tem ponteiro próprio;
   continua sem pegar o foco. Provado neste PC com a janela real, inclusive depois de o Windows recarregar os ponteiros.
3. **Avisos por cima:** a cortina de saída volta ao topo a cada 100 ms, só enquanto está na tela. Um aviso pode piscar
   por até esse tempo.
4. **Sair pelo menu do Playnite** (`CurtainKind.PlayniteLeft`): a janela do Playnite some cerca de 5 s antes do fim
   (13:22:18.558 e 13:22:23.779). O app ouve essa janela sumir, sem consulta periódica, e mostra a mesma cortina. Só com
   o porteiro rodando, sem jogo aberto e com `overlay.endSession` ligado. Se um Playnite voltar à frente (reinício dele),
   a cortina sai; limite de 30 s, com aviso. O porteiro não é avisado: o app não sabe se foi saída ou troca de modo.

### Adendo CE1 (o jogo que não termina, 2026-12-24, aceito pelo autor: opção A)

Muda o item 3 da Decisão ("nada é encerrado à força") e o fim do item 1 do I43c, pela regra do ADR 0016, adendo 14:

1. **Sem janela há 45 s:** o app encerra o jogo e segue para o Playnite. Antes, parava com "o jogo ainda está aberto". Vale também
   para o jogo que já estava sem janela quando a pessoa escolheu "Encerrar sessão".
2. **Com janela aos 15 s:** a cortina oferece "Ver o jogo" (a sessão continua, como antes) ou "Encerrar agora" (encerra o jogo e
   segue). Nunca encerra sozinho.
3. **O limite da cortina** acompanha a conta nova: depois da pergunta, o resto do caminho tem os 90 s inteiros de novo. O texto da
   pergunta do overlay deixa de dizer que nada é forçado; o novo vale com o interruptor ligado ou desligado.
4. **O Playnite** continua só recebendo o pedido; nunca é encerrado à força.
5. **Resposta (CE1c):** "Ver o jogo" mostra o jogo, sem cartão, porque foi a pessoa que escolheu. Sem resposta em 45 s, a cortina sai e o
   cartão "o jogo ainda está aberto" aparece, como antes. Perfil sem cortina: para aos 15 s com esse cartão, como antes.
6. **Jogo de administrador com janela:** "Encerrar agora" usa a operação `kill` da tarefa agendada, que já existe (ADR 0017); nada novo
   roda elevado.

### Adendo CE3 (o que segura a transmissão, 2026-12-24, aceito pelo autor: opção A)

**Problema (D-ENCERRAR-NAO-TERMINA, 2026-12-23):** Playnite fechado e porteiro fora às 08:48:51, mas a transmissão só acabou às 08:49:28, quando
a pessoa desconectou. Quem segurou foi a Battle.net, aberta pelo Playnite: o Sunshine só encerra quando não resta ninguém no grupo de programas
que ele abriu (`wait-all`, ligado por padrão), sem limite de tempo. De 15 a 24/12, 1 de 12 "Encerrar sessão" ficou assim; as outras acabaram em
até 0,2 s.

**Decisão:**
1. **Só conta quem nasceu nesta transmissão.** O porteiro lista o grupo (ADR 0062, adendo 13). O que já estava aberto antes fica fora (P2).
2. **O app pede para cada um fechar,** como clicar no X, e espera até 15 s.
3. **Quem não fechou em 15 s:** loja conhecida (`KnownLaunchers`) é encerrada; outro programa sem janela à vista, também. Outro programa com
   janela, ou protegido pela pessoa: a cortina pergunta, "Encerrar agora" ou "Ver a tela". Enquanto houver pergunta, ninguém é encerrado.
4. **Só o próprio programa é encerrado,** nunca os que ele abriu: cada um está na lista e é julgado sozinho.
5. **Programa de administrador ou do Windows:** o app não toca nele e não pede UAC (P4). Vale o item 6.
6. **A cortina só diz que acabou quando acabou.** Se a transmissão seguir por mais 15 s, ela avisa e mostra "Ver a tela" no B.
7. **Sair pelo menu do Playnite** segue a mesma regra, menos com jogo aberto: aí nada é fechado e a transmissão segue com o jogo.
8. **Interruptor** `closeGame.endLeftovers`, desligado na primeira preview. **Log:** os nomes de quem segurou, sem caminhos (P11).

**Risco aceito:** encerrar a loja pode parar no meio um download ou o envio de um jogo salvo para a nuvem, que continua quando ela abrir de novo. O
"Sair do Jogo" do Moonlight já faz isso: o Sunshine espera 5 s e encerra o grupo inteiro.

**Descartadas:** desligar o `wait-all` (se o Playnite cair com um jogo aberto, o Sunshine encerraria o jogo em 5 s, e cada pessoa teria de mudar a opção);
abrir o Playnite fora do grupo (o "Sair do Jogo" deixaria de fechá-lo); achar a loja por quem a abriu (o programa que abriu a Battle.net já tinha
saído); perguntar sempre, até para loja (sem ninguém olhando, a transmissão continuaria aberta).

**PRs:** CE3a (itens 1, 2, 4, 5, 8 e o encerrar do item 3; quando só a pessoa pode decidir, o app para e o log diz); CE3b (a pergunta e o item 6);
CE3c (item 7 e o caso no teste do tablet).

**Detalhes (CE3b):**
- **30 s para responder,** como no CE1. Sem resposta, ninguém é encerrado: a cortina continua e cai no item 6. O porteiro só é liberado depois da
  resposta, porque só ele sabe quem ainda está aberto; a conta toda cabe nos 120 s que ele espera.
- **"Encerrar agora"** encerra o que a pergunta citou, inclusive o protegido, e depois a loja e o que não tem janela. O app pergunta uma vez só: programa
  com janela que apareça depois da resposta fica aberto.
- **A pergunta acompanha quem falta:** o programa que fecha sozinho sai dela, sem dar mais tempo; sem nenhum, ela some. O que esconde a janela no meio
  continua nela, porque pode estar salvando.
- **"Ver a tela"** tira a cortina, traz o programa à frente e mostra o mouse. A transmissão acaba sozinha quando ele fechar.
- **O aviso "A transmissão não terminou"** diz o que falta fechar, quando o app sabe, e manda sair pelo Moonlight. Sem ninguém olhando, a cortina sai no
  limite dela, com o cartão de sempre.
- **O limite de 90 s** passa a valer para cada etapa, e não para todas juntas.
- **Sem cortina na tela** (perfil sem ela, ou uma pergunta do Windows que a tirou), o app não pergunta nem avisa: o que está aberto já está à vista.

**Detalhes (CE3c, item 7):**
- **Quem percebe é o porteiro** (ADR 0062, adendo 13, detalhes da CE3c): o app não sabe se a pessoa saiu ou trocou de modo.
- **"Com jogo aberto"** é qualquer um destes: o Playnite ainda diz que um jogo roda, mesmo sem janela; o app ainda vê a janela do jogo (há jogo da loja Xbox
  que o Playnite dá como fechado); ou o arquivo do Playnite leva a um programa vivo, mesmo protegido ou aberto antes. Na dúvida, nada é fechado.
- **Também não fecha nada** se um Playnite abriu de novo ou se não há transmissão. O log diz o motivo.
- **A cortina é a mesma:** a de quem saiu pelo Playnite passa a ser a de "Encerrar sessão", com o mesmo desenho, os 90 s inteiros, a pergunta e o aviso.

## Alternativas consideradas

- **API do Sunshine para encerrar.** Serviria também ao Desktop, mas exige guardar a senha do Sunshine (P11; já
  descartada no ADR 0062).
- **Encerrar o porteiro ou o Sunshine.** Descartada: o Playnite e o jogo seriam cortados sem aviso, ou o serviço cairia
  para todos (P5).
- **Forçar o jogo que não fecha.** Descartada pelo autor (opção A de 2026-12-21): pode perder o progresso. "Fechar o
  jogo", escolhido de novo, continua sendo o caminho para isso.
- **Capa do jogo na cortina de saída (I43b).** Descartada pelo autor: o cartão do aparelho fecha a sessão como ela abriu e
  serve também sem jogo.
- **Esconder a linha quando não há porteiro.** O Início fica mais curto, mas a pessoa não descobre por que a linha some.

## Consequências

- Sair fica igual em todos os aparelhos, sem senha e sem permissão nova.
- O fim leva alguns segundos (jogo, registro e Playnite), com o Playnite ou a área de trabalho à vista por instantes. A
  I43b cobre isso com a cortina.
- Se o Playnite mudar o `--shutdown`, a linha para no aviso e a transmissão segue.
- O protótipo não tem esta linha: os textos e os prints passam pela aprovação do autor no PR.
