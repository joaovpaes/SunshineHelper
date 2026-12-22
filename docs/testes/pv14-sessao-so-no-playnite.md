# Mouse, barra e tela preta só na transmissão do Playnite

- ID ou PR: PV14
- Versão: —
- Situação: automatizado
- Destino: `tools/tablet_e2e.ps1`: passo 2 no caso 06; a linha **Mouse** no caso 10e

**Antes:** app, Trigger e porteiro deste PR na pasta do app (o Trigger novo é o que manda o nome do app). O app do
Playnite no Sunshine abre pelo porteiro (`SunshineHelper.LaunchWait.exe`). Interruptores de fábrica (todos ligados).

Os dois passos do app Desktop saíram em 2026-12-22 (decisão do João): sem os comandos do Trigger no atalho, outro app do
Sunshine não aciona o app.

No tablet (AP4):

1. [x] **Dado** o Moonlight na lista de apps, **quando** abrir **Playnite**, **então** o mouse some, a barra se oculta e a tela preta
   fica atrás do Playnite. No log: `streamed app: named True, opens through the gate True` e `cursor: hidden for the session`.
   _2026-12-22, `main` c265885: 2 vezes no AP3 e 1 no AP2._
2. [ ] **Dado** o Playnite aberto, **quando** trocar a resolução, o HDR ou o FPS no overlay, **então** o mouse continua
   escondido e a barra continua oculta. No log: `change module 'session-taskbar': Changed`, sem `taskbar: auto-hide back off`
   antes do fim. _2026-12-22, `main` c265885, AP2: falhou, a barra voltou (D-BARRA-TROCA-NO-MEIO). Corrigido no #581; falta ver
   no aparelho, no teste automático._
3. [x] **Dado** o Playnite aberto, **quando** voltar à lista do Moonlight e abrir o Playnite de novo, **então** o mouse
   continua escondido e a linha **Mouse** do overlay não diz "Indisponível". No log: `resumed True` e, depois,
   `cursor: hidden for the session`. _2026-12-22, `main` c265885: 3 de 3 no AP2, pelo log._
4. [x] **Dado** o Playnite aberto, **quando** sair pelo Moonlight, **então** o mouse e a barra voltam como estavam. No log:
   `taskbar: auto-hide back off` e `reverted=ok`. _2026-12-22, `main` c265885, no AP3._

**Se algo falhar:** linhas `channel#1009`, `cursor`, `taskbar` e `backdrop` do `app.log`. Se o passo 1 disser
`opens through the gate False`, conferir no Sunshine se o campo Command do app do Playnite começa pelo porteiro.
