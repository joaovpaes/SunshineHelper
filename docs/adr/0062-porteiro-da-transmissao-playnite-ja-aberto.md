# 0062. Porteiro da transmissão: fechar o Playnite encerra a transmissão mesmo com ele já aberto

- Status: aceita (2026-12-05, pelo autor: opção A)
- Data: 2026-12-05
- Pilares: P1 (experiência de transmissão), P3 (nunca segurar a transmissão), P5 (orquestrador), P13 (custo invisível)
- Defeito: D-STREAM-NAO-PARA (`docs/progresso/problemas.log`)

## Contexto

O app "Playnite" do Sunshine abre `Playnite.FullscreenApp.exe`, e o Sunshine encerra a transmissão quando esse
processo termina. Isso só funciona se o Playnite **não** estava aberto antes.

Evidência (PC do autor, 2026-12-05, `sunshine.log` e `app.log`):
- 20:23:02: o Playnite já estava aberto. O processo que o Sunshine abriu passou o pedido à instância existente e saiu
  (`playnite.log`: `Application already running`). O Sunshine registrou `App exited gracefully within 5 seconds of
  launch. Treating the app as a detached command` e deixou de vigiar o app. O Playnite fechou às 20:25:23 e a
  transmissão só acabou às 20:25:38, quando o cliente desconectou.
- 22:41, 23:02 e 23:15: o Playnite estava fechado antes; nas três, `App exited with code [0]` logo depois de fechá-lo
  e a sessão acabou na hora.

O mesmo sintoma aparece desde as primeiras previews (`docs/historico/fase0-resultados.md`, "O fechamento do Playnite", sessão
das 10:55). É comum o Playnite estar aberto antes: o usuário o usa no PC, ou uma sessão anterior acabou por
desconexão e o módulo do launcher não fecha o que já existia (ADR 0008).

## Decisão

1. **Um programa novo e pequeno, o porteiro** (`SunshineHelper.LaunchWait.exe`), passa a ser o comando do app no
   Sunshine, no lugar do Playnite:
   `SunshineHelper.LaunchWait.exe "<pasta>\Playnite.FullscreenApp.exe" [argumentos do Playnite]`.
2. **O que ele faz:** abre o programa indicado (sem elevação, como o usuário, com os mesmos argumentos e a mesma pasta
   de trabalho) e espera **enquanto existir um processo com esse nome na sessão do usuário**, seja o que ele abriu, seja
   uma instância que já estava aberta. Quando não houver mais nenhum (duas leituras seguidas), ele sai com código 0 e o
   Sunshine encerra a transmissão como faz hoje.
3. **Tempos:** espera até **30 s** o programa aparecer; se não aparecer, sai (o mesmo que acontece hoje quando o
   Playnite não abre). Depois, uma leitura por segundo da lista de processos pelo nome (custo desprezível; P13). Sem
   teto de duração enquanto o Playnite estiver aberto: a duração da transmissão é justamente a do app.
4. **Programa separado, sem janela** (`WinExe`, NativeAOT), e não um modo do Trigger:
   - o Trigger é um comando de preparação, com orçamento curto (P3, ADR 0002); o porteiro dura a transmissão inteira, é
     outro papel;
   - o Trigger é um programa de console: se ele fosse o comando do app, uma janela de console poderia aparecer sobre o
     Playnite durante a transmissão;
   - o ADR 0061 já separou o auxiliar elevado para não mexer na reputação do Trigger com o antivírus; o porteiro segue
     a mesma linha: o Trigger não muda.
5. **Nunca segura a transmissão além do Playnite:** se o porteiro falhar ao abrir o programa (caminho errado, arquivo
   ausente), ele sai na hora com código 0 e registra o motivo. Quando o usuário encerra pelo Moonlight, o Sunshine fecha
   o porteiro e os processos dele como hoje; uma instância do Playnite aberta antes da transmissão não é filha do
   porteiro e fica aberta (mesmo comportamento de hoje).
6. **Registro:** o porteiro grava no `app.log` (o mesmo arquivo do app, sem dados pessoais; P11) uma linha ao abrir
   (`launchWait: started '<nome>'; an instance was already open: yes|no`) e uma ao sair, com o motivo (`closed`,
   `never appeared`, `failed to start`).
