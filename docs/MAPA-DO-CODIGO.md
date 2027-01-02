# Mapa do código

Camada 2 da memória: ache a área e abra **só** os arquivos dela. São os arquivos de entrada, não a lista completa.

**Para ler pouco:** liste as áreas com `grep -n "^### " docs/MAPA-DO-CODIGO.md` e leia só a seção da sua. Toda seção tem a mesma ordem: arquivos, **Testes**,
**Antes de mexer** (ADR, skill e regra) e **Armadilhas**.

**Para manter:** peça nova, arquivo movido ou primeiro bom exemplo de uma receita entra aqui no mesmo PR. O `tools/checar_docs.py` (na CI) acusa caminho que
não existe e pasta de `src/` sem nenhuma entrada.

Camadas: `Domain` ← `Application` ← `Infrastructure` / `App`; `Trigger`, `LaunchWait` e `Elevated` são programas à parte; `Protocol` é compartilhado.

| Atalho | Pasta | O que mora nela |
|---|---|---|
| `D/` = `src/GameStreamingHelper.Domain/` | regras | decisões puras, sem Windows, sem arquivo, sem relógio |
| `A/` = `src/GameStreamingHelper.Application/` | serviços | juntam as regras e pedem as coisas do Windows por interfaces |
| `I/` = `src/GameStreamingHelper.Infrastructure/` | Windows | arquivos, processos, janelas, som, tela, RTSS, Playnite |
| `App/` = `src/GameStreamingHelper.App/` | telas | janelas e estilos; em `App/Services/`, quem cria as peças e as liga |
| `Tr/` = `src/GameStreamingHelper.Trigger/` | programa | o que o Sunshine chama no começo e no fim da transmissão |
| `LW/` = `src/GameStreamingHelper.LaunchWait/` | programa | o porteiro, que abre o Playnite |
| `El/` = `src/GameStreamingHelper.Elevated/` | programa | o único código que roda como administrador |
| `P/` = `src/GameStreamingHelper.Protocol/` | mensagens | o que esses programas e o app dizem um ao outro |

Nos testes, um projeto por camada: `D.T/` = `tests/GameStreamingHelper.Domain.Tests/` · `A.T/` = `tests/GameStreamingHelper.Application.Tests/` ·
`I.T/` = `tests/GameStreamingHelper.Infrastructure.Tests/` · `El.T/` = `tests/GameStreamingHelper.Elevated.Tests/` · `App.T/` = `tests/GameStreamingHelper.App.Tests/`.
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
- O app cria um dono só, na lista de peças (`App/Services/AppServices.cs`). A cortina anota e lê; quem fecha o jogo só anota o pedido; cortina, overlay, aviso de fechar e aviso do controle anotam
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
- Erro pego no orquestrador ou no overlay deixa o motivo no log (`orchestrator#1011` a `#1015`) ou um comentário que o dispensa: o teste de arquitetura acusa (REF3); no programa inteiro, todo `catch` de qualquer erro (E7)

### Modo resgate (`--rescue`)

- `A/Rescue/RescueRunner.cs`: a ordem dos passos, as linhas (`RescueLine.cs`) e o que acontece quando um falha
- `A/Rescue/AppTakeover.cs`: pedir ao app aberto que saia e só encerrar o que não sai; `I/Startup/WindowsAppCopies.cs` acha as cópias e dá o aviso
  (`I/Startup/NamedNotice.cs`, o mesmo do porteiro)
- `I/Rescue/WindowsRescueWork.cs`: assumir o lugar, abrir o RTSS e abrir o app; devolver o PC é o `PutPcBackAsync`, no `App/Services/AppHost.cs`
- Entrada: `RescueAsync`, no `App/App.xaml.cs`; `--no-screen` faz tudo e fecha sozinho (só a CI usa); `--from-playnite` deixa o Playnite aberto (E13f)
- A tela: `A/Rescue/RescueScreen.cs` (o que mostra e o que cada botão faz), `App/RescueWindow.xaml` (o desenho) e `App/Services/RescueHost.cs`
  (controle, janela e a escolha). Resposta nova de um passo pede os textos `Rescue.Line.*` e `Rescue.Note.*` nos dois idiomas
- Fechar o que travou: `A/Rescue/StuckPrograms.cs` (quem aparece na lista e como fecha, com as regras da tela Janelas do overlay) e
  `RescueMemory.cs` (o começo da transmissão e o jogo congelado, lidos antes de o PC voltar). O relatório e a montagem: `App/Services/RescueTools.cs`
- Pelo Moonlight: o porteiro com `--rescue` (`A/Rescue/RescueGate.cs`) o abre fora do grupo da transmissão (`I/Rescue/WindowsRescueProgram.cs`);
  `I/Startup/AppProgramNote.cs` diz ao porteiro onde está o app (`app-path.txt`, na pasta de dados)

