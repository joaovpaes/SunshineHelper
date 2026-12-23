# 0035. Extensão do Playnite em C# (Playnite 11 remove PowerShell); canal de eventos com o app

- Status: aceita (2026-12-11, "pode seguir" do autor à divisão E12a a E12d e ao canal pelo arquivo)
- Data: 2026-12-11
- Marco: 0.2 (E12)
- Relacionados: 0022 (extensão atual em script; quanto à linguagem, substituída por esta), 0025 (escopo Playnite),
  0034 (transições; nota do spike S2), 0029 (alvo pela extensão)

## Contexto

- A extensão atual (ADR 0022) é um script **PowerShell** que conta o nome do jogo ao app. O **Playnite 11 remove as
  extensões PowerShell**: a extensão precisa ser reescrita em C#.
- O plano das transições (ADR 0034) e do overlay (ADR 0029) depende de avisos que só a extensão pode dar a tempo:
  "jogo iniciando" (no clique em Jogar, antes de o Playnite sair da tela, com origem, pasta de instalação, caminho da
  capa e PID), "início cancelado" e "jogo parou".
- A extensão também aplica e devolve os ajustes de sessão do Playnite (tabela do ADR 0034) e abre o resgate pelo
  Playnite (M10, M11).
- O spike S2 (nota no ADR 0034) mostrou que as opções da sessão só existem nas classes concretas do Playnite, sem
  escrita pelo SDK público.

## Decisão

1. **Plugin genérico em C# para o Playnite 10** (`Type: GenericPlugin`), .NET Framework 4.6.2, compilado contra o
   pacote `PlayniteSDK` 6.20.0 (MIT; o mesmo SDK do Playnite 10.67). O pacote do app leva só a DLL da extensão e o
   `extension.yaml`; o `Playnite.SDK.dll` é do próprio Playnite e nunca é copiado. Mesmo `Id` do manifesto
   (`SunshineHelper_PlayniteBridge`) e mesma pasta, para o instalador do app (ADR 0022, seção 3) reconhecer e
   atualizar a versão em script.
2. **Lógica separada da casca.** Tudo o que a extensão decide e grava fica em `Core/`, sem tipos do Playnite, testado
   num projeto .NET 10 que compila esses arquivos como fonte. A casca (`PlayniteBridgePlugin`) só repassa os eventos e
   engole qualquer erro (roda na thread do Playnite). Quando o Playnite 11 trouxer o SDK novo, troca-se a casca.
3. **Canal: o arquivo `playnite-game.json`** na pasta de dados do app, gravado em arquivo temporário e renomeado
   (opção A do autor). O app já vigia esse arquivo; o aviso vale com o app fechado; não abre entrada nova para outros
   programas (P4, P11). Os avisos novos (E12b) sobem o `schemaVersion` com leitura das duas versões pelo app.
4. **Atualizar com o Playnite aberto não estraga a instalação.** A DLL fica travada enquanto o Playnite roda; o
   instalador primeiro renomeia a pasta antiga (falha inteira, sem mudar nada, se um arquivo estiver em uso) e só então
   copia a nova. O erro aparece na tela como hoje.
5. **Divisão:** E12a (paridade com o script, este ADR), E12b (avisos e capa, atrás de interruptor), E12c (ajustes do
   Playnite durante a sessão, pelo snapshot; primeiro prova no PC se a mudança vale com o Playnite aberto; senão, com o
   Playnite fechado e backup), E12d (abrir o resgate pelo menu do Playnite).

## Alternativas consideradas

- **Canal direto (pipe) até o app:** um pouco mais rápido, mas é mais uma entrada a proteger e o aviso se perde com o
  app fechado. Descartado.
- **Esperar o SDK do Playnite 11:** ainda não publicado; o Playnite 10 é o que as pessoas usam hoje. Descartado.
- **Copiar `Playnite.SDK.dll` do Playnite instalado para compilar:** amarra a compilação ao PC do autor (P9). O pacote
  NuGet oficial resolve na CI.

## Consequências

- O ADR 0022 recebe "quanto à linguagem da extensão, substituída por 0035"; o contrato do arquivo continua o dele.
- A versão da extensão passa a 1.0.0: quem tem a 0.3.0 (script) vê "desatualizada" e atualiza pelo botão de sempre.
- Risco aceito (P5): o plugin amarra-se à versão do SDK; o Playnite recusa plugin compilado com SDK mais novo que o
  dele, por isso o pacote fica no SDK do Playnite 10 mais antigo suportado.