7. **Opcional e reversível:** nada muda sozinho. O app não edita o `apps.json` do Sunshine até o E22 (ADR 0027); até lá,
   o guia explica como trocar o comando do app na página do Sunshine, e voltar é recolocar o caminho do Playnite. No
   E22 o assistente passa a configurar o porteiro.

### 8. Adendo (2026-12-06, aceito pelo autor): o porteiro reabre o Playnite em tela cheia já aberto (F-7, ideia I14)

**Problema (D-FECHAR-ADMIN-PLAYNITE-ABERTO):** com o Playnite já aberto antes da transmissão, o combo de fechar não
fecha um jogo de administrador. O `app.log` de 2026-12-06 registra às 14:59:32 e às 14:59:39 a linhagem
`bravo <- Playnite.FullscreenApp <- (gone)`: ela não chega ao `sunshine.exe`, e a regra 5 do ADR 0017 recusa. Às
15:04:18, com o Playnite aberto pela transmissão, o mesmo jogo fechou. A pessoa fica presa no jogo (P1).

**Decisão (reabre a alternativa B só no porteiro e com limites):**
1. **Quem:** o porteiro, nunca o Trigger. O porteiro é o comando do app, não um comando de preparo: o orçamento do
   Trigger (P3) não muda.
2. **Quando:** ao começar, só se **todas** as condições valem:
   - existe `Playnite.FullscreenApp` aberto, do mesmo usuário e da mesma sessão do Windows;
   - **não** há `Playnite.DesktopApp` aberto (o modo comum fica como está);
   - nenhum jogo roda: `playnite-game.json` ausente, ou o PID dele não existe mais;
   - o interruptor `launcher.restartOpenPlaynite` está ligado.

   Se alguma condição falha, o porteiro faz o que já faz hoje (seção 2).
3. **Como fecha:** pede ao próprio Playnite que saia, pela opção oficial de linha de comando `--shutdown`, chamando o
   mesmo programa que recebeu (P5). Espera até **15 s** o Playnite sumir. Nunca encerra o processo à força: se o
   Playnite não sair a tempo, o porteiro registra e segue o caminho de hoje.
4. **Reabre:** abre o Playnite como filho do porteiro, que continua vivo e esperando. A linhagem passa a ser
   `jogo <- Playnite <- porteiro <- sunshine`, e a regra 5 do ADR 0017 aceita sem mudar nada no auxiliar elevado.
5. **Estado anterior (P2):** antes havia um Playnite em tela cheia aberto; depois há um Playnite em tela cheia aberto.
   A biblioteca e as configurações ficam como estavam: o Playnite salva tudo ao sair pelo `--shutdown`.
6. **Interruptor:** o porteiro lê `launcher.restartOpenPlaynite` do `settings.json`, **desligado** na primeira preview.
   Arquivo ausente ou ilegível conta como desligado.
7. **Registro:** uma linha `launchWait` para cada decisão (reabrir ou não, e por quê) e o tempo do fechamento (P13).
8. **Testes:** a decisão é uma regra pura da Domain com testes. O fechamento e a reabertura têm roteiro no AP4:
   `docs/testes/f7-porteiro-reabre-playnite.md`.

**Fora deste adendo:** o registro de confiança do porteiro aceito pela regra do ADR 0017 (ideia I13), porque mexe em
segurança. Mudar o pai de um processo depois de aberto não é possível no Windows.

**Riscos:** a transmissão mostra a área de trabalho por alguns segundos enquanto o Playnite reabre. O `--shutdown` foi
achado nas opções de linha de comando do Playnite 10 e se comprova no PC antes de ligar o interruptor (P10). Sem o
porteiro configurado no Sunshine, este adendo não tem efeito.

### 9. Adendo (2026-12-12, aceito pelo autor): o porteiro apaga a marca de "safe mode" do Playnite (D-PLAYNITE-SAFEMODE)

**Problema:** às vezes a transmissão começa e o Playnite mostra a pergunta "Playnite closed unexpectedly while
starting… start in safe mode?". Ela só aceita mouse e a transmissão fica parada até alguém responder (P1). No PC, o
`playnite.log` e o Windows não registram nenhuma queda. A causa está no código do Playnite (MIT, `master`): ao abrir, ele
cria `safestart.flag` e só apaga a marca depois que a tela principal abre **e** a atualização da biblioteca termina. Se a
transmissão acaba antes disso, a marca fica, e a próxima abertura faz a pergunta. A opção `--safestartup` não pula a
pergunta, e não existe outra opção oficial que pule.

