# Pacote de diagnóstico v2: Playnite e estado

- ID ou PR: T9b
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: TA4b: `scripts/ci-smoke-published.ps1` (seção 4) com uma pasta de Playnite de mentira, evento do Windows e `paused.json`; a privacidade também tem teste de unidade (`DiagnosticPackageScenarioTests`)

**Antes:** pacote de prévia instalado e o Playnite usado nas últimas 2 horas. Abra o **PowerShell** na pasta do app.

1. [x] **Dado** o Playnite usado há pouco, **quando** rodar `.\SunshineHelper.exe --diagnose --horas 2 | Out-String` e abrir o arquivo, **então** o Resumo tem uma linha `playnite`, a seção 2 mostra a versão, o modo, os temas e as extensões, e a linha do tempo tem linhas `· playnite ·`. _Automatizado (TA4b): resumo, versão, modo, temas, extensões e linhas `· playnite ·`._
2. [x] **Dado** o mesmo arquivo, **quando** olhar a seção 5, **então** aparece `session: nothing pending` e `pause: no frozen game`. _Automatizado (TA4b): `session: nothing pending` e `pause: no frozen game`._
3. [x] **Dado** um jogo congelado pelo overlay, **quando** gerar de novo, **então** a seção 5 diz o nome do jogo e o PID; descongele depois. _Automatizado (TA4b): `pause: <jogo> (PID n) frozen since` com um `paused.json` de exemplo._
4. [x] **Dado** o mesmo arquivo, **quando** procurar (Ctrl+F) o seu e-mail e o seu usuário do Windows, **então** nada é encontrado. _Automatizado (TA4b): e-mail, usuário, PC e IP não aparecem._
