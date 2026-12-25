# 0016. Fechar o jogo pelo controle sem atingir outro programa

- Status: aceita (2026-12-04, pelo autor)
- Data: 2026-11-27 (revista no mesmo dia, depois do primeiro teste no PC: jogo do launcher em foco)

## Contexto

Hoje o autor usa um script do AutoHotkey: segurar um combo no controle fecha o jogo e ele volta ao Playnite.
Ele pediu que o app faça isso, com estas condições (respostas de 2026-11-24, ADR 0015):

- combo padrão **Select (Back) + Y segurando 5 s**, configurável;
- o comando **não pode passar para outro programa**: depois que o jogo fecha, o Playnite vem para a frente e não
  pode ser fechado também porque o botão continuava apertado ou foi apertado de novo;
- **há jogos sem menu "Sair"**, então pedir com educação nem sempre basta;
- ele aceita uma solução melhor que o AutoHotkey.

Fatos que pesam:

- Fechar o processo errado pode perder progresso, derrubar a transmissão (Sunshine) ou o próprio app (risco R9 do
  plano técnico).
- O app roda **sem privilégio de administrador** (ADR 0008 e 0012). O Windows não deixa um programa comum mandar
  mensagens para a janela de um programa elevado nem encerrá-lo. Um jogo aberto por um launcher elevado também
  fica elevado. Na configuração do autor, o Playnite está marcado como "executar como administrador" no Sunshine
  (risco R10), então os jogos que ele abre provavelmente estão elevados.
- Pedir para fechar a janela (`WM_CLOSE`) é o mesmo que clicar no X: o jogo pode salvar, perguntar "tem certeza?"
  ou ignorar. Encerrar o processo é imediato, mas não salva nada.
- O detector do ADR 0015 dispara **uma vez** por aperto e só se rearma quando todos os botões do combo são soltos.

## Decisão

### 1. Quem é o alvo: a janela em foco no instante do disparo, e só se passar nas proteções

Quando o combo dispara, o app olha a janela em primeiro plano, descobre o processo dela e guarda a identidade
(PID **e** horário de início, como no ADR 0008). Daí em diante só esse processo pode ser fechado; o app **nunca**
lê o foco de novo para decidir o que fechar na mesma rodada.

O app **recusa** (não faz nada, escreve o motivo no `app.log`) quando o processo em foco:

1. está na lista fixa de nomes proibidos (`LauncherSettings.ForbiddenNames`: Sunshine, este app, `explorer`,
   `dwm` e outros do Windows), ampliada com `ApplicationFrameHost` (janela de apps da loja, que hospeda vários);
2. está na **lista do launcher** (`launcher.processNames`, por exemplo o Playnite): o launcher nunca é alvo;
3. está na lista de protegidos do usuário (`controller.closeGame.protectedNames`, começa vazia, mesmo formato e
   validação da lista do launcher);
4. **começou antes da sessão** (com 1 s de folga): navegador, Discord, Steam e tudo que já estava aberto ficam a
   salvo; só o que abriu durante a transmissão pode ser fechado;
5. não pode ser inspecionado (o Windows nega o acesso): o app não adivinha.

**Quando o launcher está em foco** (regra 2), o launcher continua intocável, mas o app procura o jogo que ele
abriu: um processo **descendente do launcher** (filho, neto...) com **janela visível**, que **começou durante a
sessão** e que não cai em nenhuma das proteções acima. Se houver **exatamente um**, ele vira o alvo, com a mesma
identidade guardada (PID e horário de início) e os mesmos passos abaixo. Com nenhum, o app não faz nada; com mais de
um, também não adivinha e escreve no log os nomes que viu. Se o filho com janela não puder ser inspecionado
(administrador), o app dá o aviso da seção 6.

Motivo (teste no PC do autor, 2026-11-27): com o Playnite em tela cheia, o jogo aparecia na tela, mas o Windows
dizia que a janela em foco era a do Playnite, e o combo não fazia nada. Jogos abertos por outro launcher a partir
do Playnite (Steam, EA) não são filhos dele; esse caso fica para depois, se aparecer.

A regra 2 é a que resolve o caso do Playnite. Se a lista do launcher estiver vazia, a tela avisa ao ligar a
função: "Sem o nome do launcher, o combo pode fechá-lo se ele estiver em foco."