- Prova no PC (2026-12-11, Playnite 10.67): o log do Playnite mostra "Loaded plugin: SunshineHelper bridge, version
  1.0.0" e a extensão apagou a nota antiga na abertura.

## Adendo de 2026-12-11 · E12b: avisos e capa (extensão 1.1.0)

- **Dois arquivos, um por assunto.** `playnite-game.json` continua existindo **só enquanto um jogo roda** (o mudo do
  Playnite e o porteiro dependem disso, ADR 0063): sobe para `schemaVersion` 2 e ganha `coverPath` (caminho da capa que o
  Playnite já guarda; vazio = sem capa). Os avisos vão para um arquivo novo, `playnite-event.json` (`schemaVersion` 1):
  `event` = `starting` (clique em Jogar, antes de o Playnite sair da tela), `cancelled` ou `stopped`, mais nome, pasta,
  origem, `coverPath` e `at`. O app lê os schemas 1 e 2 do registro; o aviso é do tipo `PlayniteNotice`. Gravar o "parou"
  no próprio registro foi descartado: o app trata "o arquivo existe" como "jogo aberto".
- **Interruptor `playnite.notices`** (desligado na primeira preview). A extensão lê a chave do `settings.json` do app a
  cada evento (sem biblioteca JSON no .NET Framework 4.6.2): desligado, grava só o registro do E12a (schema 1, mesmos
  bytes); ligado, vale a partir do próximo jogo, com o Playnite aberto.
- **Capa:** só o caminho de um arquivo que o Playnite já tem (`Database.GetFullFilePath`, conferido que existe); a extensão
  não lê, copia nem baixa imagem, e o caminho não vai ao log (ADR 0060, seção 38.3). Quem usa a capa é a cortina (E23).
- Nada no app consome os avisos ainda: E23 (cortina) e E27 (overlay Início). A extensão passa a 1.1.0.

## Adendo de 2026-12-11 · E12c: ajustes do Playnite na sessão (extensão 1.2.0)

- **Prova pelo código do Playnite 10.67** (opção A do autor; o teste no PC confirma): o Playnite lê
  `MinimizeAfterGameStartup`, `AfterGameClose` e `ClientAutoShutdown` do objeto vivo a cada início e fim de jogo, então a
  mudança com o Playnite aberto vale no próximo jogo. Mas ele **grava as opções ao sair antes de avisar as extensões**
  (`Quit` → `SaveSettings` → `NotifiyOnApplicationStopped`): os valores da sessão podem ficar no `config.json`.
  `AfterGameClose` só vale no modo desktop (o tela cheia sempre volta). A música (`IsMusicMuted`) não é gravada.
- **Correção da nota do S2 (ADR 0034):** `PlayniteApi.ApplicationSettings` não é o `PlayniteSettings`, e sim um invólucro
  com campo privado. A extensão usa só nomes públicos: `Playnite.PlayniteApplication.Current.AppSettings` e as
  propriedades acima, conferindo nome e tipo; formato diferente = não muda nada (risco aceito P5). A música vai pelo SDK.
- **Pelo snapshot (P2):** o módulo `playnite-session` do app (atrás de `playnite.sessionSettings`) grava
  `playnite-session.json` no Apply e apaga no Revert (também com a chave desligada e na recuperação depois de queda). A
  extensão vigia o arquivo (evento, sem consulta periódica) e sincroniza também ao abrir o Playnite e no início e fim de
  cada jogo: com o pedido, grava antes o backup `playnite-session-backup.json` (formato fixo; sem backup gravado não muda
  nada) e aplica a tabela do ADR 0034; sem o pedido, devolve o backup, **menos o que a pessoa mudou durante a sessão**, e
  apaga o backup. Se o Playnite estiver fechado no fim, a devolução acontece quando ele abrir.
- Música: a extensão silencia durante a sessão (de novo depois de cada jogo, porque o Playnite tira o mudo ao fechar o
  jogo) e só tira o mudo que ela mesma pôs, com nenhum jogo aberto.

## Adendo de 2026-12-11 · E12d: "Restaurar o PC" no menu do Playnite (extensão 1.3.0)

