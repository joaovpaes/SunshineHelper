# Mapa do código

Camada 2 da memória: ache a área e abra **só** os arquivos dela. São os arquivos de entrada, não a lista completa.

**Para ler pouco:** liste as áreas com `grep -n "^### " docs/MAPA-DO-CODIGO.md` e leia só a seção da sua. Toda seção tem a mesma ordem: arquivos, **Testes**,
**Antes de mexer** (ADR, skill e regra) e **Armadilhas**.

**Para manter:** peça nova, arquivo movido ou primeiro bom exemplo de uma receita entra aqui no mesmo PR. O `tools/checar_docs.py` (na CI) acusa caminho que
não existe e pasta de `src/` sem nenhuma entrada.

Camadas: `Domain` ← `Application` ← `Infrastructure` / `App`; `Trigger`, `LaunchWait` e `Elevated` são programas à parte; `Protocol` é compartilhado.

| Atalho | Pasta | O que mora nela |
|---|---|---|
| `D/` = `src/SunshineHelper.Domain/` | regras | decisões puras, sem Windows, sem arquivo, sem relógio |
| `A/` = `src/SunshineHelper.Application/` | serviços | juntam as regras e pedem as coisas do Windows por interfaces |
| `I/` = `src/SunshineHelper.Infrastructure/` | Windows | arquivos, processos, janelas, som, tela, RTSS, Playnite |
| `App/` = `src/SunshineHelper.App/` | telas | janelas e estilos; em `App/Services/`, quem cria as peças e as liga |
| `Tr/` = `src/SunshineHelper.Trigger/` | programa | o que o Sunshine chama no começo e no fim da transmissão |
| `LW/` = `src/SunshineHelper.LaunchWait/` | programa | o porteiro, que abre o Playnite |
| `El/` = `src/SunshineHelper.Elevated/` | programa | o único código que roda como administrador |
| `P/` = `src/SunshineHelper.Protocol/` | mensagens | o que esses programas e o app dizem um ao outro |

Nos testes, um projeto por camada: `D.T/` = `tests/SunshineHelper.Domain.Tests/` · `A.T/` = `tests/SunshineHelper.Application.Tests/` ·
`I.T/` = `tests/SunshineHelper.Infrastructure.Tests/` · `El.T/` = `tests/SunshineHelper.Elevated.Tests/` · `App.T/` = `tests/SunshineHelper.App.Tests/`.
Outros lugares: ADRs em `docs/adr/`; regras em `.claude/rules/` (por pasta) e `docs/regras/` (por tema); skills em `.claude/skills/`.

Dentro de uma camada, a pasta é o assunto, e o mesmo assunto tem o mesmo nome em todas (`A/Pause/`, `I/Pause/`, `A.T/Pause/`). `A/Controller/` lê o controle e
não conhece o overlay; o menu, as abas e o que ele mostra ficam em `A/Overlay/`.

## Sessão

### Estado da sessão na memória

- `D/Session/LiveSession.cs`: o registro, só com fatos: transmissão, jogo contado pelo Playnite, janela dele, pedido de fechar, etapa do "Encerrar sessão" e quem ainda segura a transmissão, loja
  vista pela cortina e o que o app mostra na tela
- `D/Session/LiveSessionRule.cs`: um método por acontecimento; o único lugar que diz quanto dura cada fato
- `A/Session/LiveSessionOwner.cs`: o dono, o único que troca o registro; linha `session#1010` a cada mudança
- `D/Session/ProcessIdentity.cs` e `D/Session/EndSessionStage.cs`: tipos que todas as camadas usam

**Testes:** `D.T/Session/LiveSession*Tests.cs`, `A.T/Session/LiveSessionOwnerTests.cs`, `A.T/Transitions/CurtainLiveSessionTests.cs`,
`A.T/CloseGame/CloseGameRequestTests.cs`, `App.T/Overlay/OverlayLiveSessionTests.cs`, `App.T/Rendering/NoticeLiveSessionTests.cs`,
`App.T/Architecture/OneLiveSessionTests.cs`
**Antes de mexer:** ADR 0069; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:**
- `null` é "não sei", nunca "não"; nada disso vai para o disco
- O dono não chama ninguém de volta (fechar o jogo espera a cortina, parado). Quem age confere o processo de novo
- O app cria um dono só, no `AppHost`. A cortina anota e lê; quem fecha o jogo só anota o pedido; cortina, overlay, aviso de fechar e aviso do controle anotam
  quando entram e saem da tela
- Uma janela nunca pergunta a outra o que está na tela: lê do dono (o teste de arquitetura acusa)

### Snapshot: mudar o PC e devolver

- `A/Session/SessionOrchestrator.cs`: guarda e aplica; `A/Session/SessionOrchestrator.Change.cs`: troca no meio da sessão;
  `A/Session/SessionOrchestrator.Restore.cs`: devolve
- `A/Session/IEnvironmentModule.cs`: o que cada peça do ambiente (tela, HDR, FPS…) implementa
- `D/Session/SessionSnapshot.cs`: o registro no disco (`streamStartedAt`: a retomada mantém o início, F-8); `I/Session/FileSessionSnapshotStore.cs` grava
- `D/Session/RecoveryDecider.cs`: o que devolver quando o app ou o PC caiu no meio
- `A/Session/SessionSummary.cs`: a linha de resumo no fim da sessão (M19c)

**Testes:** `A.T/Session/` (o motivo de cada falha no log, REF3: `A.T/Session/SessionOrchestratorFailureLogTests.cs`), `D.T/Session/`,
`App.T/Architecture/SilentCatchTests.cs`
**Antes de mexer:** ADRs 0002, 0010, 0011, 0013, 0018, 0023, 0045; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:**
- Toda mudança no PC passa por Capture/Apply/Revert (P2); HDR antes da resolução (0010); falha de um módulo vira aviso (0011)
- Erro pego no orquestrador ou no overlay deixa o motivo no log (`orchestrator#1011` a `#1015`) ou um comentário que o dispensa: o teste de arquitetura acusa (REF3)

### Trigger e canal