### 2. Como fecha: primeiro pede, depois encerra com confirmação pelo próprio controle

1. **Pedir:** manda `WM_CLOSE` para a janela em foco (como clicar no X) e espera até o teto
   (`controller.closeGame.politeTimeoutMs`, padrão 5000 ms, de 1000 a 30000). Se o jogo abrir um "tem certeza?",
   o jogador responde com o controle, como faria normalmente.
2. **Se ainda estiver aberto**, o app não encerra sozinho: fica uma **confirmação pendente** por 15 s. **Segurar o
   combo de novo** nesse tempo encerra **o mesmo processo** (mesma identidade guardada no passo anterior), com os
   filhos dele. É o caso dos jogos sem menu "Sair". Passados os 15 s sem confirmação, a pendência some e o app
   registra no log.
3. Antes de encerrar a árvore, o app confere os filhos: se algum filho estiver em uma lista de proteção, encerra
   só o processo do jogo e avisa.
4. Opção para quem quer o comportamento do AutoHotkey: **"Encerrar sem pedir confirmação"**
   (`controller.closeGame.forceWithoutConfirm`, **desligada** de fábrica). Ligada, o passo 2 encerra direto
   quando o teto acaba.

Assim, uma segunda segurada **nunca** escolhe um alvo novo: ou confirma o encerramento do mesmo jogo, ou não faz
nada.

### 3. Não vazar para o próximo programa: pausa depois de cada rodada

- O detector já exige soltar todos os botões antes de disparar de novo (ADR 0015).
- Depois que o alvo fecha (por pedido ou encerrado) ou a rodada termina, o combo de fechar fica **ignorado por
  5 s** (`cooldownMs`, fixo na v1). O que aparecer em foco nesse tempo, quase sempre o Playnite, não pode ser
  atingido nem por uma segunda segurada rápida.
- Somando as camadas, o Playnite fica protegido três vezes: pela lista do launcher, pela pausa e pela exigência de
  soltar os botões.

### 3b. Aviso na tela enquanto o combo é segurado

- Enquanto Select + Y está apertado, um aviso no **canto superior direito** (visual do overlay) mostra o nome do
  programa que está na frente e uma barra até o tempo de segurar. Só aparece depois de **0,5 s** segurando, para um
  aperto rápido no jogo não piscar nada. Soltar antes mostra "Cancelado" por 1,5 s; ao completar, "Fechando..." até a
  rodada terminar e depois o resultado por 4 s (fechou, não fechou e pede nova segurada, protegido, sem permissão de
  administrador, não sei qual é o jogo). Resultados sem o que dizer (desligado, sem transmissão, rodada em andamento,
  esfriando, sem janela) só vão para o log.
- A janela **não pega o foco** (`ShowActivated="False"` e `WM_MOUSEACTIVATE` responde "não ativar") e ignora o mouse
  (`WM_NCHITTEST` responde "transparente"). Ela só existe enquanto há algo na tela; sem nada, não há janela nem
  temporizador.
- As regras do que mostrar ficam em `CloseGameAlertModel` (Application, testado sem janela); a janela só desenha.
- Limite aceito: o nome mostrado é o do programa que estava na frente quando a segurada começou. Se for um programa
  protegido (o launcher, por exemplo), o aviso diz "Fechando <nome>" durante a segurada e, no fim, "<nome> é
  protegido": nada é fechado.

### 4. Voltar ao launcher (o que o AutoHotkey não garantia)

Quando o jogo some e há um launcher da lista aberto, o app **tenta pôr a janela do launcher em primeiro plano**.
O Windows pode recusar a troca de foco para um programa em segundo plano; se recusar, o app registra e segue (o
Windows normalmente já mostra a próxima janela). Opção "Voltar ao launcher depois de fechar", ligada de fábrica.

### 5. Ligar e desligar

- A função vem **desligada** de fábrica: fechar programa é destrutivo, e quem baixa o app não deve ter isso
  ligado sem saber. O autor liga com uma caixa na tela Geral ("Fechar o jogo segurando Select + Y por 5 s").
- Só funciona **durante a transmissão**, como todo o controle na v1.

### 6. Administrador: limite aceito e explicado

