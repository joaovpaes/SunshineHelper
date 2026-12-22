# Porteiro reabre o Playnite já aberto

- ID ou PR: F-7
- Versão: —
- Situação: automatizado
- Destino: TA4b: `scripts/ci-smoke-launchwait.ps1` com o Playnite de mentira `tests/tools/FakePlaynite` (reabre, ao fechar a transmissão termina, jogo aberto não fecha nada; o modo comum aberto fica nos testes do `LaunchWaitServiceTests`); sobra só ver o Playnite de verdade salvar ao sair e voltar em tela cheia no tablet, em `uso-do-dia-a-dia.md` (Playnite reaberto pelo porteiro)

**Antes:** o porteiro (`SunshineHelper.LaunchWait.exe`) já é o comando do app Playnite no Sunshine. Sempre ligado desde o PV13d (a chave `launcher.restartOpenPlaynite` saiu). Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) e tenha à mão um jogo que roda como administrador.

1. [x] **Dado** o Playnite em tela cheia aberto no PC, sem jogo e sem o modo comum, **quando** iniciar a transmissão pelo Moonlight, **então** o `app.log` diz `launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in N ms`, depois `started ...; an instance was already open: no`, e o Playnite aparece em tela cheia no tablet (a área de trabalho pode aparecer por alguns segundos); biblioteca e configurações do Playnite continuam como estavam (o `--shutdown` salva ao sair). _Automatizado (TA4b): o gate fecha, reabre e registra `reopening ... closed in N ms`; o Playnite real aparecer no tablet fica no uso do dia a dia._
2. [ ] **Quando** abrir o jogo de administrador e usar o combo de fechar o jogo, **então** o jogo fecha (antes o `app.log` recusava com a linhagem `<jogo> <- Playnite.FullscreenApp <- (gone)`).
3. [x] **Quando** fechar o Playnite, **então** a transmissão termina (como no teste do D-STREAM-NAO-PARA). _Automatizado (TA4b): fechar o Playnite termina o porteiro com saída 0._
4. [x] **Dado** um jogo aberto no PC, **quando** iniciar a transmissão, **então** o `app.log` diz `not reopening ...: GameRunning` e nada é fechado. _Automatizado (TA4b): `GameRunning` não fecha nada._ O modo comum aberto sem jogo é reaberto em tela cheia (adendo 10 do ADR 0062).
5. Sem objeto desde o PV13d (a chave saiu).

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo. Se o `--shutdown` não fizer o Playnite sair, o `app.log` diz `it did not close within 15 s` e a transmissão segue como antes; anote isso.
