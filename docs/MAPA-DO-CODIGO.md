# Mapa do código

Camada 2 da memória: ache a área e abra **só** os arquivos dela. Gerado do código em 2026-12-04 (PR A3). Peça nova,
arquivo movido ou primeiro bom exemplo de uma receita: atualize este arquivo no mesmo PR.

Camadas: `Domain` ← `Application` ← `Infrastructure` / `App`; `Trigger` (NativeAOT) e `Protocol` compartilhado.
Caminhos abreviados: `D/` = `src/SunshineHelper.Domain/` · `A/` = `src/SunshineHelper.Application/` ·
`I/` = `src/SunshineHelper.Infrastructure/` · `App/` = `src/SunshineHelper.App/` ·
`Tr/` = `src/SunshineHelper.Trigger/` · `P/` = `src/SunshineHelper.Protocol/`. Nos testes, `D.T/`, `A.T/`, `I.T/` e
`Tr.T/` são os projetos em `tests/` de cada camada. ADRs: `docs/adr/`. Regras: `docs/regras/`. Skills: `.claude/skills/`.

## Áreas

| Área | Arquivos de entrada | Testes | ADRs | Skill | Regras do tema | Armadilhas |
|---|---|---|---|---|---|---|
| Sessão e snapshot | `A/Session/SessionOrchestrator.cs`, `A/Session/IEnvironmentModule.cs`, `D/Session/SessionSnapshot.cs`, `D/Session/RecoveryDecider.cs`, `I/Session/FileSessionSnapshotStore.cs` | `A.T/Session/`, `D.T/Session/` | 0002, 0010, 0011, 0013, 0018, 0023, 0045 | `sh-padroes-codigo` | `docs/regras/desempenho-e-dados.md` | Toda mudança no PC passa por Capture/Apply/Revert (P2); HDR antes da resolução (0010); falha de um módulo vira aviso (0011) |
| Trigger e pipe | `Tr/Program.cs`, `P/TriggerRequest.cs`, `P/ProtocolJsonContext.cs`, `I/Channel/NamedPipeChannelServer.cs`, `A/Channel/TriggerChannelHandler.cs` | `A.T/Channel/`, `I.T/Channel/`, `Tr.T/` | 0001, 0003 | `sh-padroes-codigo` | `docs/regras/desempenho-e-dados.md` | Sai sempre 0 e respeita o orçamento (P3); NativeAOT sem reflexão |
| Monitor do log do Sunshine | `A/Monitoring/SunshineSessionMonitor.cs`, `A/Monitoring/SunshineProcessWatchdog.cs`, `D/Monitoring/SunshineLogLineParser.cs`, `I/Monitoring/SunshineLogFileSource.cs` | `A.T/Monitoring/`, `D.T/Monitoring/`, `I.T/Monitoring/`, `tests/fixtures/sunshine/` | 0004, 0013, 0014 | `sh-padroes-codigo` | `docs/regras/dependencias-e-plataforma.md` | O formato do log muda entre versões do Sunshine; trecho de log novo em fixture sem dado sensível (P11) |
| Overlay | `App/Services/OverlayHost.cs` (**em extração, Q1**), `A/Controller/OverlayModel.cs`, `A/Controller/GamepadNavigator.cs`, `A/Controller/OverlayFrontService.cs`, `A/Controller/OverlayOpenReport.cs`, `I/Overlay/WindowsForegroundFocus.cs`, `App/OverlayWindow.xaml.cs` | `A.T/Controller/` (o `OverlayHost` não tem teste) | 0015, 0018, 0019, 0021, 0023, 0029, 0030 | `sh-padroes-codigo`, `sunrise-ds` | `docs/regras/escopo-e-aparelhos.md` | `OverlayHost.cs` tem 1.257 linhas sem teste: caracterização antes de mexer (PC2a); foco se diagnostica pelo `app.log` |
| Pausa | `A/Pause/GamePauseService.cs`, `A/Pause/IProcessPauser.cs`, `I/Pause/WindowsProcessPauser.cs` | `A.T/Pause/`, `I.T/Pause/` | 0016, 0019, 0029, 0030 | `sh-padroes-codigo`, `sh-revisao-elevado` (jogo de administrador) | `docs/regras/escopo-e-aparelhos.md` | `paused.json` é gravado antes de congelar; nunca congelar Windows, Sunshine ou o app; o XInput continua sendo lido pelo jogo |
| Fechar jogo e janelas | `A/CloseGame/CloseGameService.cs`, `A/CloseGame/CloseGameProtection.cs`, `A/CloseGame/GameTargetFinder.cs`, `A/DesktopWindows/WindowActionService.cs`, `I/CloseGame/WindowsGameWindowController.cs`, `I/DesktopWindows/WindowsDesktopWindowList.cs`, `App/Services/CloseGameAlertHost.cs` | `A.T/CloseGame/`, `A.T/DesktopWindows/`, `I.T/CloseGame/` | 0016, 0021 | `sh-padroes-codigo` | `docs/regras/escopo-e-aparelhos.md` | Não atingir outro programa: proteções e confirmação sempre |
| Tarefa elevada (`ElevatedClose`) | `Tr/ElevatedClose/ElevatedCloseMode.cs`, `Tr/ElevatedClose/ElevatedCloseRules.cs`, `Tr/ElevatedClose/ElevatedCloseSetupMode.cs`, `P/ElevatedCloseContract.cs`, `I/CloseGame/WindowsElevatedGameCloser.cs`, `I/CloseGame/WindowsElevatedCloseSetup.cs` | `Tr.T/ElevatedClose/`, `I.T/CloseGame/` | 0012, 0017 | `sh-revisao-elevado` | `docs/regras/dependencias-e-plataforma.md` | Operações fixas, estreitas e desconfiadas; no máximo um UAC por ação (P4) |
| Controle e combos | `A/Controller/ControllerWatcher.cs`, `A/Controller/GamepadPoller.cs`, `A/Controller/ComboRecorder.cs`, `D/Gamepad/ComboDetector.cs`, `D/Settings/ComboEdits.cs`, `A/Shortcuts/ShortcutsEditor.cs`, `I/Controller/XInputGamepadReader.cs` | `A.T/Controller/`, `A.T/Shortcuts/`, `D.T/Gamepad/`, `I.T/Controller/` | 0015, 0019, 0020, 0031, 0042 | `sh-padroes-codigo` | `docs/regras/escopo-e-aparelhos.md` | Só XInput; alguns testes esperam tempo real (M29); nomes Xbox dos botões nos textos |
| Playnite (extensão, leitores e launcher) | `playnite-extension/SunshineHelper.PlayniteBridge/`, `A/Playnite/PlayniteExtensionService.cs`, `A/Playnite/GameNameResolver.cs`, `I/Playnite/FilePlayniteGameSource.cs`, `A/Launcher/LauncherModule.cs` | `A.T/Playnite/`, `A.T/Launcher/`, `D.T/Settings/PlayniteSettingsTests.cs`, `I.T/Launcher/` | 0008, 0022, 0025, 0035 | `sh-padroes-codigo` | `docs/regras/escopo-e-aparelhos.md` | Extensão em PowerShell (o Playnite 11 remove); banco do Playnite trancado com ele aberto; PID nem sempre válido |
| RTSS | `I/Fps/RtssFpsLimitModule.cs`, `I/Fps/RtssProfileAccess.cs`, `I/Fps/RtssInstallLocator.cs`, `I/Fps/RtssHooks.cs` | `I.T/Fps/`, `tools/manual-tests/rtss-module/` | 0012, 0024 | `sh-padroes-codigo` | `docs/regras/dependencias-e-plataforma.md` | Permissão de escrita só no perfil global; formato do perfil pode mudar |
| Tela e HDR | `I/Display/PrimaryDisplayModule.cs`, `I/Display/HdrModule.cs`, `I/Display/WindowsScreenResolutions.cs`, `D/Session/DesiredEnvironmentResolver.cs` | `I.T/Display/`, `D.T/Session/`, `tools/manual-tests/display-module/`, `tools/manual-tests/hdr-module/` | 0010, 0045, 0050 | `sh-padroes-codigo` | `docs/regras/escopo-e-aparelhos.md` | A resolução é temporária; o Windows mantém o HDR; comportamento só se prova no PC |
| Settings e migração | `D/Settings/AppSettings.cs`, `D/Settings/SettingsSchema.cs`, `D/Settings/SettingsMigrator.cs`, `D/Settings/SettingsValidator.cs`, `A/Settings/SettingsService.cs`, `I/Settings/FileSettingsFileStore.cs`, `A/Devices/DeviceRegistry.cs` | `D.T/Settings/`, `A.T/Settings/`, `D.T/Devices/`, `A.T/Devices/` | 0014, 0044 | `sh-padroes-codigo` | `docs/regras/desempenho-e-dados.md` | Campo novo exige subir `schemaVersion`, migração e teste de ida e volta (M17, Q6) |
| Log e diagnóstico | `A/Diagnostics/IDiagnosticLog.cs`, `A/Diagnostics/DiagnosticReport.cs`, `I/Diagnostics/FileDiagnosticLog.cs`, `I/Diagnostics/DiagnosticFiles.cs`, `D/Diagnostics/LogRedactor.cs`, `App/MainWindow.Log.cs`; pacote v2 (ADR 0038): `A/Diagnostics/DiagnosticPackage.cs`, `A/Diagnostics/DiagnosticSources.cs`, `A/Diagnostics/DiagnosticPackageCollector.cs`, `I/Diagnostics/DiagnosticPackageSources.cs`, `A/Diagnostics/DiagnosticState.cs`, `I/Diagnostics/PlayniteSource.cs`, `I/Diagnostics/StateSource.cs`, `App/Services/DiagnoseCommand.cs` | `A.T/Diagnostics/`, `I.T/Diagnostics/`, `D.T/Diagnostics/` | 0038, 0043, 0044 | `sh-padroes-codigo` | `docs/regras/desempenho-e-dados.md` | Ocultar rikey, uniqueid, IPs, MACs e usuário (P11); o log grava de forma síncrona (PE1) |
| App: telas e tema | `App/App.xaml.cs`, `App/Services/AppHost.cs`, `App/Themes/`, `App/MainWindow*`, `App/OverlayWindow*`, `App/CloseGameAlertWindow.xaml`, `App/Localization/`, `App/Services/TrayIcon.cs`, `I/Startup/WindowsStartupRegistration.cs` | `D.T/Ui/` (tema, contraste e textos), `D.T/Localization/`, `I.T/Startup/`, `tools/ui/` (L1: tokens e galeria, no job `rapido`) | 0005, 0006, 0007, 0009, 0033 | `sunrise-ds` | `docs/regras/desempenho-e-dados.md` | Nada de valor visual literal (P12); textos em pt-BR e en; nomes ambíguos entre WPF e WinForms |