O app continua sem elevação. Quando o jogo está elevado, o pedido e o encerramento falham por acesso negado; o
app registra um **aviso claro** no `app.log` e na tela Log: "O jogo roda como administrador; o app não consegue
fechá-lo. No Sunshine, desmarque 'Executar como administrador' no app do launcher." O guia (`preview-como-usar.md`)
e o README ganham essa orientação. Um ajudante elevado (tarefa agendada com privilégio máximo) fica fora da v1 e,
se vier, terá ADR e revisão de segurança próprios. **Atualização (2026-11-27):** o teste no PC mostrou jogos que exigem
administrador de verdade; o ajudante está proposto no ADR 0017.

### 7. Onde fica cada parte

- **Domain:** o tipo das opções (`CloseGameSettings`) e a validação.
- **Application:** `CloseGameService`, a máquina "ocioso → pedindo → confirmação pendente → pausa", com as
  proteções em `CloseGameProtection`, testada com relógio, janelas e processos falsos. As operações de janela
  (janela em foco, pedir para fechar a janela, filhos do processo, encerrar só o processo, trazer à frente) ficam
  numa interface nova, `IGameWindowController`; esperar, encerrar a árvore e achar o launcher reaproveitam o
  `IProcessController` do ADR 0008, sem mudar a interface dele.
- **Infrastructure:** `GetForegroundWindow` e `GetWindowThreadProcessId` (CsWin32), `PostMessage(WM_CLOSE)`,
  encerramento pelo `WindowsProcessController` já existente (que confere PID e horário de novo antes de agir) e
  `SetForegroundWindow` para o launcher.

### 8. Adendo (2026-12-06, aceito pelo autor): a retomada mantém o início da transmissão (F-8)

**Problema (D-FECHAR-PROTEGIDO-RETOMADA):** com o perfil em "voltar ao desconectar", uma desconexão seguida de
`/resume` grava um snapshot novo, e o "início da sessão" da regra 4 passa a ser o da retomada. O jogo aberto na
primeira parte da **mesma** transmissão vira "aberto antes" e o combo recusa. `app.log` de 2026-12-06: 16:13:33
`session-end` (`disconnect`); 16:13:47 `session-start` (`resume`); 16:14:38, 16:14:45 e 16:14:54 o combo recusou o
jogo como `open before the stream began`; o jogo só fechou pelo overlay com Alt+F4. A pessoa fica presa no jogo (P1).

**Decisão:**
1. O snapshot ganha o campo opcional `streamStartedAt`: o início da transmissão inteira. Ausente (snapshots antigos)
   vale o `capturedAt`, como hoje. Não muda a versão do formato.
2. Ao encerrar por **desconexão** (`session-end`, motivo `disconnect`), o app guarda na memória o cliente e o início
   da transmissão (o `streamStartedAt` do snapshot, ou o `capturedAt`).
3. Ao começar por **retomada** (`session-start`, motivo `resume`) **do mesmo cliente**, o snapshot novo recebe esse
   início guardado. Qualquer outro começo (conexão nova, outro cliente, cancelamento antes, app reiniciado) usa o
   instante de agora, como hoje: na dúvida, protege mais.
4. As regras que usam o início da sessão (esta regra 4, a pausa do ADR 0019 e as janelas do ADR 0021) passam a ler
   `streamStartedAt ?? capturedAt`. A regra em si não muda.
5. Sem interruptor: corrige um defeito, só alcança a retomada do mesmo cliente e cai no comportamento de hoje em
   qualquer dúvida.

**Riscos:** um programa aberto pelo usuário **durante a desconexão** passa a contar como aberto na transmissão e pode
ser fechado pelo combo depois da retomada. Aceito: a confirmação e as outras proteções continuam valendo, e a janela da
desconexão é curta.

**PRs:** F-8 (este adendo, código com testes e roteiro `docs/testes/f8-retomada-fechar-jogo.md` no AP4).

### 9. Adendo (2026-12-09, aceito pelo autor): pedir para o jogo fechar no "Sair do Jogo" (M35)

