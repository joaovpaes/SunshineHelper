# Mouse, barra e tela preta só na transmissão do Playnite

- ID ou PR: PV14
- Versão: —
- Situação: pendente
- Destino: S-ADB (tablet), quando o roteiro do tablet abrir o app Desktop

**Antes:** app, Trigger e porteiro deste PR na pasta do app (o Trigger novo é o que manda o nome do app). O app do
Playnite no Sunshine abre pelo porteiro (`SunshineHelper.LaunchWait.exe`), e a lista do Sunshine tem também um app
**Desktop**, sem comando (hoje o PC de teste só tem o Playnite). Interruptores de fábrica (todos ligados).

No tablet (AP4):

1. [ ] **Dado** o Moonlight na lista de apps, **quando** abrir **Desktop**, **então** o mouse aparece, a barra de tarefas
   fica como estava e não há tela preta sobre os ícones (`app.log`: `streamed app: named True, opens through the gate False`).
2. [ ] **Dado** o Desktop aberto, **quando** abrir o overlay › Ajustes, **então** a linha "Mouse" fica apagada.
3. [ ] **Dado** o Desktop encerrado, **quando** abrir **Playnite**, **então** o mouse some, a barra se oculta e a tela preta
   fica atrás do Playnite (`app.log`: `streamed app: named True, opens through the gate True` e `cursor: hidden for the session`).
4. [ ] **Dado** o Playnite aberto, **quando** trocar de perfil no overlay, **então** o mouse continua escondido e a barra
   continua oculta.
5. [ ] **Dado** o Playnite aberto, **quando** sair pelo Moonlight, **então** o mouse e a barra voltam como estavam.

**Se algo falhar:** linhas `channel#1009`, `cursor`, `taskbar` e `backdrop` do `app.log`. Se o passo 3 disser
`opens through the gate False`, conferir no Sunshine se o campo Command do app do Playnite começa pelo porteiro.