**Decisão (exceção estreita ao P5, escolhida pelo João, opção A):**
1. **Quem e onde:** só o porteiro, ao abrir o `Playnite.FullscreenApp.exe` pela transmissão. Abrindo o Playnite direto
   no PC, a proteção dele continua igual: se uma extensão quebrar a abertura, a pergunta aparece.
2. **Quando:** só se **nenhum** Playnite roda na sessão (nem tela cheia, depois do adendo 8, nem modo comum). Assim a
   marca só pode ser a sobra de uma abertura interrompida, nunca a de um Playnite que ainda está abrindo.
3. **O quê:** apaga só o arquivo `safestart.flag`, em `%AppData%\Playnite` (instalado) e ao lado do programa
   (portátil). Nada mais do Playnite é lido ou mudado.
4. **Estado anterior (P2):** não há o que desfazer. A marca é temporária e o próprio Playnite a apaga em toda abertura
   que termina bem.
5. **Interruptor:** `launcher.clearPlayniteSafeStart`, **desligado** na primeira preview. Arquivo ausente ou ilegível
   conta como desligado.
6. **Registro:** `launchWait#6009` quando apaga, `launchWait#6010` (aviso) quando não consegue. O motivo vai só como o
   tipo do erro, porque a mensagem traria o caminho com o nome do usuário (P11). Sem marca, nenhuma linha.
7. **Testes:** a decisão tem testes na Application (com interfaces falsas). O apagar tem testes na Infrastructure com
   uma pasta temporária.

**Descartadas:** B, abrir o Playnite com `--nolibupdate` (opção oficial): a marca fica menos tempo, mas a pergunta
ainda pode aparecer e a biblioteca deixa de atualizar na transmissão. C, só explicar no README como responder: a pessoa
continua precisando de mouse no meio da transmissão.

**Riscos:** se uma extensão quebrar a abertura do Playnite **durante** a transmissão, a pergunta não aparece mais nela;
o Playnite volta a quebrar e a transmissão termina pelo porteiro (seção 2). A saída é abrir o Playnite no PC, onde a
pergunta continua. Se uma versão nova do Playnite mudar o nome ou a pasta da marca, o porteiro só deixa de achá-la e o
comportamento volta ao de antes.

### 10. Adendo (2026-12-14, aceito pelo autor): o porteiro também reabre o Playnite em modo janela (D-STREAM-NAO-PARA)

**Problema:** com o Playnite em modo janela (`Playnite.DesktopApp`) aberto no começo da transmissão, "Sair do Jogo" no
Moonlight não fecha o Playnite (risco das Consequências, agora provado no AP4, 2026-12-13). O `playnite.log` mostra às
09:16:07 o modo janela recebendo `SwitchMode`, fechando a si mesmo e abrindo `Playnite.FullscreenApp.exe` por conta
própria: a tela cheia nasce fora da linhagem do porteiro. O `/cancel` do Sunshine (09:16:49) fecha o porteiro e os filhos
dele, e a tela cheia fica aberta (só saiu às 09:17:11). Com o Playnite fechado antes, a mesma ação fechou tudo em 4 s.

**Decisão (opção A do João):**
1. **Quando:** ao começar, com `Playnite.DesktopApp` aberto na sessão do usuário, nenhum jogo rodando (mesma regra do
   adendo 8) e o interruptor novo `launcher.restartDesktopPlaynite` ligado. Desligado, o porteiro faz o de hoje e só
   registra o motivo (`not reopening ...: DesktopOpen`, ou `SwitchOff` com os dois interruptores desligados).
2. **Como:** igual ao adendo 8: `--shutdown` pelo mesmo programa recebido (o Playnite repassa o pedido à instância aberta
   pelo canal dele, como já faz com `SwitchMode`), espera até 15 s **sem nenhum Playnite** (nem modo janela nem tela
   cheia), nunca encerra à força e, se não fechar, segue o caminho de hoje.
3. **Reabre** a tela cheia como filha do porteiro: "Sair do Jogo" e o combo de fechar passam a achar a linhagem.
4. **Estado anterior (P2), em um segundo PR:** o porteiro deixa uma marca de que fechou o modo janela; no fim da
   transmissão, o app reabre `Playnite.DesktopApp` (como o usuário o abriria) e apaga a marca. Até esse PR, o interruptor
   fica desligado. Implementação (PR 2): sem a marca gravada, o porteiro não fecha nada; o módulo `playnite-desktop`
   não reabre com o Playnite em tela cheia ainda aberto (guarda a marca para o próximo fim de sessão) e descarta marca
   de antes de o PC ligar.
   O Moonlight sai da transmissão antes do "Sair do Jogo", e essa saída já desfaz a sessão com a tela cheia aberta
   (AP4, 2026-12-14). Por isso o app também tenta reabrir no fim de verdade que não tem mais nada a desfazer.