- `Tr/Program.cs`: o programa que o Sunshine chama; `P/TriggerRequest.cs` e `P/ProtocolJsonContext.cs`: a mensagem
- `I/Channel/NamedPipeChannelServer.cs`: o app escutando; `A/Channel/TriggerChannelHandler.cs`: recebe o pedido e responde no prazo. O que fazer com "começou" está
  em `A/Channel/TriggerChannelHandler.Start.cs`, e com "acabou" em `A/Channel/TriggerChannelHandler.End.cs`

**Testes:** `A.T/Channel/`, `I.T/Channel/`, `scripts/ci-smoke-published.ps1` (o programa publicado)
**Antes de mexer:** ADRs 0001, 0003; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** sai sempre 0 e respeita o orçamento (P3); NativeAOT sem reflexão

### Monitor do log do Sunshine

- `A/Monitoring/SunshineSessionMonitor.cs`, `A/Monitoring/SunshineProcessWatchdog.cs`, `D/Monitoring/SunshineLogLineParser.cs`,
  `I/Monitoring/SunshineLogFileSource.cs`
- Trigger sumido (ADR 0061): `A/Monitoring/MissingTriggerWatch.cs`, `D/Monitoring/TriggerCommandPaths.cs`, `I/Monitoring/TriggerFiles.cs`

**Testes:** `A.T/Monitoring/`, `D.T/Monitoring/`, `I.T/Monitoring/`, `tests/fixtures/sunshine/`
**Antes de mexer:** ADRs 0004, 0013, 0014, 0061; `sh-padroes-codigo`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** o formato do log muda entre versões do Sunshine; trecho novo em fixture sem dado sensível (P11)

## Overlay

### Overlay: abrir, agir e fechar

Uma peça por assunto (REF2); trabalho novo entra na peça do assunto, não na `OverlaySession`.

- `A/Overlay/OverlaySession.cs`: abre, fecha e reparte os botões entre as peças. **Exemplo de referência de serviço de aplicação com tomadas** (Q1c)
- `A/Overlay/IOverlayServices.cs`, `A/Overlay/IOverlayDesktop.cs`, `A/Overlay/IOverlayClock.cs`: as tomadas, o único caminho para o Windows
- `A/Overlay/OverlayOpening.cs`: a abertura, da janela na frente até o overlay na tela (Q2b: congela antes de mostrar)
- `A/Overlay/OverlayWarmUp.cs`: janela preparada no começo da transmissão (`overlay#2008`); `A/Overlay/StepTimes.cs`: tempo de cada etapa (`overlay#2007`)
- `A/Overlay/OverlayFocus.cs`: quem está na frente: pede, confere e devolve o foco, cala o Playnite; `A/Overlay/OverlayFrontService.cs` pede a frente pela tarefa
  de administrador; `A/Overlay/OverlayOpenReport.cs` é a linha da abertura no log; `I/Overlay/WindowsForegroundFocus.cs` fala com o Windows
- `A/Overlay/OverlayFreeze.cs`: a pausa do jogo enquanto o overlay está aberto. Foto do jogo congelado sob o véu (PV2): `A/Overlay/ScreenPicture.cs`,
  `I/Overlay/GdiScreenCopy.cs`. Jogo achado enquanto o combo é segurado (PV2): `A/Pause/PauseTargetResolver.cs` (`Prepare`), ligado no `AppHost`
- `A/Overlay/OverlayInputGate.cs`: o que os botões fazem; `A/Overlay/OverlayActionWatch.cs`: toda ação que segura os botões começa por ele, que os devolve se ela
  parar no meio (`overlay#2012`)
- `A/Overlay/OverlayPresenter.cs`: o que a tela mostra: janela, menu, nota e linha de estado
- `A/Overlay/OverlayStatusWatch.cs`: a olhada de 1 segundo na sessão; `A/Overlay/OverlayNowPlaying.cs`: o cartão do jogo (E27a)
- `A/Overlay/OverlaySessionChanges.cs`: trocar ajustes e "Restaurar agora", e a imagem do jogo congelado na tela nova (FL2); `A/Overlay/OverlayProfileSaving.cs`: "Salvar no perfil" e "Criar perfil" (I42; regra em
  `D/Session/DeviceProfileRule.cs`)
- `A/Overlay/OverlayFeatureRows.cs`: telemetria do RTSS (I32), aviso "RTSS fechado" (E27b, `I/Fps/RtssStartTask.cs`) e linha do mouse;
  `A/Overlay/RtssOsdModule.cs` (snapshot `rtss-osd`) com `I/Fps/RtssOsd.cs`
- `A/Overlay/OverlayWindowsTab.cs`: a aba Janelas e o Voltar ao Playnite (E19c-1); `A/Overlay/OverlayControlTab.cs`: gravar e salvar um combo;
  `A/Overlay/OverlayProblemTab.cs`: pacote e marcar problema
- `A/Overlay/OverlayLeaving.cs`: o que fecha o overlay antes de agir: fechar o jogo (E19c-2), encerrar a sessão e atalhos. Nos dois primeiros o jogo só volta a
  rodar com a janela fora da tela (`LeaveAsync` do `OverlaySession`, FL4)
- Encerrar a sessão (I43a): `A/CloseGame/EndSessionService.cs`, `I/Launcher/WindowsEndSessionPlaynite.cs`, aviso ao porteiro em `I/Launcher/LaunchWaitRelease.cs`;
  a cortina de saída (I43b) é o `CurtainKind.EndSession`
- O que segura a transmissão depois de o Playnite fechar (CE3): `D/Session/StreamLeftoverRule.cs` (a regra), `A/CloseGame/StreamLeftovers.cs` (pede, pergunta pela cortina e encerra),
  `I/Launcher/WindowsStreamGroup.cs` (lê a lista do porteiro). Quem sai pelo menu do Playnite (CE3c) chega pelo `ListenForClosed` do `LaunchWaitRelease`, ligado em
  `App/Services/AppHost.Running.cs`, ao `FollowPlayniteAsync` do `EndSessionService`