Erros de compilador e de CI, em qualquer área: skill `sh-armadilhas-compilador`.

## Exemplo de referência por receita

Receitas na skill `sh-padroes-codigo`. Copie a forma, não o conteúdo.

| Receita | Exemplo de referência | Teste do exemplo | Observação |
|---|---|---|---|
| Regra pura | `D/Session/RecoveryDecider.cs` | `D.T/Session/RecoveryDeciderTests.cs` | Recebe o instante como parâmetro |
| Serviço de aplicação | `A/Pause/GamePauseService.cs` | `A.T/Pause/GamePauseServiceTests.cs` | Depende de interfaces e devolve resultado; o log ainda não usa `LoggerMessage` |
| Adaptador do Windows | `I/Display/HdrModule.cs` | roteiro no PC: `tools/manual-tests/hdr-module/` | P/Invoke pelo CsWin32 e snapshot |
| Tela ou janela | a definir | — | O primeiro PR que seguir a receita vira o exemplo |
| Trigger | `Tr/ElevatedClose/ElevatedCloseRules.cs` | `Tr.T/ElevatedClose/ElevatedCloseRulesTests.cs` | — |
| Script de ferramenta | `tools/relatorio_progresso.py` | — (sem teste automático) | Sem dependências; arquivo ausente vira aviso |
