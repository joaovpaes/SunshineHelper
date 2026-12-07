# Porteiro reabre o Playnite já aberto

- ID ou PR: F-7
- Versão: —
- Situação: a automatizar
- Destino: TA4b

**Antes:** o porteiro (`SunshineHelper.LaunchWait.exe`) já é o comando do app Playnite no Sunshine. No aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Reabrir o Playnite quando a transmissão começa com ele já aberto". Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) e tenha à mão um jogo que roda como administrador.

1. [ ] **Dado** a chave ligada, o Playnite em tela cheia aberto no PC, sem jogo e sem o modo comum, **quando** iniciar a transmissão pelo Moonlight, **então** o `app.log` diz `launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in N ms`, depois `started ...; an instance was already open: no`, e o Playnite aparece em tela cheia no tablet (a área de trabalho pode aparecer por alguns segundos); biblioteca e configurações do Playnite continuam como estavam (o `--shutdown` salva ao sair).
2. [ ] **Quando** abrir o jogo de administrador e usar o combo de fechar o jogo, **então** o jogo fecha (antes o `app.log` recusava com a linhagem `<jogo> <- Playnite.FullscreenApp <- (gone)`).
3. [ ] **Quando** fechar o Playnite, **então** a transmissão termina (como no teste do D-STREAM-NAO-PARA).
4. [ ] **Dado** um jogo aberto no PC, ou o Playnite modo comum aberto, **quando** iniciar a transmissão, **então** o `app.log` diz `not reopening ...: GameRunning` (ou `DesktopOpen`) e nada é fechado.
5. [ ] **Dado** a chave **desligada**, **quando** iniciar a transmissão com o Playnite já aberto, **então** o `app.log` diz `not reopening ...: SwitchOff` e o comportamento é o de antes.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo. Se o `--shutdown` não fizer o Playnite sair, o `app.log` diz `it did not close within 15 s` e a transmissão segue como antes; anote isso, é o ponto principal a provar antes de ligar a chave de vez.