- **O que é o resgate hoje (decisão do autor, opção A):** o modo resgate completo (`--rescue`) é do E13 (0.3) e ainda não
  existe. O item do menu faz o que o app já tem, o "Restaurar agora" do overlay (fim de sessão como desconexão: tela, HDR,
  limite de FPS e opções do Playnite voltam pelo snapshot, P2; o launcher continua aberto). Quando o E13 chegar, o mesmo
  pedido passa a abrir o modo resgate.
- **Canal:** a extensão grava `playnite-rescue.json` (`{"schemaVersion":1,"at":"…"}`, arquivo temporário e renomeação) só
  com o interruptor `playnite.rescueMenu` ligado (ela lê a chave do `settings.json`, como em E12b; o item de menu
  "SunshineHelper: Restaurar o PC" só aparece com a chave ligada). Nenhuma entrada nova no app (P4, P11): o app só vigia o
  arquivo por evento do sistema de arquivos.
- **Só com o app aberto:** o app lê o arquivo, **apaga** e age só se o horário for de até 2 min atrás (até 1 min à frente,
  por diferença de relógio). Pedido velho (feito com o app fechado), de versão desconhecida, quebrado ou maior que 1 KB é
  descartado sem restaurar. O conteúdo diz só "quando", nunca "o quê": a extensão não ganha poder.
- **Aviso:** a bandeja diz "O PC voltou ao que era antes da transmissão" ou, se não terminou, "Não deu para restaurar tudo".
- Extensão 1.3.0; log do app com os eventos 6201 e 6202.

## Adendo de 2026-12-13 · E23-AVISO-INICIO: registro dos avisos (extensão 1.3.1)
- Um início de jogo no AP4 (2026-12-12) não trouxe a cortina e não deixou nenhum rastro: os descartes eram silenciosos.
- A extensão registra no log do Playnite o que houve com o aviso de início (gravado, interruptor desligado, sem nome,
  não gravado); o app registra `curtain#6306` para cada aviso recebido ou descartado. Nunca o nome do jogo nem caminho.

## Adendo de 2026-12-13 · D-PLAYNITE-CONTROLE-SAIDA: devolver o controle ao Playnite

**Problema.** O Playnite em tela cheia se marca inativo quando um jogo começa e, assim, não entrega os botões do controle à
tela (`StandardProcessingEnabled = IsActive`). Só volta com uma ativação nova do Windows. Se ele fica ou volta na frente
sem ela, o controle parece desconectado até um Alt+Tab (issue 4432 do Playnite).

**Prova (AP4, 2026-12-13, `v0.1.0`).** Jogo aberto atrás do Playnite: na frente e com o foco, o botão A foi ignorado; um
Alt+Tab resolveu. `WM_ACTIVATEAPP(0)` reproduz e `WM_ACTIVATEAPP(1)` corrige, duas vezes. Passar o foco a uma janelinha
e devolver não resolveu.

**Decisão do autor (opção A).** Durante a sessão, 5 e 15 s depois de um jogo abrir e 2 e 5 s depois de fechar (arquivo
`playnite-game.json`), se o programa na frente é o launcher, o app posta `WM_ACTIVATEAPP(1)` às janelas da linha de
execução dele. Não move o foco, não altera o PC nem arquivos do Playnite (P5). Módulo `playnite-input`, interruptor
`playnite.reactivate` desligado.

## Adendo 2 de 2026-12-13 · D-OVERLAY-PLAYNITE-ENTRADA: o overlay não divide o controle com o Playnite

**Problema.** Com o overlay aberto sobre o Playnite em tela cheia, depois de uma troca de HDR ou de resolução pelo
overlay, o Playnite volta a tratar o controle sem estar na frente: cada A do overlay também chegou a ele, e um abriu
um jogo (teste completo de 2026-12-13, `playnite.log` reagindo ~20 ms antes de cada `change start`).

**Prova (AP4, 2026-12-13).** Antes da troca, "baixo" no overlay não mexe no Playnite; depois dela, um A aplicou um
filtro e o "baixo" moveu a barra do Playnite. Com `WM_ACTIVATEAPP(0)` às janelas da linha de execução dele, ele volta a
ignorar o controle, inclusive na frente depois de o overlay fechar; `WM_ACTIVATEAPP(1)` devolve.