**Testes:** `App.T/Overlay/` (um arquivo por assunto, base `OverlayHostTest`), `App.T/Architecture/LayerTests.cs` (camadas, Q1),
`App.T/Architecture/HeldButtonsTests.cs` (ação que segura os botões), `App.T/Architecture/SleepingThreadTests.cs` (nada dorme na linha da tela, REF4)
**Antes de mexer:** ADRs 0015, 0018, 0019, 0021, 0023, 0029, 0030, 0068; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- As peças vivem com o app, não com cada abertura: valor de uma abertura volta ao início no `Begin`
- Nenhuma camada de `async` a mais no caminho de um `await`: cada uma é mais uma volta na fila da janela, e os testes não veem (REF2a)
- A resposta do Windows a um pedido de foco vem depois, com o overlay já vivo (REF4): ao usá-la, confira que a janela ainda é a mesma. Nada pode trabalhar contra
  a janela que a pessoa escolheu (`OverlayFocus.GivingFront`). Foco se diagnostica pelo `app.log`
- A gravação de combo usa o relógio do PC, não a tomada `IOverlayClock`; `ShortcutNames` pede o texto à tomada
- Aquecimento da 1ª pausa de jogo de administrador: `WindowsElevatedGameCloser.WarmUp`, chamado no `AppHost` quando a transmissão começa (montar a janela antes foi
  testado no AP4 e não adiantou)

### Overlay: menu e abas

O que está selecionado e o que cada botão faz, sem Windows e sem janela.

- `A/Overlay/OverlayModel.cs`: o que está selecionado e o que cada botão faz na tela inicial e na troca de abas; `A/Overlay/OverlayModel.Setup.cs`: o que a janela conta
  a ele; `A/Overlay/OverlayModel.Answers.cs`: a resposta da janela a cada pedido
- As listas de nomes: `A/Overlay/OverlayItem.cs` (linhas), `A/Overlay/OverlayRequest.cs` (pedidos), `A/Overlay/OverlayScreen.cs` (abas) e `A/Overlay/RtssWarning.cs`
- Uma aba por arquivo: `A/Overlay/ProfilesModel.cs`, `A/Overlay/AdjustModel.cs` ("Ajustes e recursos", I41b: Tela e Recursos), `A/Overlay/WindowsModel.cs`,
  `A/Overlay/ShortcutsModel.cs`, `A/Overlay/ControlModel.cs`
- `A/Overlay/ProfileSaveEdit.cs` e `A/Overlay/ProfileCreateEdit.cs`: o que muda no perfil ao salvar ou criar
- `A/Controller/GamepadNavigator.cs`: transforma os botões em cima, baixo, aba e confirmar; `A/Controller/GamepadChanges.cs`: o que os dedos fizeram desde o
  último quadro, em ordem (uma parada do overlay não perde nem inventa toque)

**Testes:** `A.T/Overlay/`
**Antes de mexer:** ADRs 0015, 0018, 0020, 0021, 0023; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** o roteiro do tablet lê os valores de FPS de dentro do `AdjustModel` (`tools/test_tablet_adjust.py`)

### Overlay: a janela

- `App/OverlayWindow.xaml.cs`: cobre o jogo, entra, sai e mede os quadros. Uma parte por assunto (REF5): `App/OverlayWindow.Panel.cs` (cabeçalho, abas, linha de
  estado, notas e dicas), `App/OverlayWindow.Parts.cs` (peças comuns: cartão de linha, botão do controle, medalha, espaços) e uma por aba ou aviso: `.Home.cs`,
  `.Adjust.cs`, `.Profiles.cs`, `.NewProfile.cs`, `.Save.cs`, `.Shortcuts.cs`, `.Control.cs`, `.Windows.cs`, `.Confirm.cs`, `.NowPlaying.cs`, `.Rtss.cs`
- `App/Services/OverlayHost.cs`: casca fina, cria a sessão com `App/Services/WindowsOverlayDesktop.cs` e `App/Services/DispatcherOverlayClock.cs`
- `App/Services/StreamTimer.cs`: o relógio de tudo que aparece durante a transmissão (overlay, cortina, avisos); com a prioridade da entrada, não para sobre o Playnite
- `App/ScreenPacedMove.cs`: a entrada e a saída do painel, um passo por atualização da tela; quem avisa cada uma é o Windows (`I/Display/ScreenRefresh.cs`). Não usar a
  animação do WPF aqui: quando um quadro não muda nada, ela cai para um relógio de 16 ms (FL4)
- `I/Overlay/GlassWindow.cs`: janela misturada pelo Windows (D-OVERLAY-PAUSA-QUADROS)

**Testes:** `App.T/Rendering/Overlay*Tests.cs`, `App.T/Architecture/ReducedMotionTests.cs`
**Antes de mexer:** ADRs 0015, 0048; `sunrise-ds`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** trabalho novo entra na parte do assunto; a animação fica no `OverlayWindow.xaml.cs` (o `ReducedMotionTests` confere)

### Controle e combos

- `A/Controller/ControllerWatcher.cs`: vê os combos durante a transmissão; `D/Gamepad/ComboDetector.cs` e `D/Gamepad/HeldButtons.cs` (regra única de botões
  soltos, Q5a) são as regras
- `A/Controller/GamepadPoller.cs`, `A/Controller/BackgroundGamepadSampler.cs` (leitura em thread própria, Q5b), `I/Controller/XInputGamepadReader.cs`
- Gravar um combo: `A/Controller/ComboRecorder.cs`, `A/Controller/ComboRecording.cs`, `D/Settings/ComboEdits.cs`, `D/Settings/ProfileComboDraft.cs` (combos do
  editor de perfil antes de Salvar, E18)
- Aviso "Aguardando conexão com o Controle…" (I33, `controller#2108`): `A/Controller/ControllerWaitNotice.cs`, desenho em
  `App/CloseGameAlertWindow.ControllerWait.cs`, ligado por `App/Services/ControllerWaitHost.cs`
- Atalhos de teclado: `A/Shortcuts/ShortcutsEditor.cs`, `D/Keyboard/KeyCatalog.cs`, `I/Overlay/WindowsKeyboardSender.cs`
- Controle virtual do Sunshine (CT1, ADR 0042: ViGEmBus, `gamepad_driver = vigembus`, `gamepad = x360`; só detecta): `D/Gamepad/VirtualGamepadRule.cs`,
  `A/Monitoring/VirtualGamepadCheck.cs` (a cada 30 s; aviso na bandeja e no Painel; linha no `relatorio-sessao.md` e no pacote)

**Testes:** `A.T/Controller/`, `A.T/Shortcuts/`, `D.T/Gamepad/`, `I.T/Controller/`
**Antes de mexer:** ADRs 0015, 0019, 0020, 0031, 0042; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** só XInput; alguns testes esperam tempo real (M29); nomes Xbox dos botões nos textos