**Testes:** `A.T/Rescue/`, `I.T/Rescue/`, `App.T/Rendering/RescueWindowTests.cs`, `scripts/ci-smoke-restore.ps1` (cenário 4: o app travado no meio da transmissão; cenário 5, com
  `-GateExe`: a transmissão que cai no meio do resgate; cenário 6: o menu do Playnite)
**Antes de mexer:** ADR 0027 (decisão do E13), ADRs 0045 e 0016
**Armadilhas:** teste nunca usa os nomes verdadeiros do app: encerraria o app da pessoa; nunca encerrar a árvore do app (levaria o Playnite e as lojas)

### Trigger e canal

- `Tr/Program.cs`: o programa que o Sunshine chama; `P/TriggerRequest.cs` e `P/ProtocolJsonContext.cs`: a mensagem
- `I/Channel/NamedPipeChannelServer.cs`: o app escutando; `A/Channel/TriggerChannelHandler.cs`: recebe o pedido e responde no prazo. O que fazer com "começou" está
  em `A/Channel/TriggerChannelHandler.Start.cs`, e com "acabou" em `A/Channel/TriggerChannelHandler.End.cs`

**Testes:** `A.T/Channel/`, `I.T/Channel/`, `scripts/ci-smoke-published.ps1` (o programa publicado)
**Antes de mexer:** ADRs 0001, 0003; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** sai sempre 0 e respeita o orçamento (P3); NativeAOT sem reflexão

### Pasta fixa do Trigger e do porteiro

- `D/Programs/FixedProgramRule.cs`: o que fazer com cada programa; `A/Programs/FixedProgramsService.cs`: quando (interruptor, transmissão, tentativas);
  `A/Programs/IFixedPrograms.cs` e `I/Programs/FixedProgramFiles.cs`: comparar e trocar os arquivos
- Criado no `App/Services/AppHost.cs` e ligado em `StartTriggerWatch`, no `App/Services/AppHost.Running.cs`

**Testes:** `D.T/Programs/`, `A.T/Programs/`, `I.T/Programs/`, `scripts/ci-smoke-fixed-folder.ps1` (os programas publicados)
**Antes de mexer:** ADRs 0028 (seção 2 e adendo), 0061 (seção 3); `docs/plano/s5-resultado.md`
**Armadilhas:** nunca trocar com transmissão no ar; não repor o que o antivírus tirou; o app não muda o Sunshine (P5); nenhuma pasta no log (P11)

### Instalador (Velopack)

- `App/Program.cs`: a entrada do app; só na cópia instalada (`I/Startup/InstalledCopy.cs`) ele responde ao Velopack, antes de qualquer janela
- Desinstalar: `A/Programs/UninstallFarewell.cs` (devolver o PC, sair do início do Windows) e `PutPcBackAsync`, no `App/Services/AppHost.cs`
- `scripts/make-installer.ps1`: o único lugar com a identidade do pacote; usado pelo `build-package.yml` e pela prova da CI

**Testes:** `App.T/Architecture/InstallerTests.cs`, `A.T/Programs/`, `I.T/Startup/`, `scripts/ci-smoke-installer.ps1` (instala, atualiza por cima e desinstala)
**Antes de mexer:** ADR 0028 (com os adendos); `docs/plano/s5-resultado.md`
**Armadilhas:** o nome do pacote nunca é o da pasta de dados (apagaria os perfis) e não muda mais; `Velopack` e `vpk` na mesma versão; a chamada fica no `Main`

### Atualizar o app (Velopack)

- `A/Updates/AppUpdateService.cs`: procurar, baixar e instalar, uma coisa por vez e nunca com transmissão; `A/Updates/AppUpdateState.cs`: em que pé está;
  `A/Updates/IAppUpdater.cs` e `I/Updates/VelopackUpdater.cs`: quem faz
- `A/Updates/AppUpdateRow.cs`: frase e botão da linha "Atualizações"; `App/MainWindow.Updates.cs`: a linha
- `A/Updates/AppUpdateWatch.cs`: procurar sozinho e avisar (`app.updates`); qual aviso: `AppUpdateNotice.cs`; quem mostra: `App/App.Updates.cs`
- `I/Updates/StableReleaseSource.cs`: de onde vem a lista e o que se tira dela; `A/Updates/UpdateArguments.cs`: a linha de comando
- Criado em `App/Services/AppHost.Updates.cs`, só na cópia instalada
- Publicar: `scripts/make-installer.ps1` (`-UpdatesFolder`) e `scripts/get-previous-package.ps1`, só na estável