**Problema (D-SAIR-JOGO-ABERTO):** no "Sair do Jogo" do Moonlight, o Sunshine encerra só os processos do app (o
Playnite). Um jogo que nasce fora dessa árvore (Steam, e provavelmente EA e outros) fica aberto no PC depois da
transmissão. Visto no AP4 em 2026-12-08: no S-ADB3 (`docs/plano/s-adb-resultado.md`) e no Q4, com o JR4
pela Steam. O João fechou o jogo à mão. A pessoa que sai pelo Moonlight espera que o jogo feche, como num console (P1).

**Decisão:**
1. **Interruptor `session.closeGameOnQuit`, desligado de fábrica** (PC3). Desligado, nada muda.
2. **Só no fim de verdade:** só age no `session-end` com motivo `cancel` (o "Sair do Jogo", ou o fim sem motivo, que
   vale `cancel`). Desconexão simples (`disconnect`, que ainda pode ter `/resume`), "Restaurar agora" do overlay e
   Sunshine encerrado (`sunshine-exited`) **não** fecham o jogo. **Depois do Voltar (F-11, 2026-12-09):** o Voltar do
   tablet já encerra a sessão por `disconnect` (o perfil reverte ao desconectar), então o "Sair do Jogo" chega sem
   sessão no disco. Nesse caso o app usa o início da transmissão que o `disconnect` guardou para o `/resume`
   (esquecido por qualquer início novo e por qualquer fim que não seja `disconnect`); sem ele, registra o motivo e não faz nada.
   **Iniciador sem janela (F-12, 2026-12-09):** quando o programa que o Playnite registrou não tem janela (o `jr4-launcher` do
   JR4 só inicia o `jr4-shipping`, dono da janela), o alvo vem da pasta de instalação e dos filhos
   desse programa, com a mesma regra de "exatamente um com janela"; vale também para a pausa (mesmo `PauseTargetResolver`).
3. **Quem é o alvo, decidido antes de reverter:** o alvo é escolhido no começo do `session-end`, antes de o módulo do
   launcher reverter. Pode ser que o Sunshine já tenha derrubado o Playnite. O app usa o mesmo caminho da pausa (ADR 0029, `PauseTargetResolver`):
   o PID que a extensão do Playnite gravou, ou então os programas com janela na pasta de instalação do jogo ou abertos
   por aquele PID. Precisa haver **exatamente um**. Com nenhum ou com vários, não faz nada e registra os nomes no log.
   Aqui o `playnite-game.json` passa a apontar o alvo também para fechar, o que a seção 2 do ADR 0022 só permitia mostrar (a pausa já abriu essa porta no ADR 0029).
   Ele só aponta: quem decide são as proteções do item 4.
4. **Proteções, todas as de hoje, sem a exceção da pausa:**
   - a lista fixa de proibidos, a lista do launcher, os protegidos do usuário e o anticheat (`AntiCheatProcesses`);
   - **começou durante a transmissão:** o processo do jogo começou depois de `streamStartedAt ?? capturedAt`
     (regra 4 da seção 1 e adendo da seção 8). Um jogo que já estava aberto antes da transmissão nunca é fechado aqui. A
     pausa abre essa exceção, mas fechar é mais grave. Isso também cobre o arquivo velho do F-9: um registro esquecido
     aponta para um processo de antes da transmissão, que é recusado;
   - **identidade conferida:** PID **e** horário de início guardados na escolha e conferidos de novo antes de agir.
5. **Só pedir, nunca encerrar:** o app manda `WM_CLOSE` à janela do jogo (como clicar no X) e espera até
   `controller.closeGame.politeTimeoutMs`. Se o jogo não fechar (abriu um "tem certeza?" que ninguém vai responder, ou
   ignorou o pedido), o app **não força**: registra `game still open after quit` com o nome e segue. Isso vale mesmo
   com `forceWithoutConfirm` ligado, porque ninguém está vendo a tela para confirmar e encerrar à força pode perder o
   progresso.
6. **Jogo de administrador:** usa o modo de pedido da tarefa elevada (ADR 0017), se ela estiver instalada. Sem ela, só
   o aviso no log da seção 6. Nunca abre UAC no fim da transmissão (P4).
7. **Sem segurar o Trigger (P3):** o pedido e a espera rodam no app, **depois** de responder ao Trigger e de reverter
   tela, HDR e FPS. O fim da transmissão não espera o jogo fechar.
