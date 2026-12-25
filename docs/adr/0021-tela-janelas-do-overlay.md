# 0021. Tela Janelas do overlay: trazer à frente, fechar e finalizar

- Status: aceita (2026-11-29)
- Data: 2026-11-29
- Complementa: 0015 (overlay; "Janelas: X fecha, Y finaliza"), 0016 (fechar o jogo e a lista de proteção), 0017
  (jogos de administrador pela tarefa agendada) e 0019 (pausar o jogo)

## Contexto

A entrada **Janelas** está no overlay desde a `preview.7`, apagada ("em breve"). O protótipo aprovado (ADR 0015) já
fixou os botões: **A** traz a janela à frente, **X** fecha, **Y** finaliza. O ADR 0015 deixou para um ADR próprio, em
Opus · alto, a lista de janelas e processos, reaproveitando a proteção do ADR 0016.

O combo de fechar o jogo resolve o caso comum (o jogo da frente), mas não ajuda quando:

- a janela certa está atrás (um jogo que perdeu o foco, o launcher escondido, um aviso do Windows);
- há mais de um programa aberto pelo launcher (o combo recusa quando há dois candidatos);
- um programa travou fora da frente, ou abriu uma janela que tampa o jogo (um navegador, um instalador).

Respostas do autor (2026-11-29):

1. A lista mostra **todas as janelas de programa, como o Alt+Tab**. As protegidas aparecem marcadas.
2. O **X (fechar com educação)** vale para **quase todas**: menos Windows, Sunshine, este app e o launcher. Programas
   abertos antes da transmissão também podem ser fechados assim.
3. **X e Y pedem confirmação** (A Confirmar, B Cancelar). O A age direto.
4. O combo de fábrica do overlay fica **L3 + R3** (agora que dá para mudar por perfil, não incomoda mais); sai do
   roadmap o "combo de fábrica novo".

## Decisão

### 1. A lista

- **Quais janelas:** as de primeiro nível que o Alt+Tab mostraria. Visível, com título, sem dono (`GW_OWNER`), sem
  `WS_EX_TOOLWINDOW`, não escondida pelo DWM (`DWMWA_CLOAKED`, que esconde apps de outras áreas de trabalho e apps da
  loja suspensos). Minimizadas entram, marcadas. O próprio overlay e as janelas deste app ficam de fora.
- **Ordem:** a da pilha de janelas do Windows (a da frente primeiro), que é a ordem que a pessoa vê. Por isso o jogo
  costuma ser a primeira linha.
- **Cada linha:** o título (cortado se for longo), o nome do processo e etiquetas: **administrador**, **minimizada**,
  **launcher**, **protegido** (lista fixa ou a lista do usuário), **aberto antes da transmissão**. Uma linha cujo
  processo não pôde ser identificado aparece como "programa desconhecido" e só aceita **A**.
- **Atualização:** ao abrir a tela, depois de cada ação e a cada 2 s com a tela aberta. A seleção fica na mesma janela
  (pelo identificador da janela) se ela ainda existir; senão, na linha do mesmo lugar.
- **Vários programas iguais:** cada janela é uma linha; duas janelas do mesmo processo são duas linhas. A confirmação
  do Y diz que todas as janelas daquele programa fecham.

### 2. O que cada botão pode fazer (regras na Application, puras e testadas)

| Botão | Ação | Vale para | Fica de fora |
|---|---|---|---|
| **A** | Trazer à frente: o overlay fecha e o foco vai para **essa** janela (restaurando se minimizada), não para a que estava antes | Todas as janelas da lista | Nenhuma |
| **X** | Fechar: pede para a janela fechar, como clicar no X dela (`WM_CLOSE`). O programa pode perguntar se quer salvar | Todas, inclusive as abertas antes da transmissão e as da lista de protegidos do usuário | Lista fixa (Windows, Sunshine, este app, `ApplicationFrameHost`) e o **launcher** (fechar o launcher pode encerrar a transmissão no Sunshine) |
| **Y** | Finalizar: encerra o processo (com os filhos, como o "finalizar" do combo de fechar o jogo, sem tocar em filho protegido) | Só o que passaria na proteção do combo de fechar o jogo (ADR 0016): aberto **durante** a transmissão, fora do launcher, da lista do usuário e da lista fixa | Todo o resto, com o motivo na tela |