**Testes:** `A.T/Updates/`, `I.T/Updates/`, `App.T/Rendering/UpdateRowTests.cs`, `scripts/ci-smoke-update.ps1` (o app instalado se atualiza de verdade)
**Antes de mexer:** ADR 0028 (seção 3 e adendo do E4c); `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** o pedido não leva nada do usuário (P11); o pacote pequeno só sobre a versão de onde ele saiu; no zip nada disto existe; o desinstalador
volta para apagar a pasta uns 3 s depois de terminar e leva o `Update.exe` de um app instalado nesse meio-tempo

### Programas de terceiros (componentes)

- `P/ApprovedComponents.cs`: a lista aprovada (versão, endereço, tamanho e SHA-256), a mesma para o app e para o auxiliar de administrador
- `D/Components/ComponentRule.cs`: em que pé está cada um contra a lista; `A/Components/IInstalledComponents.cs` e
  `I/Components/WindowsInstalledComponents.cs`: o que há no PC; `A/Components/ComponentsSource.cs`: as linhas do pacote de diagnóstico
- `A/Components/ComponentService.cs`: baixa e instala só quando pedem e nunca com transmissão; quem diz se deu certo é o que ficou no PC
- `I/Components/ComponentDownloads.cs`: baixa para `downloads` nos dados do app e confere tamanho e SHA-256; `PlayniteInstaller.cs`: o único sem administrador
- `El/Components/`: instala Sunshine, ViGEmBus e RTSS como administrador, só pelo aviso do Windows; `P/ComponentSetupContract.cs`: o combinado entre os dois lados;
  `I/Components/AdministratorInstaller.cs` e `A/Components/AdministratorRequest.cs`: o lado do app; `I/Programs/AdministratorRun.cs`: abre algo pelo aviso
- `A/Components/ComponentRow.cs`: o que cada linha do cartão Programas diz e oferece; `App/MainWindow.Components.cs` só desenha; `A/Components/ComponentWatch.cs`:
  o aviso de versão nova na bandeja, uma vez a cada abertura do app; `App/Services/AppHost.Components.cs`: a ligação. Interruptor `app.components`
- `A/Updates/StreamStop.cs`: para um download quando uma transmissão começa (também na atualização do app)
- `tools/checar_componentes.py`: o aviso semanal de versão nova; `THIRD_PARTY_LICENSES.md`: licenças

**Testes:** `D.T/Components/`, `A.T/Components/`, `I.T/Components/`, `El.T/Components/`, `App.T/Architecture/ThirdPartyLicensesTests.cs`,
`App.T/Rendering/ComponentsCardTests.cs`, `App.T/Offline/ComponentHostTests.cs`, `tools/test_checar_componentes.py`;
`ComponentTrialTests.cs` instala de verdade numa máquina limpa (fluxo semanal e PR que muda a lista, `GSH_COMPONENT_TRIAL=1`; nunca neste PC)
**Antes de mexer:** ADRs 0027 (decisão do E21), 0017 (seção 11), 0041, 0042; skill `sh-revisao-elevado`; `docs/plano/e21-resultado.md`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** o `RTSS.exe` diz uma versão diferente da do instalador (vale a de "Aplicativos"); Sunshine do instalador antigo não se atualiza pelo app

### Mudar a configuração do Sunshine

- `P/SunshineSetup.cs`: a menor mudança em `sunshine.conf` e `apps.json`, e como desfazê-la; a mesma regra para o app e para o auxiliar de administrador.
  Só trabalha com textos; não lê nem grava arquivo
- `P/SunshineChange.cs`: uma mudança, com antes e depois; `P/SunshineOptions.cs`: o `sunshine.conf` lido como o Sunshine lê;
  `P/SunshineSetup.Rescue.cs`: o aplicativo do modo resgate (E13e, interruptor `app.rescue`); `P/SunshineSetup.Playnite.cs`: o aplicativo que abre o Playnite, criado ou posto atrás do porteiro (E22b); `P/SunshineSetup.Covers.cs` e `P/SunshineCovers.cs`: a capa de cada um no Moonlight (E13g);
  `P/SunshineProgramText.cs`: Trigger e porteiro dentro de um comando; `P/JsonSpan.cs`: onde cada valor está escrito no JSON
- `El/Sunshine/SunshineChanger.cs`: grava e desfaz como administrador, só pelo aviso do Windows; `El/Sunshine/WindowsSunshineService.cs`: para e liga o Sunshine;
  `P/SunshineSetupContract.cs`: o combinado entre os dois lados
- `D/Monitoring/SunshineEncoderRule.cs`: se o Sunshine usa a placa AMD, pelo log dele; só então o ajuste de vídeo é recomendado (S-VALOR-AMD);
  o do controle só aparece com o ViGEmBus no PC (E5a)
- `A/Sunshine/ISunshineConfiguration.cs`, `A/Sunshine/SunshineRequest.cs` e `I/Sunshine/WindowsSunshineConfiguration.cs`: o lado do app
- `A/Sunshine/ISunshineCovers.cs` e `I/Sunshine/SunshineCoverFiles.cs`: põe as capas (`I/Sunshine/Covers/`, de `tools/gerar_capas.py`) e a imagem da pessoa na pasta que o Sunshine lê;
  `App/CoverPicker.cs`: a escolha, no cartão e no assistente (E13h)
- `A/Sunshine/SunshineSetupService.cs` e `SunshineSetupState.cs`: o que o cartão mostra e pede; `App/MainWindow.Sunshine.cs` e `App/Services/AppHost.Sunshine.cs`: o cartão
  da tela Geral (`app.sunshineSetup`)

**Testes:** `A.T/Sunshine/`, `El.T/Sunshine/`, `I.T/Sunshine/`, `App.T/Rendering/SunshineCardTests.cs`; `SunshineTrialTests.cs` muda um Sunshine de verdade numa máquina limpa (fluxo semanal e PR que muda o
auxiliar; nunca neste PC)
**Antes de mexer:** ADRs 0027 (decisão do E52), 0017 (seção 12), 0028 (seção 2), 0026; skill `sh-revisao-elevado`; importar de um derivado (E54): `docs/plano/e53-resultado.md`
**Armadilhas:** opção repetida no `sunshine.conf`: vale a primeira; a página do Sunshine regrava o arquivo e tira o que está no padrão; comando que falha impede a
transmissão (P3)

### Dizer se o PC está pronto (saúde)

- `A/Health/HealthRule.cs`: uma linha por assunto (`HealthItem`): o que foi achado, se pede atenção e o conserto. Só decide; não mexe em nada. O que não deu para ler
  é "não deu para conferir", nunca problema
- `A/Health/HealthReader.cs`: lê o PC inteiro para a regra (`HealthFacts`); uma leitura que falha não cala as outras. Fora da linha da tela
- `A/Health/IHealthProbe.cs` e `I/Health/WindowsHealthProbe.cs`: o que só a saúde pergunta ao Windows (registro do Sunshine, RTSS, extensão, atualizador antigo do ViGEmBus);
  `I/Playnite/PlayniteOwnSettings.cs`: o que o Playnite diz dele mesmo (configuração inicial e controle na tela cheia), só para leitura
- `A/Health/HealthSource.cs`: a linha `health:` do pacote de diagnóstico, só com o que não está certo
- `A/Health/HealthService.cs`: quando conferir (nunca com transmissão) e um conserto por vez; `A/Health/HealthFixes.cs`: o que cada botão faz, pelas peças que já faziam;
  `A/Health/IHealthActions.cs` e `I/Health/WindowsHealthActions.cs`: RTSS, permissões e abrir o Playnite; `A/Health/HealthRow.cs`: o botão e a resposta de cada linha
- `App/MainWindow.Health.cs` só desenha a tela Saúde; `App/Services/AppHost.Health.cs` liga as peças (`app.setupAssistant`)

**Testes:** `A.T/Health/`, `I.T/Health/`, `I.T/Playnite/PlayniteOwnSettingsTests.cs`, `App.T/Rendering/HealthPageTests.cs`
**Antes de mexer:** ADR 0027 (decisão do E5), 0041, 0042, 0051; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** o Windows testado (`HealthRule.TestedWindowsBuild`) muda junto com o PC do autor (P14)

### Assistente (deixar o PC pronto)

- `A/Setup/SetupPlan.cs`: a regra do que é proposto, do que não pode ficar de fora e do que foi escolhido. Não mexe em nada
- `A/Setup/SetupAssistant.cs`: os passos, a leitura do PC (nunca com transmissão) e a escolha; o que mudaria num Sunshine ainda por instalar vem de
  `SunshineSetupService.Foresee`
- `A/Setup/SetupRunner.cs`: o passo Aplicar, na ordem do ADR 0027, uma linha (`SetupLine.cs`) por tarefa; `App/Services/AppHost.Assistant.cs` liga as peças
- `A/Setup/ScreenTrial.cs`: o passo Verificar; muda a tela com um registro só dele e cede a vez à transmissão (`TriggerChannelHandler.SessionStarting`)
- `El/Setup/`: instala e configura o Sunshine como administrador, com um aviso do Windows só; `P/PcSetupContract.cs`: o combinado entre os dois lados;
  `A/Setup/PcSetupRequest.cs`: o lado do app; `A/Setup/TogetherInstaller.cs`: a instalação que leva junto o ajuste do Sunshine
- O limite declarado (ADR 0052) fica em `GuideCallout`, no Detectar e na Conclusão; nas telas Geral e Perfis, no `App/MainWindow.xaml`; no aparelho
  novo, na resposta de quem cria o perfil dele (`App/MainWindow.Profiles.cs` e `A/Overlay/OverlayProfileSaving.cs`; `App.T/Rendering/NewDeviceTests.cs`)
- A Conclusão confere o PC de novo quando a janela volta à frente (`SetupAssistant.LookAgainAsync`) e leva ao `docs/guia-playnite.md`, pela página dele na wiki; o nome da
  página de cada idioma fica nos textos do app (`Guide.*.Page`) e o endereço é montado no `WikiPage` do `App/RowParts.cs`. Mudou um menu do Playnite: conferir o guia
- `App/AssistantWindow.xaml(.cs)` só desenha. Peças comuns com os cartões: `App/RowParts.cs`, `App/SunshineChangeRow.cs`, `App/HealthLook.cs`, `App/LoadingRing.cs` (o anel de "procurando", também na Saúde e no Resgate)

**Testes:** `A.T/Setup/`, `El.T/Setup/`, `App.T/Rendering/AssistantWindowTests.cs`; `I.T/Setup/PcSetupTrialTests.cs` instala e configura de verdade numa
máquina limpa (trabalho `one-prompt` do `semanal.yml`; nunca neste PC)
**Antes de mexer:** ADRs 0027 (decisão do E5) e 0017 (seção 13); skill `sh-revisao-elevado`; telas 17 a 24 do protótipo; skill `sunrise-ds`

### Monitor do log do Sunshine

- `A/Monitoring/SunshineSessionMonitor.cs`, `A/Monitoring/SunshineProcessWatchdog.cs`, `D/Monitoring/SunshineLogLineParser.cs`,
  `I/Monitoring/SunshineLogFileSource.cs`
- Comandos do Sunshine com o nome antigo (ADR 0071): `D/Monitoring/OldSunshineCommands.cs`, `D/Monitoring/SunshineCommands.cs` (quem lê os comandos)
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
  `D/Session/DeviceProfileRule.cs`); `A/Overlay/OverlayNewDevice.cs`: a mesma pergunta já aberta para o aparelho novo (E26; quem recebe: `A/Devices/NewDeviceOffer.cs`)
- `A/Overlay/OverlayFeatureRows.cs`: telemetria do RTSS (I32), aviso "RTSS fechado" (E27b, `I/Fps/RtssStartTask.cs`) e linha do mouse;
  `A/Overlay/RtssOsdModule.cs` (snapshot `rtss-osd`) com `I/Fps/RtssOsd.cs`
- `A/Overlay/VisibleRows.cs`: a parte de uma lista longa que cabe no painel (Perfis, Janelas e Atalhos)
- `A/Overlay/OverlayWindowsTab.cs`: a aba Janelas e o Voltar ao Playnite (E19c-1); `A/Overlay/OverlayControlTab.cs`: gravar e salvar um combo;
  `A/Overlay/OverlayProblemTab.cs`: pacote e marcar problema
- `A/Overlay/OverlayLeaving.cs`: o que fecha o overlay antes de agir: fechar o jogo (E19c-2, e X ou Y nele na aba Janelas), encerrar a sessão e atalhos. Nos dois primeiros o jogo só volta a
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
- `App/Services/StreamTimer.cs`: o relógio de tudo que aparece durante a transmissão (overlay, cortina, avisos); com a prioridade mais alta (`Send`), não espera o desenho nem a fila do Windows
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
- Cartão "Aparelho novo" (E26, `devices#8004`): `A/Devices/NewDeviceNotice.cs`, desenho em `App/CloseGameAlertWindow.NewDevice.cs`,
  ligado por `App/Services/NewDeviceCardHost.cs`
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
- Janela do jogo que some com o `dwm` à frente não é o fim: é a cópia do Windows sobre um jogo que ainda não responde (ADR 0034). O relógio segue o
  `NeedsTick`, não o `IsActive`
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
`scripts/ci-smoke-restore.ps1` (o app cai ou trava com o jogo congelado)
**Antes de mexer:** ADRs 0016, 0019, 0029, 0030; `sh-padroes-codigo` e, em jogo de administrador, `sh-revisao-elevado`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- `paused.json` é gravado antes de congelar (jogo e, depois, o Playnite; retomar desfaz os dois); nunca congelar Windows, Sunshine ou o app; o XInput continua
  sendo lido pelo jogo