**Decisão do autor ("pode seguir", recomendação A).** Enquanto o overlay está aberto, o app posta
`WM_ACTIVATEAPP(0)` ao Playnite que estiver rodando: ao abrir e 0, 1 e 3 s depois de cada troca feita pelo overlay
(procura a janela e anota no log), e de novo a cada 250 ms para a janela já achada, sem log, porque a janela de
progresso do próprio Playnite também o reativa (visto no AP4 com o build do ramo).
Ao fechar, se o Playnite está na frente, posta `WM_ACTIVATEAPP(1)`; com um jogo na frente não posta nada (é o estado
que o Windows deixaria). Mesmo limite do adendo anterior: não move o foco nem altera o PC ou arquivos do Playnite
(P5). Serviço `PlayniteOverlayQuiet`, interruptor `playnite.quietUnderOverlay` desligado.

**Fora deste adendo.** O próprio combo (LS + RS) chega ao Playnite antes de o overlay existir e abre o painel de
filtros; fica para outro passo.

**Consequências.** Um Playnite futuro que leia o controle por outro caminho pode deixar de obedecer ao aviso: o teste
completo no tablet (casos 05 a 07) mostra se voltou.

**Alternativa recusada.** Só relatar ao autor do Playnite e seguir com o Alt+Tab.

**Consequências.** É um aviso do Windows gerado pelo app: uma versão futura do Playnite pode deixar de precisar dele (aí a
chave sai) ou passar a reagir a ele de outro jeito. Um jogo rodando atrás do Playnite que lê o controle sem foco recebe
os mesmos botões que o Playnite.

## Adendo 3 de 2026-12-16 · D-OVERLAY-PLAYNITE-ENTRADA: o combo LS + RS não chega aos filtros do Playnite (extensão 1.4.0)

**Problema.** O adendo 2 deixou de fora o próprio combo: o Playnite age no **aperto** de LS (Predefinições de filtros) e de
RS (painel de filtros), e o combo só dispara depois de 3 s, então os painéis já estão abertos quando o overlay aparece
(teste completo no AP4, casos 05 e seguintes, 2026-12-16).

**Prova.** No código aberto do Playnite (`GameController.cs`, `GameControllerGesture.Matches`) o gesto confere
`ControllerInputState.Pressed`; o botão vira um evento WPF (`GameControllerInputEventArgs`) que passa por
`InputManager.ProcessInput`, onde qualquer código no mesmo processo o vê antes (`PreProcessInput`).

**Decisão do autor (opção A, "pode seguir", 2026-12-16).** Com a chave `playnite.holdStickCombo` ligada e a sessão de
transmissão ativa (`playnite-session.json`), a extensão segura o aperto de LS e de RS por até 150 ms (`StickComboGate`,
regra pura, com teste): o outro analógico dentro da janela é o combo e nenhum dos dois, nem o soltar, chega ao Playnite;
sozinho, o aperto volta ao Playnite como era (o aperto ao fim da janela; um toque curto, aperto e soltar ao soltar). Só
membros públicos do Playnite, achados pelo nome e conferidos: se o formato não for o conhecido, a extensão não faz nada
(Playnite como está). Não move o foco nem mexe em arquivos (P5). Extensão 1.4.0 (referências do Windows `PresentationCore`
e `WindowsBase`, sem nada novo no pacote).

**Limites.** Um analógico sozinho age 150 ms depois. Os botões fixos são LS e RS (o combo padrão do overlay); um combo
configurado com outros botões não é coberto. O combo apertado com mais de 150 ms de diferença entre os dois ainda deixa
o primeiro chegar ao Playnite.

**Consequências.** Uma versão futura do Playnite que leia o controle por outro caminho deixa a chave sem efeito; o
registro `SunshineHelper bridge: stick shield off ...` no log do Playnite mostra quando o formato mudou.

## Adendo de 2026-12-21 · PV0: chave ausente vale ligada (extensão 1.5.0)

**Contexto.** No PV0 o autor decidiu que todos os interruptores provados no aparelho vêm ligados de fábrica. O app
grava no `settings.json` só as chaves que a pessoa mudou e lê a ausente pelo padrão do catálogo; a extensão lia a
ausente como desligada. Só virar o padrão do app deixaria `playnite.notices`, `playnite.rescueMenu` e
`playnite.holdStickCombo` desligados do lado da extensão.

**Decisão.** A extensão 1.5.0 procura a chave valendo `false`: chave não mencionada vale ligada, como no catálogo.
Arquivo ausente, vazio ou ilegível continua desligado (a extensão age como no E12a). Um teste confere que o catálogo diz
"ligada por padrão" para as três chaves.