8. **Log:** área `close-game`, com o motivo de cada recusa e o resultado (`closed`, `still open`, `no target`,
   `ambiguous`, `protected`). Nomes de processo podem ir ao log; caminhos passam pelo `LogRedactor` (P11).

**Riscos:**
- Um jogo que salva só no menu perde o que não foi salvo, como no X da janela. É o mesmo que a pessoa teria ao fechar
  pelo X; aceito, porque o pedido é o mesmo que o jogo recebe do Windows.
- Um jogo aberto à mão na pasta de outro jogo do Playnite, durante a transmissão, poderia virar alvo. Isso exige a mesma
  pasta e um candidato único, e o pedido é educado. Aceito.
- O "tem certeza?" pode ficar na tela do PC depois da transmissão. A pessoa vê na próxima vez; o log explica.

**Fora deste adendo:** encerrar à força no fim, fechar o launcher de terceiros (Steam continua aberta) e fechar jogos
abertos fora do Playnite.

**PRs:** M35 (este adendo e o código com testes, atrás do interruptor desligado; roteiro no AP4 com o fluxo S-ADB).

### 10. Adendo (2026-12-11, E19c-2, decisão A do autor): "Fechar o jogo" pelo overlay

O item **Fechar o jogo** da aba Início do overlay (E19b) passa a funcionar, atrás do interruptor `overlay.closeGame`
(desligado na primeira preview). Segue o adendo 7 do ADR 0021 e as regras deste ADR:

1. **Pergunta antes**, no overlay, como na aba Janelas: "Fechar o jogo?" com **A** (Fechar o jogo) e **B** (Cancelar).
   Nada acontece antes do A.
2. **Alvo:** o jogo que o Playnite aponta (o mesmo caminho do congelar, `PauseTargetResolver`), não a janela que está
   na frente. Com mais de um candidato, o app não adivinha e avisa.
3. **Ao confirmar:** espera soltar o A, deixa o jogo congelado voltar a rodar (programa congelado não responde ao
   pedido), fecha o overlay e **pede para o jogo fechar, como o X**. O pedido e a espera (teto `PoliteTimeoutMs`) rodam
   fora do overlay.
4. **Resultado:** o aviso do combo (tela 33) diz como foi: fechado, não fechou, protegido, não achei o jogo, sem
   transmissão ou ainda fechando o pedido anterior. Quando o jogo não fecha, o aviso manda **abrir o overlay e escolher
   Fechar o jogo de novo em até 15 s**; essa segunda escolha **encerra à força aquele mesmo processo** (nunca procura
   outro). `encerrar sem confirmar` (Geral) continua valendo, como no combo.
5. **Mesmas proteções do combo:** Windows, Sunshine, este app, o launcher, a lista do usuário e o que já estava aberto
   antes da transmissão nunca são fechados. Jogo de administrador só pela tarefa elevada e só se o usuário permitiu
   (ADR 0017); sem UAC novo.
6. **Funciona com o combo desligado** em Geral: a pergunta no overlay é a confirmação. A pausa de 5 s depois de uma
   rodada não vale aqui (o alvo não é a janela da frente, nada pode ser atingido por engano); depois da rodada, o combo
   fica em pausa normalmente.
7. **Programas congelados:** o app usa a mesma retomada do "fechar outra janela" (o jogo e o Playnite voltam a rodar);
   o Playnite fica livre para receber o jogo fechado.