- Jogo aberto por um intermediário que fica na tela: `StartedBy`, no `PauseTargetResolver` (ADR 0029, adendo 7), olha quem enche a tela
- Programa de loja (`KnownLaunchers`) nunca é pausado, mas pode ser fechado: o `PauseTargetResolver` o marca com `OnlyStores`, e só a pausa olha a marca
  (ADR 0029, adendo 5)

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
  (segurar o combo), em `A/CloseGame/CloseGameService.Overlay.cs` (E19c-2) ou em `A/CloseGame/CloseGameService.WindowsTab.cs` (X ou Y no jogo, na aba Janelas) e termina em `A/CloseGame/CloseGameService.Launcher.cs` (a volta ao Playnite)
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
  `El/ElevatedClose/ElevatedCloseSetupMode.cs`: instalar, remover e retirar a permissão do nome antigo; `El/Program.cs`: a entrada; `El/ProtectedFolder.cs`: tranca a pasta
- `P/ElevatedCloseContract.cs`: o combinado entre os dois lados
- Do lado do app: `A/CloseGame/ElevatedCloseTaskTarget.cs`, `I/CloseGame/ElevatedCloseTaskReader.cs`, `I/CloseGame/WindowsElevatedGameCloser.cs`,
  `I/CloseGame/WindowsElevatedCloseSetup.cs`; `I/CloseGame/ProcessAncestry.cs`: a linhagem do jogo no log, pelo mesmo caminho do auxiliar