## Transições

### Cortina (E23)

- `D/Transitions/CurtainRule.cs`: a máquina de estados, pura (E23a); `D/Transitions/CurtainRule.GameQuestion.cs`: a pergunta sobre o jogo que não
  sai (CE1b, CE1c) ou sobre o que segura a transmissão (CE3b); `D/Transitions/CurtainRule.Exit.cs`: a saída no B da cortina que demora (CE2b) e da
  transmissão que não termina (CE3b)
- `A/Transitions/CurtainService.cs`: guarda o estado e recebe o que chega (transmissão, aviso do Playnite, relógio; E23c);
  `A/Transitions/CurtainService.Step.cs` executa o que a regra pediu; `App/Services/CurtainHost.cs` liga
- Uma peça por assunto (REF10), cada uma dona dos valores dela: `A/Transitions/CurtainNotices.cs` (o que o Playnite avisou), `A/Transitions/CurtainForeground.cs` (quem
  está na frente), `A/Transitions/CurtainWatches.cs` (as janelas que ela espera sumir), `A/Transitions/CurtainPicture.cs` (o que ela desenha),
  `A/Transitions/CurtainQuestion.cs` (a pergunta sobre a loja ou o jogo, ou só a saída, e os botões) e `A/Transitions/CurtainWindowActions.cs` (o que ela faz com janelas de outros e com o mouse).
  `A/Transitions/CurtainFacts.cs`: as perguntas que todas fazem ao estado da sessão