5. **Interruptor:** `launcher.restartDesktopPlaynite`, **desligado** na primeira preview, separado do
   `launcher.restartOpenPlaynite` (já ligado por padrão) para não mudar o comportamento de quem já o usa.
6. **Testes:** a regra na Domain e o serviço na Application, com interfaces falsas; o fechamento pelo `--shutdown` no modo
   janela se comprova no AP4 antes de ligar o interruptor (P10).

**Riscos:** como no adendo 8, a transmissão mostra a área de trabalho por alguns segundos enquanto o Playnite reabre, e a
biblioteca é salva pelo próprio Playnite ao sair. Se o `--shutdown` não chegar ao modo janela, o porteiro espera 15 s e
segue o caminho de hoje (a transmissão começa 15 s mais tarde nesse caso).

**Nota (2026-12-21, PV12, sem mudança de decisão):** "a tela cheia fecha e abre de novo no começo" (notas da `preview.3`
e AP4, 2026-12-14) é este adendo funcionando. O `playnite.log` de 2026-12-13 a 2026-12-21, cruzado com o `app.log`,
mostra em todo começo com o modo janela aberto: a janela do modo janela recebe o `--shutdown`, fecha em 1 a 6 s
(`reopening ...: it closed in N ms`) e só então a tela cheia abre, **uma vez**. Nenhum começo abriu a tela cheia duas
vezes; os pares próximos achados eram sessões separadas, com fim e começo entre elas. Hoje a cortina (`curtain#6301`,
aberta na conexão) cobre essa troca e só sai com a tela cheia na frente (`curtain#6302`, 2026-12-20 22:38:33). Nada a
corrigir.

### 11. Adendo (2026-12-15, aceito pelo autor): trocar para o modo janela no meio da transmissão encerra a transmissão (D-MODO-JANELA-NAO-ENCERRA, D-MODO-JANELA-FECHADO-NO-FIM)

**Problema (teste da `v0.2.0-preview.3`, 2026-12-14, e caso 16 do `tablet_e2e.ps1` no AP4):** com a transmissão em
andamento, "Mudar para o modo janela" no Playnite fecha a tela cheia, que antes abre o `Playnite.DesktopApp` como filho
dela. O porteiro só vigia a tela cheia: às 23:42:23 registrou `ending ('Playnite.FullscreenApp.exe'): closed` e saiu.
O Sunshine (wait-all) continuou esperando o grupo, onde o modo janela seguia vivo, e a transmissão não acabou. No
`/cancel` (23:43:00) o módulo `playnite-desktop` viu o modo janela aberto (`AlreadyOpen`), apagou a marca, e 5 s depois o
Sunshine encerrou o resto do grupo, modo janela incluído: o PC terminou sem o Playnite que o usuário tinha aberto antes
(P2).

**Decisão (opção A do João, "pode seguir"):**
1. **Quando:** a tela cheia fechou (decisão `Closed` do porteiro), o Playnite em modo janela roda na sessão do usuário,
   nenhum jogo roda (mesma regra dos adendos 8 e 10) e o interruptor `launcher.restartDesktopPlaynite` está ligado.
   Como a troca de modo pode deixar um intervalo entre um programa e outro, o porteiro dá uma folga curta (3 s) para o
   modo janela aparecer antes de decidir. Fora disso, sai como hoje e registra o motivo.
2. **Como:** o mesmo `--shutdown` do adendo 10, espera até 15 s **sem nenhum Playnite**, nunca encerra à força (P5) e
   então sai; a transmissão acaba sozinha. Se não fechar em 15 s, sai mesmo assim (o caminho de hoje).
3. **Estado anterior (P2):** o porteiro **não grava marca** nesse momento. Se o modo janela estava aberto antes da
   transmissão, a marca do adendo 10 já existe e o módulo `playnite-desktop` o reabre no fim; se não estava, o Playnite
   termina fechado, como estava.