**Testes:** `El.T/ElevatedClose/`, `I.T/CloseGame/`, `scripts/ci-smoke-elevated-task.ps1` (a tarefa instalada de verdade), parte 5 do
`scripts/ci-smoke-launchwait.ps1` (do Sunshine ao jogo, com os programas publicados)
**Antes de mexer:** ADRs 0012, 0017, 0061; `sh-revisao-elevado`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** operações fixas, estreitas e desconfiadas; no máximo um UAC por ação (P4)

## Playnite e lojas

### Playnite: extensão e leitores

- `playnite-extension/GameStreamingHelper.PlayniteBridge/`: plugin C#, .NET Framework 4.6.2; `PlayniteBridgePlugin.cs` é a casca e a lógica fica em
  `playnite-extension/GameStreamingHelper.PlayniteBridge/Core/` (E12c: `SessionKeeper.cs` e `ReflectedSessionSettings.cs`)
- Que jogo está aberto (REF9c): `A/Playnite/IPlayniteGameReader.cs` e `I/Playnite/FilePlayniteGameReader.cs`, a única leitura do `playnite-game.json` no app, com duas
  respostas: há jogo aberto? e que jogo pode ter ficado aberto? O arquivo deixado por um Playnite que já fechou não conta na primeira e é pista na segunda:
  `D/Launcher/PlayniteGameFileRule.cs` (F-9). Nome do jogo: `A/Playnite/GameNameResolver.cs`