- `A/Transitions/CurtainView.cs` e `A/Transitions/CurtainConnectSteps.cs`: o que vai para a tela; `D/Transitions/CurtainCardStyle.cs`: cartão gerado
- Janela (E23b): `App/CurtainWindow.xaml(.cs)`, `I/Transitions/ClickThroughWindow.cs` (sem foco, clique atravessa, fade)
- Capas e cache (E23e): `D/Transitions/CurtainCoverRule.cs`, `A/Transitions/ICurtainCovers.cs`, `App/Services/CurtainCoverStore.cs` (no App porque lê imagem pelo WPF;
  também acha a imagem do cartão do perfil em `cartoes\`, E18r, e copia a escolhida no editor, E18t2)
- Editor de perfil: `App/MainWindow.ProfileCardTab.cs` (aba Cartão da cortina); "Ver a cortina" (E18t-2b): `A/Transitions/CurtainPreview.cs`,
  `App/MainWindow.ProfilePreview.cs`
- Lojas (E23d): `D/Transitions/KnownLaunchers.cs`, `I/Transitions/WindowsCurtainWindows.cs`, `App/CurtainRetractedWindow.xaml(.cs)`,
  `A/Transitions/LauncherGameReport.cs` (linha `launcher#6407` por jogo, E24c)
- Janelas vigiadas: `A/Transitions/IGameWindowWatch.cs` e `I/Transitions/WindowsGameWindowWatch.cs` (a janela some ao sair pelo menu do jogo; gancho de eventos, só
  leitura), `I/Transitions/WindowsWindowCoverage.cs`, `I/Playnite/FilePlayniteNoticeSource.cs`

**Testes:** `D.T/Transitions/`, `A.T/Transitions/Curtain*Tests.cs` (um arquivo por assunto, base `CurtainServiceTest`; a regra, em `D.T`, tem a base `CurtainRuleTest`),
`App.T/Rendering/CurtainRenderingTests.cs`
**Antes de mexer:** ADRs 0034, 0060, 0069; `sh-padroes-codigo`, `sunrise-ds`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- A sessão e o jogo contado pelo Playnite são lidos do `LiveSessionOwner`, nunca de campo próprio (REF9a)
- Trabalho novo entra na peça do assunto; no `CurtainService`, só o que chega e o estado. A ordem dentro do `Do` importa
- Nunca fecha janela, só minimiza lojas; não toma o foco (S1); sai só com o destino à frente em 2 leituras
- No `CurtainService.Tick`, a saída "the switch was turned off" é sobra do interruptor removido: nada mais chega nela

### Ambiente durante a transmissão

- Barra de tarefas (E25a): `A/Transitions/HideTaskbarModule.cs`, `A/Transitions/ITaskbar.cs`, `I/Transitions/WindowsTaskbar.cs`
- Mouse escondido (I41, ADR 0066): `A/Transitions/HideCursorModule.cs`, `A/Transitions/ISystemCursor.cs`, `I/Transitions/WindowsSystemCursor.cs`; o estado na sessão,
  dividido com a linha "Mouse" do overlay (I41b), é o `A/Transitions/SessionCursor.cs`
- Fundo preto (E25b): `A/Transitions/SessionBackdropModule.cs`, `A/Transitions/ISessionBackdrop.cs`, `App/Services/SessionBackdropHost.cs`, `App/BackdropWindow.cs`,
  `I/Transitions/DesktopLevelWindow.cs` (logo acima da área de trabalho)
- Modo desktop (CE5, ADR 0070): `A/DesktopMode/DesktopModeService.cs` (entra, vigia e sai), `A/DesktopMode/DesktopModeParts.cs`,
  `I/DesktopWindows/WindowsWindowMinimizer.cs`; `A/Transitions/ISessionCover.cs` (cada módulo acima mostra e esconde de novo só o que a sessão escondeu).
  Na tela: `A/Overlay/OverlayDesktopMode.cs` (a linha da aba Problema), `App/DesktopModeCardWindow.xaml` e `App/Services/DesktopModeCardHost.cs` (o cartão),
  `App/Services/AppHost.DesktopMode.cs` (liga as peças), `I/DesktopWindows/WindowsTaskManager.cs`
- Regra "Não perturbe ao jogar", só leitura (E25c): `D/Transitions/GameDoNotDisturbRule.cs`, `A/Transitions/GameDoNotDisturbReport.cs`,
  `A/Transitions/IGameDoNotDisturbSource.cs`, `I/Transitions/WindowsGameDoNotDisturbSource.cs`

**Testes:** `D.T/Transitions/`, `A.T/Transitions/`, `A.T/DesktopMode/`, `A.T/Pause/GamePauseBrieflyTests.cs`
**Antes de mexer:** ADRs 0034, 0066, 0070; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- O `WindowsTaskbar` importa `SHAppBarMessage` à mão, porque o CsWin32 não o gera para AnyCPU
- Mostrar e esconder no modo desktop só na fila da transmissão (`TriggerChannelHandler.RunInTurnAsync`): fora dela, a barra pode sumir depois do fim (P2)
- Jogo congelado ignora até minimizar: `GamePauseService.RunBrieflyAsync` o deixa rodar só por esse instante

## Jogo

### Pausa

- `A/Pause/GamePauseService.cs`: congela; `A/Pause/GamePauseService.Resume.cs`: retoma; `A/Pause/GamePauseService.Target.cs`: qual jogo; `A/Pause/PauseResult.cs`: as respostas
- `A/Pause/PausedGame.cs`: o registro no disco (`paused.json`, com `launcher` opcional); `A/Pause/GamePauseService.Record.cs` grava, lê e apaga
- `A/Pause/PauseTargetResolver.cs`: o alvo pelo Playnite; `A/Pause/IGameProcessSearch.cs` (`ByName`: a loja, Q3b) e `I/Pause/WindowsGameProcessSearch.cs`
- `A/Pause/IProcessPauser.cs` e `I/Pause/WindowsProcessPauser.cs`; `I/Pause/MainWindows.cs`: a janela principal de todos os programas numa varredura

**Testes:** `A.T/Pause/` (bases `GamePauseServiceTest`, janela da frente, e `GamePauseServiceTargetTest`, jogo pelo Playnite), `I.T/Pause/`,
`scripts/ci-smoke-restore.ps1` (o app cai com o jogo congelado)
**Antes de mexer:** ADRs 0016, 0019, 0029, 0030; `sh-padroes-codigo` e, em jogo de administrador, `sh-revisao-elevado`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** `paused.json` é gravado antes de congelar (jogo e, depois, a loja; retomar desfaz os dois); nunca congelar Windows, Sunshine ou o app; o XInput
continua sendo lido pelo jogo

### Áudio do Playnite (Q4)

- `A/Audio/PlayniteAudioModule.cs`: módulo `playnite-audio`, atrás de `audio.mutePlayniteDuringGame`; `A/Audio/IPlayniteAudio.cs`: as tomadas (mixer, nota)
- `I/Audio/WindowsPlayniteMixer.cs` (Core Audio, `CoreAudioInterop.cs`), `I/Audio/FilePlayniteMuteNote.cs`, `I/Audio/PlayniteAudioSessionWatcher.cs` (sessão nova →
  recuperação; F-10: todas as saídas ativas, lista de sessões pedida antes de registrar, thread MTA)
- Se há jogo aberto, quem diz é o leitor único do `playnite-game.json` (área Playnite); ligados no `AppHost` (Q4b)

**Testes:** `A.T/Audio/`, `I.T/Audio/`
**Antes de mexer:** ADR 0063; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** só as sessões do Playnite; mudo da própria pessoa nunca é tocado; nota `playnite-audio-muted.json` antes de silenciar (P2)

### Fechar jogo e janelas

- `A/CloseGame/CloseGameService.cs`: pede, espera e força, direto ou pela tarefa de administrador. A rodada começa em `A/CloseGame/CloseGameService.Combo.cs`
  (segurar o combo) ou em `A/CloseGame/CloseGameService.Overlay.cs` (E19c-2) e termina em `A/CloseGame/CloseGameService.Launcher.cs` (a volta ao Playnite)
- `A/CloseGame/CloseConfirmation.cs`: o jogo que espera a segunda segurada, até quando, e a pausa depois de cada rodada (REF10)
- `D/Session/LeavingGameRule.cs`: quando o jogo que não sai é encerrado ou vira pergunta (CE1); `A/CloseGame/LeavingGameWait.cs`: a espera, uma só para o combo, o
  overlay, "Encerrar sessão" e "Sair do Jogo"; `A/CloseGame/CloseGameService.Leaving.cs`: o que se diz depois da rodada,
  o que a pessoa escolheu na cortina e o jogo que ela deixou pelo menu dele
- `A/CloseGame/GameTargetFinder.cs`: qual jogo; `A/CloseGame/CloseGameProtection.cs`: o que nunca se fecha
- `A/CloseGame/QuitGameCloser.cs`: "Sair do Jogo" pede para o jogo fechar (M35); chamado pelo `TriggerChannelHandler`
- `I/CloseGame/WindowsGameWindowController.cs`: pedir, conferir e forçar; `App/Services/CloseGameAlertHost.cs`: o aviso na tela
- Aba Janelas: `A/DesktopWindows/WindowActionPolicy.cs` (que botão vale em cada janela; CE4: programa aberto antes), `A/DesktopWindows/WindowActionService.cs`, `A/DesktopWindows/WindowRowLook.cs` (E19f: ícone e "Congelado" de cada linha),
  `I/DesktopWindows/WindowsDesktopWindowList.cs`

**Testes:** `A.T/CloseGame/` (um arquivo por assunto, base `CloseGameServiceTest`), `A.T/DesktopWindows/`, `I.T/CloseGame/`
**Antes de mexer:** ADRs 0016, 0021; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** não atingir outro programa: proteções e confirmação sempre; os valores da confirmação só mudam dentro do `CloseConfirmation`, que tem a tranca

### Tarefa de administrador

- `El/ElevatedClose/ElevatedCloseMode.cs`, `El/ElevatedClose/ElevatedCloseRules.cs`, `El/ElevatedClose/WindowsElevatedProcessSystem.cs`: o que roda como administrador;
  `El/ElevatedClose/ElevatedCloseSetupMode.cs`: instalar e remover; `El/Program.cs`: a entrada
- `P/ElevatedCloseContract.cs`: o combinado entre os dois lados
- Do lado do app: `A/CloseGame/ElevatedCloseTaskTarget.cs`, `I/CloseGame/ElevatedCloseTaskReader.cs`, `I/CloseGame/WindowsElevatedGameCloser.cs`,
  `I/CloseGame/WindowsElevatedCloseSetup.cs`; `I/CloseGame/ProcessAncestry.cs`: a linhagem do jogo no log, pelo mesmo caminho do auxiliar

**Testes:** `El.T/ElevatedClose/`, `I.T/CloseGame/`, `scripts/ci-smoke-elevated-task.ps1` (a tarefa instalada de verdade), parte 5 do
`scripts/ci-smoke-launchwait.ps1` (do Sunshine ao jogo, com os programas publicados)
**Antes de mexer:** ADRs 0012, 0017, 0061; `sh-revisao-elevado`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** operações fixas, estreitas e desconfiadas; no máximo um UAC por ação (P4)

## Playnite e lojas

### Playnite: extensão e leitores

- `playnite-extension/SunshineHelper.PlayniteBridge/`: plugin C#, .NET Framework 4.6.2; `PlayniteBridgePlugin.cs` é a casca e a lógica fica em
  `playnite-extension/SunshineHelper.PlayniteBridge/Core/` (E12c: `SessionKeeper.cs` e `ReflectedSessionSettings.cs`)
- Que jogo está aberto (REF9c): `A/Playnite/IPlayniteGameReader.cs` e `I/Playnite/FilePlayniteGameReader.cs`, a única leitura do `playnite-game.json` no app, com duas
  respostas: há jogo aberto? e que jogo pode ter ficado aberto? O arquivo deixado por um Playnite que já fechou não conta na primeira e é pista na segunda:
  `D/Launcher/PlayniteGameFileRule.cs` (F-9). Nome do jogo: `A/Playnite/GameNameResolver.cs`
- Ajustes do Playnite na sessão: `A/Playnite/PlayniteSessionModule.cs` (módulo `playnite-session`), `I/Playnite/FilePlayniteSessionRequest.cs`
- Playnite atrás do jogo não ouve o controle; na frente, ouve (D-PLAYNITE-CONTROLE-SAIDA, D-JOGO-ABRE-SOZINHO): `A/Playnite/PlayniteInputModule.cs` (módulo
  `playnite-input`), `I/Playnite/WindowsPlayniteActivation.cs`. Com o overlay (D-OVERLAY-PLAYNITE-ENTRADA): `A/Playnite/PlayniteOverlayQuiet.cs`,
  `I/Playnite/WindowsPlayniteWindowFinder.cs`
- Menu "Restaurar o PC" do Playnite (E12d): `A/Playnite/PlayniteRescueService.cs`, `I/Playnite/FilePlayniteRescueRequest.cs`, ligados no `AppHost.StartPlayniteRescue`
- Instalar a extensão: `A/Playnite/PlayniteExtensionService.cs`, `I/Playnite/FilePlayniteFiles.cs` (renomeia a pasta antiga antes)

**Testes:** `A.T/Playnite/`, `I.T/Playnite/`, `D.T/Settings/PlayniteSettingsTests.cs`, `App.T/Architecture/OnePlayniteGameReaderTests.cs`,
`tests/SunshineHelper.PlayniteBridge.Tests/` (compila o `Core/` como fonte)
**Antes de mexer:** ADRs 0008, 0022, 0025, 0035, 0069; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- A DLL da extensão e o banco do Playnite ficam trancados com ele aberto; PID nem sempre válido
- O Playnite recusa plugin com SDK mais novo que o dele: ficar no `PlayniteSDK` 6.20
- O app cria um leitor só do `playnite-game.json`, no `AppHost`; o porteiro lê por conta própria, porque é outro programa

### Porteiro (abre o Playnite)

- `LW/Program.cs`, `A/Launcher/LaunchWaitService.cs`, `D/Launcher/LaunchWaitRule.cs`, `I/Launcher/WindowsLaunchWaitTarget.cs`; `A/Launcher/LauncherModule.cs`: o Playnite
  como peça do snapshot
- Reabrir o Playnite já aberto (F-7): `D/Launcher/PlayniteRestartRule.cs`, `I/Launcher/WindowsPlayniteRestartProbe.cs`
- Reabrir o modo janela no fim (módulo `playnite-desktop`): `D/Launcher/PlayniteReopenRule.cs`, `A/Playnite/PlayniteDesktopModule.cs`,
  `I/Launcher/WindowsPlayniteDesktop.cs`
- `I/Launcher/WindowsPlayniteSafeStart.cs`: apaga o `safestart.flag` que sobrou (adendo 9)
- Quem ainda segura a transmissão (adendo 13): `I/Launcher/WindowsStreamGroupReport.cs`, `A/Launcher/StreamGroupFile.cs`
- O Playnite que se reabre sozinho (adendo 14): `WindowsLaunchWaitTarget` mantém aberto todo Playnite que abriu ou viu

**Testes:** `D.T/Launcher/`, `A.T/Launcher/`, `I.T/Launcher/`, `scripts/ci-smoke-launchwait.ps1` (o programa publicado)
**Antes de mexer:** ADR 0062; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`

### Lojas em silêncio (E24)

- `D/Launcher/LauncherCatalog.cs`, `D/Launcher/SilentLaunchRule.cs`, `D/Launcher/LauncherCloseRule.cs` (escolha em `launcher.silentOpen`)
- E24b: `A/Launcher/SilentLaunchersModule.cs`, `A/Launcher/ILauncherPrograms.cs`, `I/Launcher/WindowsLauncherPrograms.cs`
- `A/Launcher/LauncherIdentifier.cs`: de qual loja é o programa à frente (nome comum só conta pela pasta, E24d)
- Tela: `D/Launcher/StoreList.cs` (as linhas) e `App/MainWindow.Stores.cs` (só desenha)

**Testes:** `D.T/Launcher/`, `A.T/Launcher/`, `I.T/Launcher/`
**Antes de mexer:** ADR 0062; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** nunca encerra processo; lista em `state\launchers-to-close.json`

## Tela e quadros

### RTSS

- `I/Fps/RtssFpsLimitModule.cs`, `I/Fps/RtssProfileAccess.cs`, `I/Fps/RtssInstallLocator.cs`, `I/Fps/RtssHooks.cs`
- FL1: alvo `KeepWpfVisibleToRtss` no `App/SunshineHelper.App.csproj` (o RTSS não limita o overlay)

**Testes:** `I.T/Fps/`; passo de consumo do `.github/workflows/ci.yml`
**Antes de mexer:** ADRs 0012, 0024; `sh-padroes-codigo`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** permissão de escrita só no perfil global; o formato do perfil pode mudar

### Tela e HDR

- `I/Display/PrimaryDisplayModule.cs` (Win32 em `I/Display/WindowsDisplayModeAccess.cs`, falso nos testes por `I/Display/IDisplayModeAccess.cs`),
  `I/Display/HdrModule.cs`, `I/Display/WindowsScreenResolutions.cs`
- `D/Session/DesiredEnvironmentResolver.cs`, `D/Session/DisplayModeRecovery.cs`

**Testes:** `I.T/Display/`, `D.T/Session/`, `tools/manual-tests/hdr-module/`
**Antes de mexer:** ADRs 0010, 0045, 0050; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** a resolução é temporária; o Windows mantém o HDR; comportamento só se prova no PC

## O app

### Telas, tema e idioma

- `App/App.xaml.cs`; `App/Services/AppHost.cs` cria as peças e as liga, com uma parte por assunto (REF5): `App/Services/AppHost.Running.cs` (o que fica ligado: laços,
  controle, vigias, devolver o PC e fechar), `App/Services/AppHost.Overlay.cs` (o que o overlay pede), `App/Services/AppHost.Curtain.cs` (cortina e cartões) e
  `App/Services/AppHost.Files.cs` (versão, caminhos, gravar ajustes, texto do relatório)
- Janela principal: `App/MainWindow.xaml`, `App/MainWindow.xaml.cs` (menu, gravar ajustes e o cartão de fechar o jogo) e uma parte por tela ou aba, `App/MainWindow.*.cs`
  (`.Panel.cs` é o Painel; `.General.cs`, a tela Geral)
- `App/CloseGameAlertWindow.xaml`, `App/Services/TrayIcon.cs`, `I/Startup/WindowsStartupRegistration.cs`
- Tema e textos: `App/Themes/`, `App/Localization/`, `D/Settings/ThemeResolver.cs`, `D/Localization/LanguageResolver.cs`

**Testes:** `D.T/Ui/` (tema, contraste e textos), `D.T/Localization/`, `I.T/Startup/`, `App.T/Rendering/`, `tools/ui/` (L1: tokens e galeria, no job `rapido`)
**Antes de mexer:** ADRs 0005, 0006, 0007, 0009, 0033; `sunrise-ds`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:**
- O dono da sessão e o leitor do Playnite só nascem no `AppHost.cs` (testes de arquitetura conferem); o que fica ligado entra no `AppHost.Running.cs`
- Nada de valor visual literal (P12); textos em pt-BR e en; nomes ambíguos entre WPF e WinForms

### Settings e migração

- `D/Settings/AppSettings.cs`, `D/Settings/SettingsSchema.cs`, `D/Settings/SettingsMigrator.cs` (uma migração por arquivo: `D/Settings/Add*Migration.cs`),
  `D/Settings/SettingsValidator.cs`
- `D/Settings/SettingsJsonMerge.cs`: preserva campos desconhecidos ao salvar; `D/Settings/ProfileCurtainSettings.cs`: cartão da cortina do perfil
- `A/Settings/SettingsService.cs`, `I/Settings/FileSettingsFileStore.cs`; aparelhos conhecidos: `A/Devices/DeviceRegistry.cs`, `D/Devices/KnownDevices.cs`
- Interruptores (PC3): `D/Settings/FeatureSettings.cs`, `D/Features/FeatureCatalog.cs`, `A/Features/FeatureFlags.cs`, `App/MainWindow.Features.cs` (grupo da tela Geral)

**Testes:** `D.T/Settings/`, `A.T/Settings/`, `D.T/Devices/`, `A.T/Devices/`
**Antes de mexer:** ADRs 0014, 0044; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** campo novo exige subir `schemaVersion`, migração e teste de ida e volta (M17, Q6)

## Log, diagnóstico e medidas

### Log e erros

- `A/Diagnostics/IDiagnosticLog.cs`, `I/Diagnostics/FileDiagnosticLog.cs`, `A/Diagnostics/DiagnosticEvent.cs` (o catálogo dos códigos de linha)
- `D/Diagnostics/LogRedactor.cs` e `D/Diagnostics/HiddenCounts.cs`: o que se oculta; `App/MainWindow.Log.cs`: a tela
- `A/Diagnostics/SafeFire.cs`: tarefa, relógio e laço que ninguém espera (REF4)
- Tratador global (M25): `A/Diagnostics/CrashGuard.cs`, `A/Diagnostics/CrashTestMode.cs`, ligados em `App/App.xaml.cs`

**Testes:** `A.T/Diagnostics/`, `I.T/Diagnostics/`, `D.T/Diagnostics/`, `App.T/Architecture/LooseTaskTests.cs`
**Antes de mexer:** ADR 0044; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** ocultar rikey, uniqueid, IPs, MACs e usuário (P11); o log grava em fila assíncrona: chamar `Flush`/`Dispose` antes de o processo acabar (PE1)

### Pacote de diagnóstico e problema marcado

- Pacote v2: `A/Diagnostics/DiagnosticPackage.cs`, `A/Diagnostics/DiagnosticPackageCollector.cs`, `A/Diagnostics/DiagnosticSources.cs`,
  `I/Diagnostics/DiagnosticPackageSources.cs`, `I/Diagnostics/DiagnosticFiles.cs`; quem pede: `App/Services/DiagnosticPackageCreator.cs`, `App/MainWindow.Package.cs`,
  `App/Services/DiagnoseCommand.cs`, `A/Overlay/OverlayProblemTab.cs`
- O que entra nele: `A/Diagnostics/DiagnosticState.cs`, `I/Diagnostics/StateSource.cs`, `I/Diagnostics/PlayniteSource.cs`, `A/Diagnostics/LastSessionWindow.cs`,
  `A/Diagnostics/WindowsEvents.cs`, `I/Diagnostics/WindowsEventLogReader.cs`, `A/Diagnostics/SystemFacts.cs`, `I/Diagnostics/WindowsSystemFactsReader.cs`,
  `I/Diagnostics/InstalledVersions.cs`, `A/Diagnostics/SessionSummaryReading.cs` (sessões no resumo, E43)
- Relatórios: `A/Diagnostics/DiagnosticReport.cs`; o de sessão (T1): `A/Diagnostics/SessionReport.cs`, `A/Diagnostics/CostSampler.cs` (seção Custo, PF2),
  `I/Diagnostics/SessionReportFile.cs`
- Marcar problema (T3a, T3b): `A/Diagnostics/ProblemMarker.cs`, `I/Diagnostics/FileProblemStore.cs`, `I/Diagnostics/WindowsScreenCapture.cs`,
  `I/Diagnostics/PngEncoder.cs`; ligado à bandeja e ao overlay pelo `AppHost.MarkProblem`

**Testes:** `A.T/Diagnostics/`, `I.T/Diagnostics/`
**Antes de mexer:** ADRs 0038, 0044; `sh-padroes-codigo`, `sh-diagnostico` (ler o pacote); `docs/regras/diagnostico-e-falhas.md`

### Desempenho e fluxos de uso

- Fluxos e métricas de UX (UX3, ADR 0048): `App/Services/UiTestRunner.cs` (`--ui-test`: combo, telas, tempo de abertura), `A/Diagnostics/OverlayOpenBudget.cs`,
  `docs/design/tarefas.yml` com `App.T/Overlay/OverlayTaskTests.cs`, `tests/SunshineHelper.UiTests/` (FlaUI)
- Teste de fumaça na CI (PF3): `A/Diagnostics/PerfSmoke.cs` (`--perf-smoke`, orçamento ocioso), ligado em `App/App.xaml.cs`, no job `windows` do `ci.yml`
- Medir no PC (PF0): `tools/medir_desempenho.py` (tempos do `app.log`), `tools/medir_processo.ps1` (CPU, memória, GPU, contadores do .NET)
- Microbenchmarks (PF4): `benchmarks/SunshineHelper.Benchmarks/HotPathBenchmarks.cs`, `tools/comparar_benchmarks.py`, passo "Microbenchmarks" do
  `.github/workflows/semanal.yml`; a linha de base é o `baseline.json` de `benchmarks/`, a gravar do artefato da primeira rodada semanal

**Testes:** `tools/test_medir_desempenho.py`, `tools/test_comparar_benchmarks.py`
**Antes de mexer:** ADRs 0043, 0048; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** os microbenchmarks ficam fora da `SunshineHelper.sln` de propósito: só o fluxo semanal roda, só código do Domain, e só avisa (corredor compartilhado
oscila)

## Ferramentas

### Teste completo no tablet

- `tools/testar_tablet.cmd` abre o `tools/tablet_e2e.ps1`: autorização, relatório, sessão e a ordem dos blocos. Ele carrega um arquivo por assunto (REF10):
  `tools/tablet_blocks.ps1` (os casos de cada bloco), `tools/tablet_playnite.ps1` (a lista, abrir e sair de um jogo), `tools/tablet_overlay.ps1` (botões, overlay, abas) e
  `tools/tablet_leftovers.ps1` (o que segura a transmissão, CE3), `tools/tablet_desktop.ps1` (modo desktop, CE5),
  `tools/tablet_stuck.ps1` (jogo que não fecha, CE1, e programa aberto antes, CE4), `tools/tablet_backup.ps1` (o primeiro Playnite do dia, com a cópia dele)
- `tools/tablet_adb.ps1` dirige o tablet pelo cabo e carrega `tools/tablet_moonlight.ps1` (telas do Moonlight) e `tools/tablet_pad.ps1` (controle virtual)
- Olhos no PC: `tools/tablet_pc_state.ps1` (só leitura), `tools/tablet_watch.ps1` (a tela enquanto os botões são apertados), `tools/tablet_front.ps1` (quem aparece na
  tela durante a cortina), `tools/tablet_status.ps1` (a caixa de andamento)
- `tools/tablet_results.ps1`: casos, conferências e `results.json`; `tools/roteiro_tablet.py`: roteiro manual em tela cheia no tablet

**Testes:** `tools/test_tablet_*.py`, um por assunto (rodam as funções com um tablet de mentira; `tools/tablet_ps.py` acha cada função)
**Antes de mexer:** `.claude/rules/testes.md`, `docs/regras/testes-automatizados.md`
**Armadilhas:** nome de função não se repete entre os `tools/tablet_*.ps1` (um teste confere); só roda com autorização do João

### Processo e CI

- `tools/checar_docs.py` (ESTADO, CLAUDE, regras e este mapa), `tools/fechar_pr.py` (status, diário, problemas e ideias), `tools/gerar_indices.py`,
  `tools/verificar_rapido.ps1` (antes do push)
- `.github/workflows/ci.yml` e os passos em `scripts/`: `scripts/ci-test.sh` (roda os testes e nomeia o que travou), `scripts/ci-smoke-*.ps1` (programas publicados),
  `scripts/check-coverage.ps1`
- Versão: `tools/checar_publicacao.py` (o que falta para publicar), `.github/workflows/build-package.yml` (o pacote) e `scripts/ci-check-signature.ps1` (a assinatura)

**Testes:** `tools/test_*.py`, um por ferramenta
**Antes de mexer:** ADR 0036; `docs/regras/git-e-releases.md`. Erro de compilador ou de CI, em qualquer área: skill `sh-armadilhas-compilador`

## Exemplo de referência por receita

Receitas na skill `sh-padroes-codigo`. Copie a forma, não o conteúdo.

| Receita | Exemplo de referência | Teste do exemplo | Observação |
|---|---|---|---|
| Regra pura | `D/Session/RecoveryDecider.cs` | `D.T/Session/RecoveryDeciderTests.cs` | Recebe o instante como parâmetro |
| Serviço de aplicação | `A/Pause/GamePauseService.cs` | `A.T/Pause/GamePauseServiceTests.cs` | Depende de interfaces e devolve resultado; o log ainda não usa `LoggerMessage` |
| Adaptador do Windows | `I/Display/HdrModule.cs` | roteiro no PC: `tools/manual-tests/hdr-module/` | P/Invoke pelo CsWin32 e snapshot |
| Tela ou janela | a definir | — | O primeiro PR que seguir a receita vira o exemplo |
| Auxiliar elevado | `El/ElevatedClose/ElevatedCloseRules.cs` | `El.T/ElevatedClose/ElevatedCloseRulesTests.cs` | — |
| Script de ferramenta | `tools/relatorio_progresso.py` | — (sem teste automático) | Sem dependências; arquivo ausente vira aviso |