4. **Overlay (PR separado, D-OVERLAY-CONGELA-MODO-JANELA):** o `Playnite.DesktopApp` passa a valer como launcher
   embutido nas proteções de pausar e de fechar jogo, como a tela cheia, mesmo sem estar em `launcher.processNames`.
5. **Interruptor:** o mesmo `launcher.restartDesktopPlaynite`, ainda desligado.
6. **Testes:** a regra na Domain e o serviço na Application com interfaces falsas; prova no AP4 com o caso 16
   (`tablet_e2e.ps1 -Only janela`, com e sem `-DesktopFirst`).

**Riscos:** quem usa a troca para o modo janela para mexer na biblioteca durante a transmissão perde essa forma de uso
(o Playnite volta à frente só no PC). O fim fica até 18 s mais lento nesse caso (folga e espera), sem segurar a abertura
da transmissão (P3). Reserva, só se o AP4 mostrar a necessidade: o módulo também reabre quando o modo janela some até
alguns segundos depois do `AlreadyOpen`.

**Nota (2026-12-16, D-MODO-JANELA-NAO-CORTA-TRANSMISSAO, opção A do João, "pode seguir"):** o interruptor
`launcher.restartDesktopPlaynite` passa a vir **ligado** (a transmissão deve ser como um console, sem o Windows à
vista); a prova no AP4 é a dos adendos 10 e 11. Na mesma correção, o porteiro passa a usar o **padrão do catálogo**
quando o `settings.json` existe e não cita a chave, como o app já faz (o app só grava o que o usuário mudou). Antes o
porteiro tratava como desligado, e o `launcher.restartOpenPlaynite` (ligado por padrão) não valia em instalação nova.
Arquivo ausente, ilegível ou malformado continua desligado.

### 12. Adendo (2026-12-21, aceito pelo autor): o app avisa o porteiro que fechou o Playnite (I43b)

**Problema:** no "Encerrar sessão" (ADR 0068), o porteiro ainda esperava de 4,4 a 4,9 s depois de o Playnite fechar: duas
leituras (seção 2) e a folga de 3 s do adendo 11. Essas esperas existem para não confundir um Playnite que reinicia ou
troca de modo com um que fechou; ali o app já sabe que ele fechou, porque pediu e conferiu.

**Decisão:**
1. O porteiro cria um evento do Windows com nome, só na sessão do usuário (`Local\SunshineHelper.LaunchWait.Release`), e o
   app o sinaliza depois de ver que não há mais nenhum Playnite. O evento não leva dado nenhum.
2. **O aviso não manda, só adianta:** o porteiro acorda, confere ele mesmo que não há Playnite em tela cheia nem em modo
   janela e sai. Com algum aberto, o aviso é esquecido e valem as regras de sempre.
3. Sem o aviso (porteiro de versão antiga, Windows que recusa o evento), nada muda: o porteiro espera como antes.
4. **Registro:** `ending (...): closed by the app`; no app, `the gate was told` ou `was not told and waits by itself`.

### 13. Adendo (2026-12-24, aceito pelo autor): o porteiro diz quem ainda segura a transmissão e sai por último (CE3)

**Problema:** ADR 0068, adendo CE3. O grupo de programas do Sunshine não tem nome: só quem está dentro dele consegue listá-lo. O app está fora; o
porteiro está dentro. Ensaio de 2026-12-24, sem administrador: o programa de dentro listou todos, inclusive um cujo pai já tinha saído e um filho
dele em grupo próprio.

**Decisão:**
1. Um segundo evento com nome, `...LaunchWait.Release.LeaveLast`. Com ele, e sem nenhum Playnite aberto, o porteiro grava em
   `%LOCALAPPDATA%\SunshineHelper\stream-group.txt` os números dos outros programas do grupo, atualiza a lista quando ela muda e sai quando não
   resta ninguém. O arquivo é apagado na saída.
2. **O porteiro só informa.** Quem decide e fecha é o app, com as proteções de sempre (ADR 0069, regra 4).
3. **O app desconfia da lista:** só pergunta a um porteiro aberto pelo Sunshine, descobre sozinho o que é cada número e descarta programa mais antigo
   que o porteiro.
4. **Nunca fica preso:** o aviso do adendo 12 o faz sair na hora, e sem o app ele sai em 120 s. A transmissão já estaria aberta de qualquer jeito.
5. **Porteiro antigo** não tem o segundo evento: o app percebe e usa o aviso do adendo 12, como antes.
6. **Registro:** `ending (...): closed by the app; nobody is left` ou `programs still open: N`.