- Ajustes do Playnite na sessão: `A/Playnite/PlayniteSessionModule.cs` (módulo `playnite-session`), `I/Playnite/FilePlayniteSessionRequest.cs`
- Playnite atrás do jogo não ouve o controle; na frente, ouve (D-PLAYNITE-CONTROLE-SAIDA, D-JOGO-ABRE-SOZINHO): `A/Playnite/PlayniteInputModule.cs` (módulo
  `playnite-input`), `I/Playnite/WindowsPlayniteActivation.cs`. Com o overlay (D-OVERLAY-PLAYNITE-ENTRADA): `A/Playnite/PlayniteOverlayQuiet.cs`,
  `I/Playnite/WindowsPlayniteWindowFinder.cs`
- Menu "Restaurar o PC" do Playnite (E12d): `A/Playnite/PlayniteRescueService.cs`, `I/Playnite/FilePlayniteRescueRequest.cs`, ligados no `AppHost.StartPlayniteRescue`; com `app.rescue`,
  abre o modo resgate (E13f)
- Instalar a extensão: `A/Playnite/PlayniteExtensionService.cs`, `I/Playnite/FilePlayniteFiles.cs` (renomeia a pasta antiga antes)

**Testes:** `A.T/Playnite/`, `I.T/Playnite/`, `D.T/Settings/PlayniteSettingsTests.cs`, `App.T/Architecture/OnePlayniteGameReaderTests.cs`,
`tests/GameStreamingHelper.PlayniteBridge.Tests/` (compila o `Core/` como fonte)
**Antes de mexer:** ADRs 0008, 0022, 0025, 0035, 0069; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:**
- A DLL da extensão e o banco do Playnite ficam trancados com ele aberto; PID nem sempre válido
- O Playnite recusa plugin com SDK mais novo que o dele: ficar no `PlayniteSDK` 6.20
- O app cria um leitor só do `playnite-game.json`, na lista de peças (`AppServices.cs`); o porteiro lê por conta própria, porque é outro programa

### Porteiro (abre o Playnite)

- `LW/Program.cs`, `A/Launcher/LaunchWaitService.cs`, `D/Launcher/LaunchWaitRule.cs`, `I/Launcher/WindowsLaunchWaitTarget.cs`; `A/Launcher/LauncherModule.cs`: o Playnite
  como peça do snapshot
