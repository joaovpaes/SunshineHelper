# Porteiro reabre o Playnite já aberto

- ID ou PR: F-7
- Versão: —
- Situação: automatizado
- Destino: TA4b: `scripts/ci-smoke-launchwait.ps1` com o Playnite de mentira `tests/tools/FakePlaynite` (reabre com a chave ligada, ao fechar a transmissão termina, jogo, modo comum e chave desligada não fecham nada); sobra só ver o Playnite de verdade salvar ao sair e voltar em tela cheia no tablet, em `uso-do-dia-a-dia.md` (Playnite reaberto pelo porteiro)

**Antes:** o porteiro (`SunshineHelper.LaunchWait.exe`) já é o comando do app Playnite no Sunshine. No aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Reabrir o Playnite quando a transmissão começa com ele já aberto". Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) e tenha à mão um jogo que roda como administrador.

1. [x] **Dado** a chave ligada, o Playnite em tela cheia aberto no PC, sem jogo e sem o modo comum, **quando** iniciar a transmissão pelo Moonlight, **então** o `app.log` diz `launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in N ms`, depois `started ...; an instance was already open: no`, e o Playnite aparece em tela cheia no tablet (a área de trabalho pode aparecer por alguns segundos); biblioteca e configurações do Playnite continuam como estavam (o `--shutdown` salva ao sair). _Automatizado (TA4b): o gate fecha, reabre e registra `reopening ... closed in N ms`; o Playnite real aparecer no tablet fica no uso do dia a dia._
2. [ ] **Quando** abrir o jogo de administrador e usar o combo de fechar o jogo, **então** o jogo fecha (antes o `app.log` recusava com a linhagem `<jogo> <- Playnite.FullscreenApp <- (gone)`).
3. [x] **Quando** fechar o Playnite, **então** a transmissão termina (como no teste do D-STREAM-NAO-PARA). _Automatizado (TA4b): fechar o Playnite termina o porteiro com saída 0._
4. [x] **Dado** um jogo aberto no PC, ou o Playnite modo comum aberto, **quando** iniciar a transmissão, **então** o `app.log` diz `not reopening ...: GameRunning` (ou `DesktopOpen`) e nada é fechado. _Automatizado (TA4b): `GameRunning` e `DesktopOpen` não fecham nada._
5. [x] **Dado** a chave **desligada**, **quando** iniciar a transmissão com o Playnite já aberto, **então** o `app.log` diz `not reopening ...: SwitchOff` e o comportamento é o de antes. _Automatizado (TA4b): `SwitchOff` com a chave desligada._

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo. Se o `--shutdown` não fizer o Playnite sair, o `app.log` diz `it did not close within 15 s` e a transmissão segue como antes; anote isso, é o ponto principal a provar antes de ligar a chave de vez.
