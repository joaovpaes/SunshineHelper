# Mouse, barra e tela preta só na transmissão do Playnite

- ID ou PR: PV14
- Versão: —
- Situação: pendente
- Destino: S-ADB (tablet)

**Antes:** app, Trigger e porteiro deste PR na pasta do app (o Trigger novo é o que manda o nome do app). O app do
Playnite no Sunshine abre pelo porteiro (`SunshineHelper.LaunchWait.exe`). Interruptores de fábrica (todos ligados).

Os dois passos do app Desktop saíram em 2026-12-22 (decisão do João): sem os comandos do Trigger no atalho, outro app do
Sunshine não aciona o app.

No tablet (AP4):

1. [ ] **Dado** o Moonlight na lista de apps, **quando** abrir **Playnite**, **então** o mouse some, a barra se oculta e a tela preta
   fica atrás do Playnite (`app.log`: `streamed app: named True, opens through the gate True` e `cursor: hidden for the session`).
2. [ ] **Dado** o Playnite aberto, **quando** trocar de perfil no overlay, **então** o mouse continua escondido e a barra
   continua oculta.
3. [ ] **Dado** o Playnite aberto, **quando** voltar à lista do Moonlight e abrir o Playnite de novo, **então** o mouse
   continua escondido e a linha **Mouse** do overlay não diz "Indisponível". No log: `resumed True`.
4. [ ] **Dado** o Playnite aberto, **quando** sair pelo Moonlight, **então** o mouse e a barra voltam como estavam.

**Se algo falhar:** linhas `channel#1009`, `cursor`, `taskbar` e `backdrop` do `app.log`. Se o passo 1 disser
`opens through the gate False`, conferir no Sunshine se o campo Command do app do Playnite começa pelo porteiro.