- Achar o Playnite sozinho, com `--playnite` (adendo 16): `I/Launcher/WindowsPlayniteLocator.cs`
- Abrir o modo resgate, com `--rescue`: seção "Modo resgate"
- Reabrir o Playnite já aberto (F-7): `D/Launcher/PlayniteRestartRule.cs`, `I/Launcher/WindowsPlayniteRestartProbe.cs`
- Reabrir o modo janela no fim (módulo `playnite-desktop`): `D/Launcher/PlayniteReopenRule.cs`, `A/Playnite/PlayniteDesktopModule.cs`,
  `I/Launcher/WindowsPlayniteDesktop.cs`. A espera pela tela cheia que ainda fecha (adendo 15): `A/Playnite/PlayniteDesktopReturn.cs`
- `I/Launcher/WindowsPlayniteSafeStart.cs`: apaga o `safestart.flag` que sobrou (adendo 9; no fim, também pelo app, adendo 15)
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
- `I/Fps/RtssSharedMemory.cs`: só lê o que o RTSS sabe de um programa (`A/Overlay/RtssGameView.cs`), para o log `overlay#2014`
- `D/Session/FpsPaceRule.cs` e `App/FpsHintText.cs`: a dica de limites que dividem a frequência do monitor (E55), no overlay e no editor de perfil
- FL1: alvo `KeepWpfVisibleToRtss` no `App/GameStreamingHelper.App.csproj` (o RTSS não limita o overlay)

**Testes:** `I.T/Fps/`; passo de consumo do `.github/workflows/ci.yml`
**Antes de mexer:** ADRs 0012, 0024; `sh-padroes-codigo`; `docs/regras/dependencias-e-plataforma.md`
**Armadilhas:** permissão de escrita só no perfil global; o formato do perfil pode mudar

### Tela e HDR

- `I/Display/PrimaryDisplayModule.cs` (Win32 em `I/Display/WindowsDisplayModeAccess.cs`, falso nos testes por `I/Display/IDisplayModeAccess.cs`),
  `I/Display/HdrModule.cs`, `I/Display/WindowsScreenResolutions.cs`
- `D/Session/DesiredEnvironmentResolver.cs`, `D/Session/DisplayModeRecovery.cs`
- Jogo fechou e a tela voltou ao modo gravado (adendo do ADR 0010): o `CurtainService` avisa (`GameGone`), o `AppHost.Curtain` põe na fila da transmissão, e o
  `PrimaryDisplayModule.CheckAfterGame` confere e pede de novo

**Testes:** `I.T/Display/`, `D.T/Session/`, `A.T/Transitions/CurtainGameGoneTests.cs`, `tools/manual-tests/hdr-module/`
**Antes de mexer:** ADRs 0010, 0045, 0050; `sh-padroes-codigo`; `docs/regras/escopo-e-aparelhos.md`
**Armadilhas:** a resolução é temporária; o Windows mantém o HDR; comportamento só se prova no PC

## O app

### Telas, tema e idioma

- `App/App.xaml.cs`; `App/Services/AppServices.cs` é a lista das peças (M15, uma de cada); `App/Services/AppHost.cs` as liga em ordem, com uma parte por assunto (REF5): `App/Services/AppHost.Running.cs` (o que fica ligado: laços,
  controle, vigias, devolver o PC e fechar), `App/Services/AppHost.Overlay.cs` (o que o overlay pede), `App/Services/AppHost.Curtain.cs` (cortina e cartões) e
  `App/Services/AppHost.Files.cs` (versão, caminhos, gravar ajustes, texto do relatório)
- Janela principal: `App/MainWindow.xaml`, `App/MainWindow.xaml.cs` (menu, gravar ajustes e o cartão de fechar o jogo) e uma parte por tela ou aba, `App/MainWindow.*.cs`
  (`.Panel.cs` é o Painel; `.General.cs`, a tela Geral)
- `App/CloseGameAlertWindow.xaml`, `App/Services/TrayIcon.cs`, `I/Startup/WindowsStartupRegistration.cs`
- Tema e textos: `App/Themes/`, `App/Localization/`, `D/Settings/ThemeResolver.cs`, `D/Localization/LanguageResolver.cs`
- Nome do app (ADR 0071): `D/ProductName.cs` é o único lugar que o escreve; a pasta de dados sai de `A/Settings/AppDataFolder.cs`
- Dados do nome antigo: `D/Settings/OldDataHandover.cs` (o que se copia e o que se move), `I/Settings/OldDataFolder.cs`; `I/Startup/InstanceLock.cs` (uma
  cópia só do app, pelos dois nomes). Registro novo que devolve o PC: gravar em `state/`, senão ele não muda de pasta (um teste confere os de hoje)