**Consequências.** Com a extensão 1.4.0 ou anterior instalada, as três seguem desligadas até a pessoa atualizar a
extensão pela tela do app (D-PLAYNITE-EXTENSAO-DESATUALIZADA); as notas da `preview.8` pedem para conferir a 1.5.0.

## Adendo de 2026-12-22 · PV13e: a extensão não lê mais chaves do app (extensão 1.6.0)

**Contexto.** O PV13 remove os interruptores de lançamento já provados (adendo do ADR 0039). As três chaves que a
extensão lia sozinha (`playnite.notices`, `playnite.rescueMenu`, `playnite.holdStickCombo`) estavam ligadas por padrão
desde o PV0.

**Decisão.** A extensão 1.6.0 não lê o `settings.json`: os avisos e a capa, o item "Restaurar o PC" do menu e a trava do
combo LS + RS (só com a transmissão ligada) ficam sempre ligados. As chaves saem do catálogo do app, e o app deixa de
conferir `playnite.rescueMenu` ao receber o pedido de restaurar. Chave que sobrou no arquivo é ignorada pelos dois.

**Consequências.** Com a extensão 1.5.0 instalada nada muda, desde que a pessoa não tenha desligado alguma das três
(o app não grava mais essas chaves; uma `false` antiga segue valendo para a 1.5.0 até a atualização da extensão pela
tela do app). O `Bridge` perde o resultado `SwitchOff`.

## Adendo de 2026-12-23 · D-JOGO-ABRE-SOZINHO: atrás do jogo, o Playnite não ouve o controle

**Problema (João, Xbox, `main` 6c6d5db).** Com um jogo na frente, o Playnite iniciou outro, nas duas transmissões da
noite. No `playnite.log`, a janela de progresso do fim da atualização da biblioteca abre atrás do jogo (00:16:54 e
00:19:56); em menos de 0,2 s o Playnite procura o foco, anda na lista com os botões do jogo e, 10 e 15 s depois, inicia
outro. O adendo 2 já dizia que essa janela o reativa, mas só tratava do overlay aberto: com um jogo na frente valia "o
estado que o Windows deixaria".

**Prova (no PC, 2026-12-23).** Um programa WPF de teste, atrás de outro, recebe `Activated` até 20 ms depois de abrir uma
janela de progresso e, nas vezes vistas, `Deactivated` quando ela fecha. No histórico do PC, das 202 vezes em que a janela
apareceu atrás de um jogo, o Playnite ficou acordado em 4, duas delas nessa noite. Por que às vezes ele não volta a
dormir não ficou provado; a decisão não depende disso.

**Decisão (correção pedida pelo João, "pode seguir").** Na transmissão, enquanto há jogo aberto, o módulo
`playnite-input` olha a cada 250 ms quem está na frente:

- outro programa: posta `WM_ACTIVATEAPP(0)` ao Playnite;
- o Playnite, depois de ter sido calado: posta `WM_ACTIVATEAPP(1)`, uma vez.

O próprio app conta como outro programa: ele fica na frente com o overlay aberto e ainda por um instante depois de
fechá-lo (`app.log`, 00:18:15). Sem janela do Playnite, procura de novo a cada 2 s. O limite é o dos adendos anteriores:
não move o foco nem altera o PC ou arquivos do Playnite (P5). Sem interruptor, por ser correção de defeito.

**Custo (P13), medido no PC.** Por volta, duas leituras de janela (até 0,3 µs) e um aviso (até 6 µs), sem consultar
processos. Com o jogo pausado, o Playnite congelado junta os avisos, os do overlay e estes, por até 10 minutos
(`MaxPause`): um programa de teste leu tudo isso em 36 ms ao voltar a rodar.

**Consequências.** O Playnite pode ficar acordado por um instante (na prova, 158 ms em média e 283 ms no máximo), pouco
para a sequência de botões que inicia um jogo. De volta à frente, ele aceita o controle sem esperar a conferência de 2 s.

**Alternativas recusadas.** Ouvir as janelas do Playnite por evento do Windows (só cobre a causa conhecida); tratar na
extensão (pega a ativação na hora, mas depende de atualizar a extensão em cada PC); pedir para desligar a atualização da
biblioteca ao abrir (muda o Playnite da pessoa e não cobre outras janelas).