**Detalhes (CE3c, 2026-12-25): o Playnite que fecha sozinho,** pelo menu dele por exemplo.
- **O porteiro avisa o app** por um terceiro evento com nome, `...LaunchWait.Release.PlayniteClosed`, que o app cria e o porteiro aciona. Só avisa
  depois das conferências de sempre (o Playnite fechou mesmo e não foi troca para o modo janela) e só se ainda há alguém no grupo.
- **Até 5 s pela resposta.** `LeaveLast`: ele informa e sai por último, como acima. `Release`, silêncio ou app fechado: sai como antes. Esperar não prende
  nada: quem segura a transmissão são os programas que ficaram.
- **O aviso não leva dados,** e qualquer programa da pessoa pode acioná-lo: o app confere sozinho o porteiro, a transmissão, o Playnite e o jogo.
- **Registro:** `closed; nobody is left`, `closed; programs still open: N` (também com o interruptor desligado, só para diagnóstico) ou só `closed`.

### 14. Adendo (2026-12-26, João, opção A): o porteiro mantém aberto todo Playnite que abriu ou viu (D-PAUSA-ADMIN-PLAYNITE-BACKUP)

**Problema:** depois da cópia de segurança automática, o Playnite abre outro dele mesmo e sai. O porteiro espera pelo segundo, como deve
(seção 2), mas o jogo passa a descender de um Playnite que saiu, e o auxiliar de administrador recusa pausá-lo e fechá-lo (ADR 0017, seção 9).

**Decisão:**
1. O porteiro mantém aberto, até ele mesmo sair, cada processo do programa que abriu ou viu nas leituras da seção 3. Com isso o Windows ainda
   diz quem abriu o Playnite que saiu, e o auxiliar segue o caminho até o Sunshine.
2. Para o resto, quem saiu, saiu: não aparece entre os programas abertos, não segura a transmissão e não entra na lista do adendo 13 (com
   teste). O custo é uma referência por Playnite aberto na transmissão, quase sempre uma ou duas.
3. Nada é reaberto e a transmissão não espera mais nada.

**Descartada: o porteiro fechar e reabrir o Playnite, como no adendo 8.** Não mexeria no auxiliar de administrador, mas a primeira
transmissão do dia ficaria mais longa: esperar o segundo Playnite ficar pronto, fechá-lo (1,1 a 6,4 s em 53 vezes) e abri-lo de novo (de
6,5 a 13 s). E um `--shutdown` cedo demais pode acabar na caixa de erro do Playnite, que só o mouse fecha.

## Alternativas consideradas

- **B. O Trigger fecha o Playnite já aberto antes da transmissão.** Descartada: fecha algo que o usuário tinha aberto,
  alonga a abertura da transmissão (P3) e não cobre o Playnite no modo comum (`Playnite.DesktopApp`).
- **C. O app encerra a transmissão pela API web do Sunshine.** Descartada: exige guardar a senha da página do Sunshine
  (P11).
- **D. `auto-detach: false` no app do Sunshine.** Descartada: com o Playnite já aberto, a transmissão acabaria 5 s
  depois de começar.
- **Porteiro como modo do Trigger** (a forma proposta primeiro). Descartada pelos motivos do item 4.
- **Porteiro dentro do `SunshineHelper.exe`.** Descartada: o app é de instância única e com WPF; uma segunda cópia
  viva durante toda a transmissão complica o canal e custa mais memória.

## Consequências

- Fechar o Playnite encerra a transmissão nos dois casos (Playnite fechado ou já aberto antes).
- Um programa a mais no pacote (pequeno, sem administrador, sem rede). Entra na lista de publicação e no envio de falso
  positivo, se o antivírus acusar.
- Risco a testar no PC: Playnite aberto no modo comum (`Playnite.DesktopApp`). Se abrir a tela cheia com o modo comum
  aberto não criar um `Playnite.FullscreenApp`, o porteiro sai depois de 30 s e a transmissão acaba (pior que hoje).
  O teste da preview cobre esse caso; se falhar, um adendo decide (por exemplo, esperar também pelo modo comum).
- Escopo: vale para qualquer comando do app, mas só o Playnite é testado e documentado (P7, ADR 0025).
- PRs: este ADR (só documentação); depois, o código do porteiro com testes e o guia; teste na `preview.24`.