**Testes:** `D.T/Ui/` (tema, contraste e textos), `D.T/Localization/`, `I.T/Startup/`, `App.T/Rendering/`, `tools/ui/` (L1: tokens e galeria, no job `rapido`)
**Página do projeto** (fora do app, ADR 0072): `site/`, `tools/gerar_site.py`, `tools/ui/gallery/site.mjs`; regras em `.claude/rules/site.md`
**Antes de mexer:** ADRs 0005, 0006, 0007, 0009, 0033; `sunrise-ds`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:**
- O dono da sessão e o leitor do Playnite só nascem no `AppServices.cs` (testes de arquitetura conferem); o que fica ligado entra no `AppHost.Running.cs`
- Nada de valor visual literal (P12); textos em pt-BR e en; nomes ambíguos entre WPF e WinForms

### Settings e migração

- `D/Settings/AppSettings.cs`, `D/Settings/SettingsSchema.cs`, `D/Settings/SettingsMigrator.cs` (uma migração por arquivo: `D/Settings/Add*Migration.cs`),
  `D/Settings/SettingsValidator.cs`
- `D/Settings/SettingsJsonMerge.cs`: preserva campos desconhecidos ao salvar; `D/Settings/ProfileCurtainSettings.cs`: cartão da cortina do perfil
- `A/Settings/SettingsService.cs`, `I/Settings/FileSettingsFileStore.cs`; aparelhos conhecidos: `A/Devices/DeviceRegistry.cs`, `D/Devices/KnownDevices.cs`; propor o perfil ao aparelho novo (E26): `A/Devices/NewDeviceOffer.cs`, regra em `D/Devices/ProfileOffer.cs`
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
- Memória devolvida um minuto depois da transmissão (E7f, ADR 0043, adendo 5): `A/Diagnostics/SpareMemory.cs`
- Relatórios: `A/Diagnostics/DiagnosticReport.cs`; o de sessão (T1): `A/Diagnostics/SessionReport.cs`, `A/Diagnostics/CostSampler.cs` (seção Custo, PF2),
  `I/Diagnostics/SessionReportFile.cs`
- Marcar problema (T3a, T3b): `A/Diagnostics/ProblemMarker.cs`, `I/Diagnostics/FileProblemStore.cs`, `I/Diagnostics/WindowsScreenCapture.cs`,
  `I/Diagnostics/PngEncoder.cs`; ligado à bandeja e ao overlay pelo `AppHost.MarkProblem`

**Testes:** `A.T/Diagnostics/`, `I.T/Diagnostics/`
**Antes de mexer:** ADRs 0038, 0044; `sh-padroes-codigo`, `sh-diagnostico` (ler o pacote); `docs/regras/diagnostico-e-falhas.md`

### Desempenho e fluxos de uso

- Fluxos e métricas de UX (UX3, ADR 0048): `App/Services/UiTestRunner.cs` (`--ui-test`: combo, telas, tempo de abertura), `A/Diagnostics/OverlayOpenBudget.cs`,
  `docs/design/tarefas.yml` com `App.T/Overlay/OverlayTaskTests.cs`, `tests/GameStreamingHelper.UiTests/` (FlaUI)
- Teste de fumaça na CI (PF3): `A/Diagnostics/PerfSmoke.cs` (`--perf-smoke`, orçamento ocioso), ligado em `App/App.xaml.cs`, no job `windows` do `ci.yml`
- Medir no PC (PF0): `tools/medir_desempenho.py` (tempos do `app.log`), `tools/medir_processo.ps1` (CPU, memória, GPU, contadores do .NET)
- Microbenchmarks (PF4): `benchmarks/GameStreamingHelper.Benchmarks/HotPathBenchmarks.cs`, `tools/comparar_benchmarks.py`, passo "Microbenchmarks" do
  `.github/workflows/semanal.yml`; a linha de base é o `baseline.json` de `benchmarks/`, a gravar do artefato da primeira rodada semanal

**Testes:** `tools/test_medir_desempenho.py`, `tools/test_comparar_benchmarks.py`
**Antes de mexer:** ADRs 0043, 0048; `sh-padroes-codigo`; `docs/regras/desempenho-e-dados.md`
**Armadilhas:** os microbenchmarks ficam fora da `GameStreamingHelper.sln` de propósito: só o fluxo semanal roda, só código do Domain, e só avisa (corredor compartilhado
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

- `tools/checar_docs.py` (ESTADO, CLAUDE, regras e este mapa), `tools/fechar_pr.py` (status, diário, problemas e ideias), `tools/gerar_indices.py`, `tools/gerar_icones.py` (ícones, de `docs/marca/`), `tools/gerar_capas.py` (capas do Moonlight),
  `tools/verificar_rapido.ps1` (antes do push)
- `.github/workflows/ci.yml` e os passos em `scripts/`: `scripts/ci-test.sh` (roda os testes e nomeia o que travou), `scripts/ci-smoke-*.ps1` (programas publicados),
  `scripts/check-coverage.ps1`
- Wiki: `tools/gerar_wiki.py` (monta as páginas de `docs/wiki/`), `scripts/ci-wiki-sync.sh` e `.github/workflows/wiki-sync.yml` (publicam no merge)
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