**Onde fica:** `A/CloseGame/CloseGameService.Overlay.cs` (a rodada), `A/Overlay/OverlaySession.CloseGame.cs` (pergunta,
retomada, fechar o overlay e avisar), `A/CloseGame/CloseGameAlertModel.cs` (`RoundStartedFromOverlay`; resultados "não
achei", "sem transmissão" e "ocupado" só aparecem para rodadas do overlay).

**PRs:** E19c-2 (este adendo e o código com testes, atrás do interruptor desligado; teste no AP4 pelo fluxo S-ADB).

### 11. Adendo (2026-12-14, D-FECHAR-DEMORA-AVISO, decisão A do autor): jogo lento que fecha depois do aviso

PRAGMATA saiu uns 8 s depois do pedido, 3 s depois do "não fechou" (teto de 5 s); o aviso ficou errado e o Playnite
não voltou à frente. Agora, depois do "não fechou", o app **segue olhando o mesmo processo** pelo resto da janela de
confirmação (15 s). Se ele sair sozinho: a confirmação pendente é esquecida, começa a pausa da seção 3, o launcher
volta à frente (seção 4), o aviso troca para "fechado" por 4 s e o log ganha `closeGame#4012`. Uma segunda segurada
ou o fim da transmissão nesse meio-tempo ganham da espera (ela não faz nada). Vale para o combo e para o overlay. O
teto do pedido (`politeTimeoutMs`) não muda. Sem interruptor: corrige um aviso falso sem nova ação sobre o jogo.
Código: `CloseGameService.WatchLateExitAsync` e `CloseGameAlertModel.ClosedLate`, com testes.

### 12. Adendo (2026-12-22, aceito pelo autor, PV9): cartões do canto opacos e maiores

**Problema.** O cartão do canto superior direito (aviso de fechar o jogo, espera do controle e "Encerrar sessão") era 94%
opaco e a janela não desfoca o que está atrás: o relógio do Playnite aparecia fraco sob o texto (visto no AP4 em
2026-12-14). As letras de 14 e 12 px não se leem em tela pequena (pedido do autor), abaixo do mínimo de 18 px do Sunrise
DS para tela vista de longe. E o título não quebrava linha: nome de jogo comprido saía cortado.

**Decisão.** Um só cartão para todos esses avisos, no mesmo canto: fundo **100% opaco** (`Brush.Surface`), título de 20 px
(`FontSize.TV.Item`), frase de 18 px (`FontSize.TV.Body`), largura de 480 px (`Size.Alert`, antes 340), barra de 8 px
(`Size.AlertBar`), círculo da espera de 32 px (`Size.AlertRing`). O título e a linha dos botões quebram em vez de cortar.
O ícone de controle desconectado não muda. Sem interruptor: mudança só visual.

**Alternativas recusadas.** Descer o cartão para baixo do relógio (cada tema do Playnite põe o relógio em um lugar);
deixar como estava.

**Código.** `App/CloseGameAlertWindow*.cs`, com testes em `AlertCardTests`. O `tools/tablet_watch.ps1` olha uma área maior
do canto, para caber o cartão novo.

### 13. Adendo (2026-12-24, FL4, decisão técnica dentro do escopo): o jogo volta a rodar só depois que o overlay sai

**Problema (D-OVERLAY-FECHAR-TRAVA).** No item 3 do adendo 10, o jogo voltava a rodar antes de o overlay sair. Com ele
rodando e a cortina entrando no mesmo instante, a saída caía de cerca de 170 para 30 quadros por segundo (AP4, JR5).

**Decisão.** A ordem passa a ser: solta o A, **o overlay sai da tela**, o jogo volta a rodar, a cortina entra e o jogo
recebe o pedido de fechar. Vale também para "Encerrar sessão" (ADR 0068, item 2.1). Nada mais muda: a cortina continua
vindo antes do pedido (ADR 0034) e o jogo recebe o pedido já rodando.

**Riscos.** Fechar demora cerca de 0,6 s a mais. O jogo nunca fica preso por isso (P2): se a janela não sair em 2 s, ele
volta a rodar assim mesmo, com aviso no log; o fim da transmissão e o fechamento do app também o soltam, como antes.
Fechar só o overlay (B) não espera nada.

**Código.** `LeaveAsync` em `A/Overlay/OverlaySession.cs`, com testes em `OverlayLeavingTests`.

### 14. Adendo (2026-12-24, aceito pelo autor: opção A, CE1): o jogo que não termina

**Problema (D-FECHAR-SEM-JANELA, D-PLAYNITE-PRESO-EM-EXECUCAO).** Em 2026-12-23 um jogo recebeu o pedido de fechar às 08:37:22, ficou
sem janela e o processo só acabou perto de 08:40:11. "Fechar o jogo", escolhido de novo, respondeu que não havia janela para pedir
e não ofereceu forçar. O Playnite segue o processo: aberto de novo, o jogo se prendeu ao antigo.

**Decisão.** O app só encerra sozinho o jogo que a pessoa **mandou fechar** e que está **sem janela** há 45 s. No resto, pergunta:

| Situação | O que acontece |
|---|---|
| Pedido feito (combo, overlay, "Encerrar sessão") e a janela sumiu | Encerra sozinho 45 s depois de ela sumir, com aviso |
| Pedido feito e a janela continua (pode estar perguntando se salva) | Aos 15 s do pedido, a cortina oferece "Ver o jogo" ou "Encerrar agora". Sem resposta, sai aos 45 s e mostra o jogo. Nunca encerra sozinho |
| A pessoa saiu pelo menu do jogo e o processo ficou | Aos 45 s sem janela, a cortina oferece "Encerrar agora" ou "Deixar aberto" |
| "Sair do Jogo" no Moonlight | Vale como pedido, mas ninguém pode responder: sem janela, encerra aos 45 s; com janela, fica aberto, como antes |

1. **"Ter janela"** é ter uma janela que a pessoa pode ver, minimizada ou não (`HasShownWindow`). Estar na frente não serve: às
   08:38:18 o jogo preso era o programa da frente e não tinha janela principal visível.
2. **A conta é da janela que sumiu**, não do pedido: quem respondesse "salvar?" aos 40 s teria o jogo encerrado 5 s depois. A janela
   voltou: a conta zera. Só vale o que o app acompanhou depois do pedido: se ela
   já tinha sumido antes, pode ter voltado sem ninguém ver, e a conta começa na primeira leitura que não a encontra.
3. **Conferir de novo na hora:** mesmo processo (PID e hora de início), as proteções de sempre e nenhuma janela visível nele **nem**
   em outro programa do mesmo jogo. Um filho com janela (relatório de erro, navegador) não é encerrado junto.
4. **O mesmo jogo aberto de novo não cancela a conta:** ela é do processo antigo.
5. **Desconexão simples não é pedido** e não começa conta; a de um pedido anterior continua.
6. **Continuam iguais:** a segunda escolha em até 15 s (seção 2 e adendo 10) e "encerrar sem confirmar", que é escolha de quem ligou.
   Perfil sem cortina: o cartão do canto faz a vez da pergunta para quem mandou fechar; quem saiu pelo menu do jogo, ver o item 15.
7. **Substitui** o "só pedir, nunca encerrar" do adendo 9 (item 5) só para o jogo que já não tem janela.
8. **Jogo de administrador sem janela fica de fora:** ver a nota no ADR 0017, seção 3.
9. **P3 e P13:** no "Sair do Jogo", tudo roda depois de responder ao Trigger. Nenhuma leitura periódica com o jogo aberto, só
   enquanto ele sai.
10. **Interruptor** desligado na primeira preview. O log leva o motivo e as janelas do processo, sem títulos (P11).
11. **A pergunta (CE1b)** usa o aviso da tela 38, no rodapé da cortina: **A** "Encerrar agora", **B** "Ver o jogo". O jogo também lê o
    controle atrás da cortina; por isso B, que numa tela de jogo costuma ser "voltar", é o lado que não perde nada, e ganha se os dois
    vierem juntos. No primeiro segundo nenhum botão responde, para um toque dado no jogo não o encerrar.
12. **Quem pergunta e quem encerra:** a espera diz que há pergunta (ADR 0069), a cortina mostra e devolve a resposta, e quem fecha o
    jogo encerra **o mesmo processo**, com as conferências da segunda segurada. A pergunta some se a janela sumir, se o jogo sair, se a
    cortina sair (o jogo mostrou uma caixa de pergunta) ou aos 45 s, sem o aviso de demora. "Ver o jogo" também esquece a segunda
    segurada: a próxima volta a pedir com educação.
13. **Um aviso só:** com a cortina na tela, o cartão "não fechou" não aparece. Espera do pedido (`politeTimeoutMs`) acima de 15 s: a
    pergunta vem no fim dela. Com "encerrar sem confirmar" não há pergunta.
14. **Quem saiu pelo menu do jogo (CE1c):** a cortina, que já vigia a janela do jogo, avisa quem fecha jogos, e a espera é a mesma, sem
    encerrar sozinha. **A** "Encerrar agora", **B** "Deixar aberto"; 30 s para responder, e sem resposta fica aberto e aparece o
    Playnite. A janela voltou: a espera acaba na hora, porque o jogo continua. Fora da regra: jogo de administrador, protegido ou
    aberto antes da transmissão.
15. **Só com a cortina na tela.** Perfil sem cortina, ou Playnite já à frente: ninguém é perguntado, e "Fechar o jogo" no overlay
    resolve, porque agora aceita jogo sem janela.
16. **Depois de "Ver o jogo", ou sem resposta,** o pedido acabou e a janela do jogo volta a ser vigiada: se ele responder o que faltava,
    fechar a janela e travar, vale o item 14. Se o jogo estava atrás do Playnite, não: o app não sabe com que janela ele volta.
17. **"Encerrar sessão" (CE1c)** segue os itens 11 a 13; o resto está no ADR 0068, adendo CE1.

**Por que 45 s e 15 s (`app.log` de 2026-12-10 a 12-24).** Das 371 saídas normais medidas, a mais lenta levou 35,3 s depois de a
janela sumir. Fora o Khazan, que esconde a janela na hora, nenhum pedido levou mais de 12,9 s; 15 s já é o limite de "Encerrar sessão".

**Descartado (opção B):** encerrar sozinho também sem pedido. Em 2 das 75 vezes em que a janela sumiu sem pedido, o jogo ainda estava
na frente 45 s depois; num deles a pessoa continuou jogando.

**Risco aceito.** Um jogo que ainda grave algo mais de 45 s depois de fechar a janela perde essa gravação.

**PRs:** CE1a (a conta e o encerramento sem janela, nos três caminhos), CE1b (a pergunta na cortina, no combo e no overlay) e CE1c (a
pergunta em "Encerrar sessão" e no jogo que travou ao sair pelo próprio menu).

### 15. Adendo (2026-12-25, aceito pelo autor: opção A, CE4): a regra "aberto antes" e a aba Janelas

A regra 4 da seção 1 (o que começou antes da sessão fica a salvo) **não muda** para o combo, "Fechar o jogo", "Encerrar sessão" e tudo o que o app
faz sozinho. A exceção é só o **Y da aba Janelas**, onde a pessoa escolhe o programa pelo nome e responde a uma pergunta própria: regras no ADR 0021,
adendo 9. No código, a exceção mora na `WindowActionPolicy`; a `CloseGameProtection.Check`, que os outros usam, continua igual, com teste que
reprova se ela seguir o interruptor.

## Alternativas consideradas

- **Encerrar direto, como o AutoHotkey:** mais simples, mas perde o progresso dos jogos que salvam ao fechar e
  não deixa responder o "tem certeza?". Fica como opção desligada.
- **Fechar sempre o último processo aberto pelo launcher** (filho do Playnite) em vez da janela em foco: não
  depende do foco, mas erra com jogos que abrem por outro launcher (Steam, EA) ou por um processo intermediário.
  A janela em foco é o que o jogador está vendo. Ficou só como **segunda opção**, quando o foco está no próprio
  launcher, e só com um candidato único (ver "Quem é o alvo").
- **Confirmar numa janela na tela:** precisa do overlay, que vem depois. A segunda segurada funciona já, sem
  janela; quando o overlay existir, ele pode mostrar "Segure de novo para encerrar".
- **Rodar o app como administrador:** resolveria o R10, mas aumenta muito o estrago de qualquer erro e contraria
  os ADRs 0008 e 0012.

## Consequências

- O caso "fechei o jogo e o Playnite fechou junto" fica bloqueado por três regras independentes, todas testadas no
  CI.
- Nada que estava aberto antes da transmissão pode ser fechado pelo combo.
- Na configuração atual do autor (Playnite elevado no Sunshine), a função provavelmente vai avisar "roda como
  administrador" até ele desmarcar essa opção no Sunshine. Esse é o primeiro teste no PC.
- `settings.json` ganha `controller.closeGame` (ligado, combo, tempo de segurar, teto do pedido, encerrar sem
  confirmação, voltar ao launcher, protegidos); arquivo antigo carrega os padrões.
- Roteiros novos em `docs/testes-manuais.md`: jogo com menu "Sair", jogo sem menu, jogo que pergunta "tem certeza?",
  combo segurado com o Playnite em foco (nada acontece), segunda segurada logo depois de fechar (nada acontece) e
  jogo elevado (aviso).
