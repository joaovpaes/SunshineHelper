# 0034. Transições sem Windows: cortina do app; Playnite e launchers configurados pelo app só durante a sessão, com reversão

- Status: aceita (a parte da cortina, E23; o autor aceitou os tempos em 2026-12-12, PR #414). Playnite por sessão: feito no E12 (ADR 0035)
- Data: 2026-12-11
- Marco: 0.2 (E12, E23 a E25)
- Relacionados: 0035 (extensão em C#), 0057 (launchers), 0050 (vários monitores), 0060 (cartões da cortina), P2, P8

## Contexto (seção 11.1 do plano da adaptação)

Hoje o Windows aparece ao conectar (troca de resolução e HDR), ao iniciar um jogo (o Playnite se minimiza e o launcher
surge com a barra de tarefas) e ao fechar (o jogo some antes de o Playnite voltar). **Princípio:** o usuário não
configura nada por jogo nem por launcher; o app faz tudo e desfaz no fim (P2, P8).

**Playnite por sessão (E12, pela extensão em C#):**

| Ajuste | Durante a sessão | No fim |
|---|---|---|
| Não minimizar ao iniciar o jogo (modo tela cheia) | desligado | valor original |
| Restaurar a janela ao fechar o jogo | ligado | valor original |
| Fechar os launchers ao fim de cada jogo | desligado | valor original |
| Música de fundo | silenciada | valor original |

- Avisos da extensão para o app: "jogo iniciando" (no clique em Jogar, antes de o Playnite sair da tela, com origem,
  pasta de instalação e capa), "início cancelado" e "jogo parou". O spike S2 confere no SDK os nomes das opções e se
  podem mudar com o Playnite aberto; o que não puder vira ajuste com o Playnite fechado, com backup.

**Cortina de transição (E23)**, componente da skill `sunrise-ds`:
- entra antes de qualquer janela mudar: início da sessão; "jogo iniciando"; fechar pelo overlay ou pelo combo View + Y;
  "jogo parou";
- sai só com o destino à frente e foco confirmado (cascata de foco do overlay); senão, após o limite de tempo, com aviso;
- enquanto ativa, janelas de launchers conhecidos que vierem à frente são minimizadas, nunca fechadas;
- launcher à frente por mais de alguns segundos (atualização, login): aviso; **A** mostra o launcher (a cortina volta
  sozinha), **B** continua esperando;
- jogo que não pega o foco sem o Playnite minimizar: registrar na matriz e, só para aquele jogo, deixar o Playnite
  minimizar, com a cortina cobrindo. Automático, sem configuração por jogo.

**Launchers silenciosos (E24; ADR 0057):** só o Steam abre em modo silencioso (`-silent`), uma vez, antes da escolha do
jogo; os previstos ficam desligados ("previsto, não testado"); o app Xbox só tem a cortina. Linha de log `launcher:`
com a origem do jogo e se uma janela de launcher ficou à frente. No fim, os launchers que o app abriu fecham de forma
graciosa e só depois de alguns minutos (sincronização de saves).

**Ambiente de sessão (E25)**, sem administrador e revertido pelo snapshot: barra de tarefas com ocultar automático;
janela de fundo preta do próprio app atrás de tudo (não troca o papel de parede, some se o app cair); Não perturbe
(sem jeito oficial: estudo prático no E25).

## Decisão

A parte do Playnite por sessão foi feita no E12 (adendos do ADR 0035). Launchers silenciosos (E24) e ambiente de sessão
(E25) esperam o S3. **Cortina (E23), decidida em 2026-12-11:**

1. **Regra pura** `Domain/Transitions/CurtainRule.cs` (máquina de estados; o instante e o que está à frente entram como
   parâmetro; o serviço faz as ações). Fases: oculta → cobrindo → (atenção ↔ recolhida) → oculta.
2. **Tipos e destino:** conexão (início da sessão), fechar (overlay ou View + Y) e jogo parou sem pedido → destino
   Playnite; iniciar (aviso "jogo iniciando") → destino jogo. O nome, a pasta e a origem do aviso servem só para mostrar
   e achar a janela do jogo, nunca para fechar, congelar ou proteger (ADR 0035).
3. **Saída:** o destino à frente, com foco, em 2 leituras seguidas (o serviço lê a cada 250 ms, só com a cortina na
   tela); fade de 320 ms (`Motion.Slow`).
4. **Limites:** conexão 60 s (cobre o teto de 55 s de aplicar o perfil), iniciar 60 s (S1: até 9 s de launcher antes do
   jogo), fechar e jogo parou 15 s, volta ao Playnite 15 s. Estourou: sai com aviso. Iniciar sem janela até o limite, ou
   "início cancelado", vira **volta ao Playnite** (foco no Playnite; com aviso só no limite).
5. **Launchers:** janela de launcher conhecido à frente é minimizada (nunca fechada). Se continuar voltando por 8 s
   (some por mais de 2 s = recomeça a contagem), aparece o aviso de atenção e o app para de minimizar: **A** recolhe a
   cortina (sem limite enquanto recolhida) e ela volta sozinha quando o launcher sai da frente, ou termina se o jogo
   pegar a frente; **B** continua esperando e não pergunta de novo nessa transição. O mesmo aviso pergunta sobre o jogo que recebeu o
   pedido de fechar e continua aberto, ou que travou sem janela (CE1b e CE1c, ADR 0016, adendo 14).
6. **Fim da transmissão** ou interruptor desligado: a cortina sai na hora, sem aviso.
7. **Interruptor** `transitions.curtain` (lançamento, desligado) entra com a ligação (E23c), não antes.
8. **Divisão:** E23a regra; E23b janela e cartões gerados (aprovação visual); E23c ligação; E23d launchers e aviso;
   E23e capas com cache (ADR 0060). Depois do S3: arte do launcher (fonte 2) e "jogo que não pega o foco".

### Adendo E23c (ligação, 2026-12-12)
- `Application/Transitions/CurtainService.cs` usa só peças que já existiam (leitor de janelas, busca de processos,
  `PauseTargetResolver`, serviço de fechar jogo). Nada é fechado, minimizado ou pausado por ele; só traz o Playnite à frente.
- **Jogo à frente:** processo da pasta de instalação do aviso, ou o jogo que o registro da extensão aponta. **Programa de
  loja nunca é o jogo** (`KnownLaunchers`): o registro pode apontar para ele.
- **Jogo em janela** que não cobre a tela só conta depois de 5 s à frente: há jogo que abre em janela por uns 2 s antes da
  tela cheia.
- **Playnite em tela cheia** só conta quando a janela cobre a tela (a imagem de abertura dele é uma janela pequena).
- **Fechar jogo:** a cortina entra de uma vez, sem o escurecimento gradual, e o pedido de fechar espera por isso (o jogo
  some em menos tempo que o escurecimento).
- **Jogo que não fechou** (pede confirmação, por exemplo salvar): a cortina sai na hora, para a pessoa ver a pergunta.
- **"Jogo parou" com o Playnite já à frente:** não entra cortina (não há o que cobrir).
- **Fim da sessão:** a cortina sai quando o `session-end` é respondido. "Restaurar agora" também a tira.
- Aviso do Playnite com mais de 10 s é ignorado. Sem nome de launcher nas configurações, vale `Playnite.FullscreenApp`.
- **Saída ao fechar:** se o Playnite abriu o jogo, a cortina só sai depois do aviso "jogo parou" mais 1,5 s: antes
  disso ele ainda mostra a tela "em execução".
- **Fluidez (requisito do João, 2026-12-12):** as animações seguem a taxa de atualização da tela (mínimo 60), sem teto de
  30 quadros; custo só com a cortina na tela.
- **Teste no AP4 (2026-12-12):** conexão e JR1 a JR4 (abrir, fechar e sair pelo menu do jogo) sem área de trabalho
  visível, depois das quatro regras acima (achadas no próprio teste). Reteste no mesmo dia: 180 quadros por segundo num
  monitor de 180 Hz (quedas curtas enquanto o jogo carrega); ao fechar JR3 e JR4, sem a tela "em execução".
- **Limite conhecido:** transmissão de um app do Sunshine sem Playnite (área de trabalho) deixa a cortina até o limite de
  60 s, com aviso. O pedido do Trigger não diz qual app é; rever antes de o interruptor vir ligado. **Revisto
  (2026-12-22, decisão do autor):** só acontece se os comandos do Trigger estiverem também no atalho desse app, e isso é
  configuração errada; eles vão só no atalho que abre o Playnite. Nada muda no código.

### Adendo E23d (launchers e aviso, 2026-12-12)
- **Minimizar:** janela de loja conhecida à frente é minimizada sem esperar o programa (`ShowWindowAsync`); nunca fechada.
  Loja aberta como administrador recusa: fica no log e o aviso de atenção aparece do mesmo jeito. Log `curtain#6304`,
  uma linha por visita. Ao conectar, fechar ou voltar, o app traz o Playnite de volta: o Windows dá o foco à próxima
  janela, não a ele, e recusa o pedido simples de um app em segundo plano; a cortina usa a cascata de foco do overlay
  (achados no AP4).
- **Aviso (tela 38 do protótipo):** **A** e **B** lidos do controle só enquanto o aviso está na tela; botão já apertado
  quando ele aparece não responde. O controle continua chegando aos outros programas, como sempre.
- **Recolhida (tela 39):** etiqueta pequena embaixo, sem foco e sem clique. A cortina só volta quando a loja não é vista
  por 2 s (o mesmo tempo da decisão 5): a loja troca de janela enquanto trabalha.
- Fora da abertura de jogo, o texto do aviso não fala "antes de abrir o jogo".

### Adendo E23e (capas, 2026-12-12)
- **Fontes feitas:** 1 (capa do Playnite), 3 (ícone do programa do jogo) e 4 (cartão gerado). A 2 (arte do launcher) espera
  o S3. Log `curtain#6305`: `capa: playnite | icone | gerada`, nunca o caminho.
- **Ícone:** o programa do jogo só é conhecido com ele aberto. Ao abrir um jogo sem capa, o app guarda o ícone quando o
  jogo chega à frente; vale na vez seguinte (e no fechar, se o processo estiver à mão). Jogo como administrador não dá o
  ícone: cartão gerado.
- **Cache:** `cache\capas` na pasta de dados (JPEG 480 × 640 da capa; PNG do ícone, que tem transparência), limite de
  50 MB, apagável a qualquer hora. Espera de no máximo 150 ms; o que atrasa fica pronto para a próxima.
- **Sem preparo antecipado:** a seção 38.3 do plano previa preparar as capas recentes ao iniciar a sessão. A cópia já fica
  no disco desde o primeiro uso, e o app não guarda lista de jogos nem os caminhos originais.

### Adendo E23-LOJA-QUIETA (opção A, 2026-12-12)
- **Problema:** loja minimizada que não volta à frente nunca completava os 8 s da decisão 5; um login parado ficava
  escondido até o limite (visto no AP4 com a Steam voltando a cada 4 s).
- **Regra:** só num início de jogo, se passaram **20 s** sem o jogo e uma janela de loja foi minimizada nessa transição, a
  cortina faz a pergunta **A/B** mesmo sem loja à frente. A pergunta fica até a resposta, o jogo chegar ou o limite.
- **A** recolhe a cortina e **restaura** a janela que foi minimizada (a loja conta como vista por 2 s, para a janela ter
  tempo de aparecer). **B** continua esperando e não pergunta de novo. Loja que sai sozinha depois do aviso dos 8 s não é
  perguntada outra vez.
- **Custo aceito:** jogo que demora mais de 20 s para abrir depois de uma loja minimizada também vê a pergunta.
- Log `curtain#6304`: `asking about <loja> (hidden, no game yet)` e `restored <loja>` ou `could not restore <loja>`.

### Adendo E24 (launchers silenciosos, 2026-12-12)
- **Catálogo** (`D/Launcher/LauncherCatalog`, da matriz do S3): por launcher, estado (testado ou previsto), classe,
  parâmetro silencioso e saída graciosa. Só o Steam tem os dois (`-silent` e `-shutdown`) e só ele liga por padrão.
  EA (`--silent`) e Battle.net (`--autostarted`) guardam o parâmetro relatado para quem quiser ligar; app Xbox, GOG (o
  parâmetro relatado abre um jogo, não o launcher), Ubisoft e Epic não têm parâmetro e **nunca** são abertos pelo app.
- **Escolha:** `launcher.silentOpen` (mapa id → ligado). Sem a chave, vale o padrão do catálogo; chave desconhecida é
  ignorada. Seção opcional, sem mudar `schemaVersion`. Não se confunde com `launcher.processNames` (ADR 0008), que
  encerra processos: os launchers do E24 nunca são encerrados.
- **Abrir:** no início da sessão, só os ligados, instalados (caminho no registro, só leitura) e fechados; sem esperar o
  launcher (P3). Launcher que a pessoa já tinha aberto nunca é tocado. A biblioteca do Playnite não entra na detecção:
  a origem do jogo já chega no aviso da extensão e vai para a linha `launcher:` do log.
- **Fechar:** só os que o app abriu, **5 min** depois do fim da sessão (saves na nuvem), **só pela saída graciosa** do
  próprio launcher (Steam `-shutdown`). Sem saída graciosa conhecida, fica aberto e o log diz. Sessão nova antes do
  prazo assume o launcher e o fecha no fim dela; launcher que a pessoa fechou sai da lista. Se o app cair, a pendência
  gravada em disco é cumprida no próximo início, sem sessão ativa.
- **Ajustes do E24b:** desconectar sem sair não agenda o fechamento (o jogo pode continuar aberto para o `/resume`); o
  launcher segue anotado como do app e é agendado quando vier o "Sair do Jogo", mesmo sem sessão aberta, ou no fim
  da próxima sessão. Com um jogo da Steam rodando
  (`RunningAppID`), o fechamento espera mais 5 min. O app só fecha se o processo ainda for o mesmo que ele abriu.
- **Linha do jogo (E24c):** `launcher#6407: game from '<origem>'; launcher window in front: <nenhuma, `Steam x2` ou não
  observado>`, uma por jogo (fim, início cancelado ou fim da transmissão). Quem olha é a cortina, enquanto está no ar:
  com `transitions.curtain` desligado, ou sem ter visto o início do jogo, sai `not watched`, nunca `none`.
- **Tela:** o protótipo não tem a seção "Geral › Launchers"; decisão do autor (2026-12-12, opção A): o E24 sai sem tela,
  com o padrão do catálogo; a tela espera a página no protótipo.
- **Divisão:** E24a catálogo e regras; E24b detecção, módulo de sessão, fechamento adiado e interruptor
  `transitions.silentLaunchers` (desligado); E24c linha `launcher:`; E24d tela, depois do protótipo.
- **Lojas novas e tela (E24d, 2026-12-22):** mais seis lojas previstas e a pergunta imediata para a loja que espera o
  "Jogar" (adendo do ADR 0057). Tela aprovada pelo autor: cartão próprio "Lojas de jogos" em Geral › Mais opções, com a
  chave principal e uma linha por loja. Só as lojas com modo silencioso têm chave e são procuradas no PC; com a chave
  principal desligada, as linhas ficam apagadas e guardam a escolha.

### Adendo E25 (ambiente de sessão, 2026-12-12)
- **Barra de tarefas (E25a):** módulo `session-taskbar` do snapshot (ordem 8), pelo pedido documentado da barra
  (`ABM_GETSTATE`/`ABM_SETSTATE`), sem administrador. Capture lê o "ocultar automaticamente"; Apply liga só se estava
  desligado; Revert desliga só se o snapshot diz que estava desligado **e** ainda está ligado (quem mudou durante a
  sessão é respeitado). O Windows guarda a opção depois de reiniciar (`SurvivesReboot`): depois de uma queda, o snapshot
  devolve no próximo login (R3, ADR 0045). Sem Explorer, nada muda. Interruptor `transitions.hideTaskbar` (desligado).
  Log `taskbar#6501` (ligou/desligou) e `#6502` (o Windows recusou devolver).
  **Correção (2026-12-22, D-BARRA-TROCA-NO-MEIO):** trocar resolução, HDR ou FPS no overlay aplica todos os módulos de
  novo. Com a barra já oculta, este respondia "nada a fazer", e no meio da sessão isso quer dizer "devolva": a barra voltava.
  Agora ele lembra que foi a sessão que a ocultou e responde "mudou"; ela só volta no fim.
- **Fundo preto (E25b):** janela preta do app logo acima da área de trabalho (não no fundo de tudo, onde a área de
  trabalho a cobriria), sem foco, fora da barra e do Alt+Tab, cobrindo a tela principal e acompanhando a resolução; some
  com o app. Interruptor próprio. A posição na pilha de janelas só se prova no AP4.
  **Feito (E25b):** módulo `session-backdrop` do snapshot (ordem 9, não sobrevive ao reinício: a janela some com o app),
  interruptor `transitions.blackBackdrop` (desligado). A janela vai para trás da que está logo acima da área de trabalho
  (`Progman`) antes de aparecer, e recusa qualquer outra mudança de posição na pilha (`WM_WINDOWPOSCHANGING`), para nunca
  passar à frente do jogo. O clique não atravessa: assim não chega a um ícone escondido da área de trabalho. Desligar o
  interruptor no meio da sessão vale na próxima; o fim da sessão sempre tira a janela. Log `backdrop#6503`.
- **Teste no AP4 (2026-12-12, E25a e E25b juntos):** ao conectar, a barra passou a se ocultar e a janela preta (2560 × 1440)
  ficou logo acima da área de trabalho, atrás de todas as outras; o Playnite seguiu à frente e com o foco, também depois
  de minimizado e restaurado. Ao sair do jogo pelo Moonlight, a janela sumiu e a barra voltou como estava.
- **Não perturbe (decisão do autor, 2026-12-12, opção A):** sem meio oficial para um app ligar, o app não mexe. No
  E25c ele só lê a regra automática do Windows "ao jogar um jogo" e escreve no log se está ligada (P8: detectar nunca
  altera).
  **Feito (E25c):** o registro da regra (`CloudStore`, `quietmomentgame`) não é documentado. Prova no PC (2026-12-12,
  Windows 11 build 26300): desmarcar e marcar a caixa em Configurações muda o campo "ligado" do registro; sem toque, o
  registro é o padrão (marcada). O app lê no início da sessão e escreve ligada, ligada (padrão), desligada ou
  desconhecida (`dnd#6504`). Formato que mude vira "desconhecida", nunca um palpite. Sem interruptor: não muda nada.
- **Divisão:** E25a barra; E25b fundo preto; E25c leitura do Não perturbe.

### Adendo E23-CORTINA-DIALOGO (pergunta na frente, 2026-12-13, decisão do autor: opção A)
- **Problema (AP4, 2026-12-12):** a cortina de conexão cobriu por 60 s a pergunta de modo seguro do Playnite (sobra do
  `safestart.flag`, ADR 0062 adendo 9, interruptor desligado). A pergunta é uma janela pequena do próprio Playnite, que
  não conta como "Playnite pronto"; ninguém no tablet via o que responder.
- **Prova no PC (2026-12-13, Playnite 10):** com a marca criada, a pergunta é a caixa padrão do Windows (classe
  `#32770`, título "Startup Error") e tem o foco; a imagem de abertura é outra classe (`SplashScreen`).
- **Decisão:** em qualquer tipo, uma caixa `#32770` à frente que não seja de loja conhecida faz a cortina sair na hora,
  sem aviso (como no jogo que não fechou): alguém precisa responder. Loja conhecida segue o caminho das lojas (minimizar
  e perguntar A/B). Com a cortina recolhida, a transição termina e ela não volta.
- **Registro:** `curtain#6302` diz "a window asks something (<programa>)"; o `curtain#6303` do limite passa a dizer o
  programa à frente (só o nome do programa, nunca o título, que pode trazer o nome do usuário; P11).
- **Custo aceito:** depois de responder, a pessoa vê o Playnite terminar de abrir sem cortina. Caixa de pergunta que não
  use a classe padrão (feita pelo próprio programa) continua coberta até o limite; o registro novo diz qual foi.

### Adendo E23-CORTINA-RETOMADA (volta a uma transmissão pausada, 2026-12-14)
- **Problema (relato do autor; `app.log` de 2026-12-14):** ao voltar a uma transmissão pausada com o jogo aberto, a
  cortina de conexão só esperava o Playnite. Quem está à frente é o jogo, então ela ficava até o limite de 60 s, com o
  som do jogo já tocando.
- **Decisão:** na cortina de conexão, depois que a sessão foi aplicada, o jogo em execução à frente também conta como
  alvo (mesma regra do início de jogo: tela cheia na hora; em janela, depois de 5 s; loja conhecida nunca conta).
- **Registro:** `curtain#6302` diz "the running game is in front".

### Adendo D-CORTINA-SAIDA-PELO-JOGO (sair pelo menu do jogo, 2026-12-15, decisão do autor: opção A)
- **Problema (`app.log` de 2026-12-15; teste no AP4, caso 15, JR1, JR3, JR4 e JR6):** sair pelo menu do próprio jogo não
  mostrava a cortina. A janela do jogo some, o Windows põe o Playnite à frente (tela "em execução") e só depois o Playnite
  manda "jogo parou"; com o Playnite já à frente, a regra do E23c ("jogo parou com o Playnite já à frente: não entra
  cortina") nunca deixava a cortina entrar.
- **Decisão:** o app ouve a janela do jogo sumir (esconder ou destruir) por um gancho de eventos do Windows
  (`IGameWindowWatch`, só leitura, custo zero enquanto a janela fica; P13). O gancho é armado quando a cortina de iniciar
  (ou de retomada) sai com o jogo à frente, e desarmado ao pedir para fechar, em qualquer aviso do Playnite e no fim da
  transmissão. Quando a janela some **e outra janela está à frente** (um jogo que esconde uma janela e mantém outra à
  frente continua rodando), entra a cortina "jogo parou".
- **Saída:** igual à de fechar: Playnite em tela cheia à frente, **depois** do aviso "jogo parou" mais 1,5 s (antes disso
  ele ainda mostra "em execução"). O aviso que chega depois da janela não redesenha a cortina. Limite próprio de 45 s
  (`CurtainTimings.GameEnded`): o processo ainda pode viver uns 30 s (D-JOGO-PRESO-APOS-SAIR); estourou, sai com aviso.
- **Registro:** `curtain#6307` "game window gone; in front: <programa>".
- **Limite conhecido:** jogo que já estava aberto quando a transmissão começou e nunca passou pela cortina de iniciar ou de
  retomada não tem a janela vigiada (segue o comportamento anterior). Jogo de administrador: o gancho de um programa sem
  administrador pode não receber o evento; **provar no AP4 com o JR2**. Provado pelo `app.log` de 2026-12-18 21:54:31
  (JR2 como administrador: `curtain#6307` e a cortina "jogo parou").

### Adendo D-CORTINA-FECHAR-DEMORADO (jogo que demora a sair, 2026-12-16, decisão do autor: opção A)
- **Problema (`app.log` de 2026-12-16):** o Khazan sai cerca de 30 s depois do pedido; a cortina de fechar saía aos 5 s
  ("o jogo não fechou") e voltava como "jogo parou", já com o Playnite à vista.
- **Decisão:** pedido feito e jogo ainda aberto: a cortina fica até o jogo sair, no máximo 45 s desde o pedido
  (`CurtainTimings.CloseLinger`), e sai antes se uma caixa de pergunta do Windows vier à frente. O aviso "segure de novo
  para encerrar" é levado para cima da cortina. Pedido recusado ou encerramento que falhou: sai na hora, como antes.
- **Risco aceito:** uma pergunta desenhada dentro do jogo fica coberta até o limite.
- **Também (D-CORTINA-SAIDA-APARECE-PLAYNITE):** a cortina "jogo parou" entra de uma vez, sem transição, como a de
  fechar: com o esmaecer de 320 ms o Playnite aparecia através dela.

### Adendo PV14 (ambiente de sessão só na transmissão do Playnite, 2026-12-21, decisão do autor: opção A)
- **Problema (D-SESSAO-APP-DESKTOP):** barra de tarefas (E25a), fundo preto (E25b) e mouse escondido (I41, ADR 0066)
  valiam em toda transmissão, também no app Desktop do Sunshine; com tudo ligado de fábrica (PV0), o Desktop ficaria sem
  mouse e com os ícones cobertos.
- **Decisão:** os três só agem na transmissão do app que o Sunshine abre **pelo porteiro** (`SunshineHelper.LaunchWait.exe`
  no campo `cmd` do app, ADR 0062). O Trigger manda `SUNSHINE_APP_NAME` (comprovado na Fase 0,
  `docs/historico/fase0-resultados.md`); o app procura esse nome no `apps.json` da pasta do log do Sunshine e confere o
  comando (`LaunchWaitApps`, regra pura). Sem nome, sem arquivo, arquivo estranho ou app sem porteiro: nada se esconde.
- **Fato da sessão, não do perfil:** gravado no snapshot junto com o pedido do cliente (`ClientRequest.GatedApp`); a troca
  de perfil no meio da sessão o lê de lá, nunca do ambiente montado pelo overlay.
- **Mouse:** o Capture continua anotando se o fim deve recarregar os ponteiros; a linha "Mouse" do overlay só acende
  quando o Apply escondeu. O Apply também só esconde se o Capture desta sessão anotou (fecha a brecha de ligar o
  interruptor no meio da sessão).
- **Registro:** `channel#1009` "streamed app: named <sim/não>, opens through the gate <sim/não>" (nunca o nome do app).
- **Custo aceito:** quem usa o Playnite sem o porteiro perde os três recursos até configurar o porteiro. App renomeado no
  Sunshine durante a transmissão vale na próxima.
- **Correção (2026-12-22):** o problema acima não vale "em toda transmissão". Um app do Sunshine sem os comandos do Trigger
  no próprio atalho não aciona o app. O adendo fica como proteção para quem os puser também em outro atalho.
- **Correção (D-RETOMADA-SEM-FUNDO, 2026-12-22):** a retomada nasce do log do Sunshine, que não diz o nome do app; sem nome,
  os três recursos ficavam desligados depois de pausar e voltar. Agora a pausa guarda se era a transmissão do Playnite, e a
  retomada vale o que ela guardou, em qualquer aparelho. Início novo ou transmissão encerrada não herdam. O `channel#1009`
  ganhou "resumed <sim/não>".

### Ajuste D-CORTINA-FECHAR-APOS-RETOMADA (fechar o jogo depois de retomar, 2026-12-22)
- **Problema (`app.log` de 2026-12-16 a 2026-12-21):** nos 43 fechamentos feitos depois de pausar e retomar a transmissão
  com o jogo aberto, a cortina saiu antes do aviso "jogo parou" (de 0,7 a 31 s antes), e aparecia a tela "em execução" do
  Playnite. Nos 64 feitos na mesma transmissão em que o jogo abriu, ela esperou.
- **Causa:** o app só sabia que o Playnite estava com um jogo pelo aviso "jogo iniciando", e o fim da transmissão apaga
  essa lembrança.
- **Ajuste, sem regra nova (a saída do adendo E23c passa a valer também depois da retomada):** ao começar a transmissão, o
  app lê o registro da extensão (`IPlayniteGameSignal`, a mesma leitura do mudo e do "Encerrar sessão"). Registro deixado
  por um Playnite que já fechou não conta.
- **Também:** a janela do Playnite que some com esse jogo aberto deixa de ser tomada pelo fim da transmissão (I43c).
- **Registro:** `curtain#6306` "the stream starts with a game open in Playnite".
- **Custo aceito:** com o Playnite preso em "em execução" (D-PLAYNITE-PRESO-EM-EXECUCAO), a cortina de fechar vai até o
  limite também depois de uma retomada, como já ia sem ela.

### Adendo D-CORTINA-JANELA-NA-FRENTE (janela que o jogo fechado deixa, 2026-12-22, decisão do autor: opção A)
- **Problema (`app.log`, log do Playnite e Eventos do Windows de 2026-12-21):** um jogo da loja Xbox caiu ao receber o
  pedido de fechar e saiu 13 s depois; o relatório de erro dele (`CrashReportClient`) ficou na frente. A cortina foi até o
  limite de 45 s e, ao sair, mostrou esse relatório. Foram 2 casos em 199 cortinas de fechar (o outro, sem janela na frente).
- **Duas causas:**
  1. O jogo que sai depois da espera do fechar não avisava a cortina. O Playnite era pedido uma vez só, do jeito simples, e
     o Windows recusou.
  2. O Playnite vigia a **pasta** do jogo, e o relatório de erro mora nela: com ele aberto, o "jogo parou" nunca chega, e a
     cortina o esperava mesmo com o Playnite à frente.
- **Decisão:** quando o jogo pedido para fechar sai, o Playnite é pedido à frente com a cascata do E23d, de novo a cada 1 s
  (`CurtainTimings.AskAgain`) enquanto outra janela estiver na frente. O "jogo parou" é esperado por até 8 s
  (`CurtainTimings.StoppedNotice`; em 163 medidas, o mais lento levou 7,4 s). Depois disso basta o Playnite em tela cheia à
  frente. O limite passa a ser de 15 s desde a saída do jogo, nunca além do limite do pedido.
- **Nada é fechado nem minimizado.** A janela que o jogo deixou fica aberta atrás do Playnite, e a pessoa a fecha pelo
  overlay › Janelas. Descartado: o app fechar essa janela (opção B), porque a pasta do aviso nunca serve para fechar
  (ADR 0035).
- **Fora da linha da tela:** um pedido de foco recusado leva ~0,3 s e parava a animação da cortina. Agora ele corre à
  parte, um de cada vez.
- **Registro:** `curtain#6308` "asked Playnite to the front again; in front: <programa>", uma linha por transição, e
  `curtain#6302` "left: Playnite is in front but never said the game stopped".
- **Custo aceito:** até a pessoa fechar aquela janela, o Playnite pode seguir mostrando o jogo "em execução".
- **Limites conhecidos:** o app acompanha a saída por 20 s desde o pedido; jogo que demora mais do que isso **e** deixa uma
  janela segue até os 45 s. Jogo que cai sozinho, sem pedido de fechar, não muda (pode estar reiniciando). Se o Windows
  recusar sempre, a cortina sai aos 15 s com o aviso de hoje.

### Adendo CE2 (2026-12-24, aceito pelo autor: opção A): toda cortina com saída escrita
- **Problema (D-LOJA-FECHADA-CORTINA; `app.log` de 2026-12-23):** a pessoa apertou A para ver a loja, saiu dela sem abrir o jogo, e a
  cortina voltou sem nenhuma saída na tela. O limite era de mais 60 s; só o atalho do overlay respondia.
- **Medido (`app.log` de 2026-12-12 a 12-24), só as cortinas que saíram com o destino à frente:**

  | Cortina | Quantas | 95% até | Mais lenta | Passaram de 15 s |
  |---|---|---|---|---|
  | Conectar | 561 | 13,0 s | 25,9 s | 16 |
  | Iniciar jogo | 401 | 15,1 s | 33,9 s | 23 |
  | Fechar jogo | 271 | 8,2 s | 33,3 s | 5 |
  | Jogo que saiu sozinho | 70 | 32,0 s | 37,0 s | 16 |

- **Decisão:**
  1. **Aos 15 s**, o aviso da tela 38 mostra a saída no rodapé, no botão **B**. Esperar não pede botão nenhum.

     | Cortina | B | O que acontece |
     |---|---|---|
     | Iniciar jogo | Voltar ao Playnite | conta como início cancelado; nada é fechado |
     | Fechar jogo, jogo que saiu | Voltar ao Playnite | o jogo segue saindo por trás; a conta do CE1 continua |
     | Conectar | Ver a tela | a cortina sai; o perfil continua sendo aplicado |

  2. **Loja pedindo atenção:** a mesma barra, com **A** "Mostrar" a loja. **B passa a ser "Voltar ao Playnite"**; "Continuar esperando" deixa
     de ser um botão. A loja escondida é perguntada aos 15 s, não mais aos 20 s, para a barra não mudar duas vezes.
  3. **Loja que sai da frente depois do A:** a cortina volta já com a saída na tela. Sem jogo em 30 s, volta sozinha ao Playnite (só 1 dos
     401 inícios passou disso).
  4. **A pergunta do CE1** (jogo que não fecha) toma o lugar desta barra.
  5. **Overlay aberto:** a cortina não ouve o controle (D-CORTINA-RESPONDE-NO-OVERLAY). Botão já apertado quando a barra aparece, ou no
     primeiro segundo dela, não responde, como no CE1.
  6. **Retomada (D-CORTINA-SEM-CAPA-RETOMADA):** com um jogo aberto no Playnite, o nome, a loja, a pasta e a capa dele vêm do registro da extensão.
- **Detalhes (CE2b):**
  - Na cortina de fechar, a saída aparece aos **18 s**: a pergunta do CE1 chega até 2 s depois dos 15 s dela, e assim uma barra não pisca antes da
    outra.
  - "Ver a tela" também mostra o ponteiro do mouse, como na pergunta do Windows: o que está na tela pode pedir uma resposta que o controle não dá.
    Ele se esconde de novo na próxima cortina.
  - Com a saída na tela, a cortina segue o trabalho: minimiza loja que apareça, pergunta sobre ela e sai quando o destino chega à frente.
  - O jogo que abre atrás da cortina também recebe o botão, como no CE1. Por isso, nada que feche ou encerre fica no B.
- **Detalhes (CE2c):**
  - Os 30 s valem só para o início de um jogo, contados de quando a cortina volta. Nas outras cortinas, o limite de antes recomeça.
  - Aos 30 s aparece o cartão "A cortina saiu", como em todo limite. A loja que voltar à frente nesse tempo é minimizada, sem nova pergunta.
  - Prova no aparelho: `tools/tablet_e2e.ps1 -Only saida` (sem jogo; precisa do interruptor ligado).
- **Mudou do plano:** "loja fechada" não volta na hora. Loja que a pessoa fechou e loja que se escondeu porque o jogo vai abrir são iguais vistas
  de fora: em 2026-12-23 08:25 a Steam sumiu e o jogo apareceu 0,5 s depois de a cortina voltar.
- **Ficam de fora:** "Encerrando a sessão" e "Playnite saiu" (CE3) e "Voltando ao Playnite" (0,7 s no máximo; limite de 15 s).
- **O Playnite segue achando que o jogo está abrindo.** O kit oficial de extensões não cancela o monitoramento; a função existe
  (`GamesEditor.CancelGameMonitoring`, Playnite 10.67), mas é interna. Não é usada: não é meio oficial (P5) e, se o jogo abrisse depois, o
  Playnite não o acompanharia. Ao escolher o mesmo jogo, o Playnite pergunta se cancela; com Sim, ele fica livre.
- **Interruptor** desligado na primeira preview para os itens 1 a 4; 5 e 6 são consertos, sem interruptor.
- **Descartado (opção B):** três botões na loja, com "Continuar esperando" no B e a saída no Y. A saída mudaria de lugar entre as cortinas.
- **Riscos aceitos:** quem apertar B por hábito volta ao Playnite, sem fechar nada. Jogo que abre depois de "Voltar ao Playnite" aparece por cima
  dele, sem cortina, e a janela dele não é vigiada. "Ver a tela" pode mostrar o Windows: a pessoa escolheu.
- **PRs:** CE2a (itens 5 e 6), CE2b (itens 1, 2 e 4) e CE2c (item 3).

### Nota do spike S1 (2026-12-09)
Cortina × JR1 a JR4 feito pelo teste automatizado no AP4 (`docs/plano/s1-resultado.md`): nenhum dos 4 usa tela cheia
exclusiva (só sem borda); a cortina sem ativação e sem clique nunca tomou o foco (755 amostras) e o jogo chegou à frente;
JR3 e JR4 mostram janelas de launcher à frente por vários segundos, que a cortina deve cobrir minimizando-as. Pendente:
se a cortina aparece no vídeo do Moonlight (E23).

### Nota do spike S2 (2026-12-10): opções do Playnite 10.67 (lido do SDK e do `Playnite.dll` instalado)

| Ajuste do plano | Onde existe no Playnite | Pelo SDK público? |
|---|---|---|
| Música de fundo | `IFullscreenSettingsAPI.IsMusicMuted` (leitura e escrita) | **Sim** |
| Não minimizar ao iniciar o jogo | `FullscreenSettings.MinimizeAfterGameStartup` (`fullscreenConfig.json`) | **Não**: só na classe pública `Playnite.FullscreenSettings`, com escrita |
| Restaurar a janela ao fechar o jogo | `PlayniteSettings.AfterGameClose` (`config.json`): `None`=0, `Restore`=1, `RestoreOnlyFromUI`=2, `Exit`=3 | **Não**: só em `Playnite.PlayniteSettings` |
| Fechar os launchers ao fim do jogo | `PlayniteSettings.ClientAutoShutdown` (`ShutdownClients`, `GraceTimeout`, `MinimalSessionTime`, `ShutdownPlugins`) | **Não** |

- `IPlayniteSettingsAPI` (o que a extensão recebe) só tem **leitura** dessas opções; as classes concretas são públicas,
  então a extensão em C# alcança o objeto vivo por conversão de tipo (`PlayniteApi.ApplicationSettings as PlayniteSettings`,
  `.Fullscreen`). Sem o SDK, não há caminho oficial além do arquivo com o Playnite fechado.
- **Ainda sem prova no PC:** se mudar a propriedade com o Playnite aberto vale já no próximo jogo (esperado: o Playnite
  lê a opção no evento de início e de fim do jogo) e se o Playnite regrava o valor original ao sair. Isso é o primeiro
  teste do E12; se falhar, vale a alternativa do plano (ajuste com o Playnite fechado, com backup).
- Risco aceito (P5): conversão para tipo interno amarra a extensão à versão do Playnite; E12 confere a versão em
  tempo de execução e, se o tipo mudar, não mexe em nada e registra no log.

### Nota do spike S3 (launchers, 2026-12-12)
Fichas em [`docs/matriz-launchers.md`](../matriz-launchers.md). Os cinco previstos ficam na classe **I** (tratados como o
app Xbox: só a cortina). Os dois itens da cortina que esperavam o S3 ficam **adiados até haver um caso real**:
- **Arte do launcher (fonte 2):** a arte existe no PC (Steam: capa vertical em 12 de 13 jogos instalados; jogos da loja
  da Microsoft: logo de 480 em 5 de 10 pacotes), mas só serviria quando o Playnite não tem capa.
- **Jogo que não pega o foco:** nenhum caso visto (S1 e E23c: os 4 jogos de referência pegaram o foco). Caso novo entra
  no `problemas.log` e reabre o item.

## Alternativas consideradas

- **Limite único para todos os tipos:** descartado; a conexão precisa cobrir o aplicar do perfil (até 55 s) e fechar
  não deve prender a pessoa por um minuto.
- **Sair na primeira leitura do destino:** descartado; no S1 o Playnite voltou à frente por um instante antes do jogo
  (JR4), e a cortina sairia cedo.
- **Fechar a janela do launcher:** proibido (P5 e "nada é fechado sem você pedir" do protótipo); só minimizar.
- **Perguntar de novo depois do B:** descartado; a pessoa já respondeu, e o limite de tempo encerra a espera.

## Consequências

Critério de saída do 0.2: conectar, iniciar e fechar cada um dos 4 jogos de referência (JR1 a JR4) 10 vezes sem o
Windows aparecer.