- **Confirmação** para X e Y, com o nome do programa e o que vai acontecer ("Fechar 'chrome'? O programa pode pedir
  para salvar." / "Finalizar 'game.exe'? Fecha todas as janelas dele e o que não foi salvo se perde."). Só **A
  Confirmar** e **B Cancelar**, como manda o ADR 0015.
- **As regras são conferidas de novo na hora de agir**, não só ao desenhar a lista: o processo é identificado de novo
  pelo PID e pelo horário de início (o Windows reaproveita PIDs), e as configurações em uso são lidas naquele
  instante. Se algo mudou, a ação é recusada e a lista é atualizada.
- **Botão que não vale** naquela linha aparece apagado no rodapé e, se apertado, a tela diz por quê ("o launcher não
  é fechado por aqui", "aberto antes da transmissão: só fechar").

### 3. Programas de administrador

- O app não consegue mandar `WM_CLOSE` nem encerrar um programa de administrador. Para **X** e **Y** usa a tarefa
  agendada do ADR 0017 (`close` e `kill`), quando a permissão existe.
- A tarefa confere tudo sozinha (ADR 0017, seção 3), inclusive **"foi aberto pelo Sunshine"**. Então um programa de
  administrador aberto **fora** da transmissão não é fechado por aqui, nem com X: a tela diz "programa de
  administrador aberto fora da transmissão: feche no PC". É o lado seguro, e não muda nada no auxiliar elevado.
- Sem a permissão, X e Y ficam apagados nessas linhas, com "permita na tela Geral".
- **A** funciona normalmente (trazer à frente não depende de permissão).

### 4. Pausa, foco e launcher

- Com a **pausa do jogo** ligada (ADR 0019), antes de X ou Y o jogo pausado volta a rodar: um processo congelado não
  responde ao pedido de fechar. O overlay continua aberto.
- **A** fecha o overlay pelo caminho de sempre (espera soltar os botões, despausa, devolve o foco), só que o foco vai
  para a janela escolhida.
- Depois de fechar ou finalizar, o overlay **continua aberto** na tela Janelas, com a lista atualizada. Não há volta
  automática ao launcher: quem quiser, traz o launcher à frente com A. (O combo de fechar o jogo continua voltando ao
  launcher como hoje.)

### 5. Log e privacidade

- Cada ação vai para o `app.log` com o **nome do processo** e o resultado, **nunca o título da janela**: títulos podem
  ter nome de documento, página aberta ou conta. O relatório de diagnóstico não muda.

### 6. PRs

| PR | O que entra | Nível |
|---|---|---|
| K1 | Application: o modelo da lista (`DesktopWindow`), a interface que lista as janelas, a política por botão (pura), a máquina de estados da tela (seleção, confirmação, atualização mantendo a seleção) e o serviço que age (reconfere, despausa, fecha, finaliza, tarefa agendada), com testes com falsos | Opus · alto |
| K2 | Infrastructure (listar as janelas como o Alt+Tab, trazer uma janela à frente) e a tela no overlay: ligar ao navegador e à janela, textos em pt-BR e en, README, guia do preview e roteiro de teste | Sonnet · médio |

### 7. Adendo (2026-11-29, teste da `preview.16`)

O teste no PC achou dois problemas, e o autor decidiu como resolver:

1. **A pausa se perdia.** O A fechava o overlay pelo caminho de sempre, que despausa o jogo. Com o navegador na frente,
   o jogo (que lê o controle em segundo plano) voltava a receber os botões. **Decisão:** ao trazer à frente **outra**
   janela, o jogo **continua pausado**. Ele volta a rodar quando a janela dele volta à frente (pelo A na tela Janelas,
   Alt+Tab ou o mouse no PC; o app olha uma vez por segundo com o overlay fechado), depois de 10 min de pausa (o limite
   do ADR 0019), quando a transmissão acaba, quando o app fecha ou pelo combo de fechar o jogo. Abrir o overlay de
   novo nesse meio tempo não pausa outra coisa: o jogo já está pausado. O A **no próprio jogo** espera soltar os
   botões, despausa e só então pede o foco.
2. **A janela não vinha à frente com o JR2** (administrador, tela cheia sem bordas). O app pedia o foco depois de
   fechar o overlay, já em segundo plano, e o Windows recusava; com o JR2 o overlay nem chegou a pegar o foco.
   **Decisão:** o foco é pedido **com o overlay ainda aberto** (o programa da frente pode passar o foco adiante). Se o
   Windows recusar, o overlay fica aberto e avisa "use Alt+Tab no PC". Usar o auxiliar elevado para trocar a janela
   foi descartado (mexeria nas regras do ADR 0017). A leitura de "quem está na frente" também espera até 300 ms antes
   de dizer que não deu: no teste, o log dizia "não trouxe" e a janela vinha logo depois.

Também muda a seção 4: antes de X ou Y, só o **próprio jogo pausado** volta a rodar. Fechar ou finalizar outra janela
mantém o jogo pausado.

### 8. Adendo (2026-12-11, E19c, decisão A do autor)

A aba Início do overlay (E19b) ganha **"Voltar ao Playnite"**, que segue a regra do adendo 7 para "outra janela":
- Sem pergunta (não fecha nada). Espera soltar o A, **descongela só o Playnite** (congelado junto com o jogo pelo
  ADR 0030; o `paused.json` perde o Playnite só depois que ele volta a rodar) e traz a janela dele à frente com o
  overlay ainda aberto. O **jogo continua congelado** até voltar à frente, 10 min, o fim da transmissão ou o app fechar.
- O Playnite é achado pelos nomes da lista do launcher (Ajustes). Sem janela dele aberta, o overlay fica aberto e avisa.
- Se o Windows recusar o foco, vale o caminho do adendo 7 (overlay aberto e aviso); o Playnite fica descongelado.
- Atrás do interruptor `overlay.backToPlaynite` (desligado na primeira preview).
- "Fechar o jogo" pelo overlay é o E19c-2 e terá adendo próprio no ADR 0016. A decisão A também vale para ele: funciona
  mesmo com o combo de fechar desligado em Geral, com confirmação no overlay e as mesmas proteções.

### 9. Adendo (2026-12-25, aceito pelo autor: opção A, CE4): o Y também encerra programa aberto antes da transmissão

**Problema.** Um programa que já estava aberto antes e travou (um navegador na frente do jogo, por exemplo) não obedece ao X, e o Y era recusado
("aberto antes da transmissão: dá para fechar (X), não finalizar"). Pelo controle, não havia saída. Decisão do autor de 2026-12-23: a pessoa
pode encerrá-los; a regra abaixo foi aceita em 2026-12-25.

**Decisão.** Muda a linha do **Y** da seção 2 e a alternativa "Y com as mesmas regras do X", só nesta tela e só durante a transmissão:
1. **Y vale também para programa aberto antes**, depois de uma **pergunta própria**: ele já estava aberto antes, o que não foi salvo se perde, o app
   não o abre de novo depois, e o X é o caminho para ele poder salvar. A confirma, B cancela.
2. **Só ele é encerrado, nunca o que ele abriu.** Uma loja que já estava aberta pode ter aberto o jogo de agora. (Programa aberto na transmissão
   continua como antes: encerra junto o que ele abriu.)
3. **Continuam recusados:** a lista fixa (Windows, Sunshine, este app), o launcher e os protegidos da pessoa.
4. **Administrador aberto antes:** recusado no app, com "feche no PC", sem chamar a tarefa elevada. Nada muda no auxiliar (ADR 0017, seção 3; P4).
5. **Programa do Windows** (arquivo dentro da pasta do Windows): só X. Antes quem o segurava era a regra "aberto antes"; a lista fixa não
   cita todos. Se a pasta não puder ser lida, também só X.
6. **Quem abriu o Sunshine, o Playnite ou este app** (uma janela de comando, por exemplo): recusado, com o motivo. Fechá-la derrubaria o que roda
   dentro dela. Isso só é visto na hora de agir, depois da pergunta, para não procurar os filhos de cada programa a cada 2 s (P13).
7. **Nada automático usa esta permissão:** combo, "Fechar o jogo", "Encerrar sessão", CE1 e CE3 seguem sem tocar no que já estava aberto (ADR 0016,
   adendo 15). Tudo é conferido de novo na hora de agir, como na seção 2.
8. **Interruptor** `overlay.endOpenedBefore`, desligado na primeira preview. O log diz "open before the stream", só com o nome do programa (P11).

**Risco aceito.** O programa encerrado não volta no fim da transmissão, como já acontece com o X (P2: é a pessoa quem escolhe, pelo nome, e a
pergunta avisa). O que ele tinha aberto sem janela pode ficar rodando.

**Descartado:** liberar o Y só depois de um X que não fechou em 10 s (opção B). Protege mais contra engano, mas põe um passo e uma espera no caso que
importa, o do programa travado.

**Prova no PC (2026-12-25).** Serviço e leitura reais do Windows contra programas de teste: o travado ignorou o X, o Y o encerrou e o programa que ele
tinha aberto continuou; os itens 5 e 6 recusaram. Ler a lista com 2 janelas abertas custa 0,5 ms, e só com a aba aberta.

**PR:** CE4 (#630). Falta no aparelho.

**Correção (D-JANELAS-COPIA-TRAVADA, 2026-12-25):** o Windows põe uma cópia ("não está respondendo") por cima da janela travada que a pessoa
tenta usar. A cópia é do gerenciador de janelas (`dwm`, classe `Ghost`), aparecia como segunda linha, marcada como administrador, e não aceitava
nada. Ela fica fora da lista; a linha do programa continua e aceita X e Y.

## Alternativas consideradas

- **Listar só os programas da transmissão:** lista menor, mas não dá para trazer à frente um navegador ou um aviso
  aberto antes, que é justamente o que tampa o jogo. O autor escolheu a lista completa.
- **X só com as regras do combo:** seguro, mas impede fechar com educação um programa aberto antes (um navegador, um
  chat), que a pessoa fecharia no PC com um clique no X. O `WM_CLOSE` deixa o programa decidir (perguntar se salva).
  O launcher continua de fora porque fechá-lo pode encerrar a transmissão.
- **Y com as mesmas regras do X:** finalizar um programa aberto antes da transmissão perde trabalho sem pergunta; fica
  com as regras do ADR 0016.
- **Sem confirmação no X:** o programa já pode perguntar se salva, mas muitos fecham na hora; um aperto errado no
  controle não pode fechar o que a pessoa não queria.
- **Pedir ao auxiliar elevado para fechar programas de administrador abertos fora da transmissão:** exigiria afrouxar
  a regra "foi aberto pelo Sunshine" do ADR 0017, que é o que impede outro programa do usuário de usar a tarefa para
  fechar qualquer coisa elevada. Não vale o risco.

## Consequências

- A entrada Janelas deixa de ser "em breve"; o overlay fica com o que o protótipo mostrava.
- O app passa a listar as janelas de todo o desktop quando a tela abre e a cada 2 s com ela aberta. Fora dessa tela
  nada muda.
- Títulos de janela aparecem na tela da transmissão (o que já acontece no Alt+Tab), mas não vão para o log.
- Um programa de administrador aberto fora da transmissão aparece na lista, mas só aceita A.
- Programas da loja (UWP) aparecem com o processo `ApplicationFrameHost` em muitos casos e, por isso, só aceitam A.
