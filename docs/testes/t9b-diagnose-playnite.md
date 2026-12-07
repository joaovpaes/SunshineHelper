# Pacote de diagnóstico v2: Playnite e estado

- ID ou PR: T9b
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA4b

**Antes:** pacote de prévia instalado e o Playnite usado nas últimas 2 horas. Abra o **PowerShell** na pasta do app.

1. [ ] **Dado** o Playnite usado há pouco, **quando** rodar `.\SunshineHelper.exe --diagnose --horas 2 | Out-String` e abrir o arquivo, **então** o Resumo tem uma linha `playnite`, a seção 2 mostra a versão, o modo, os temas e as extensões, e a linha do tempo tem linhas `· playnite ·`.
2. [ ] **Dado** o mesmo arquivo, **quando** olhar a seção 5, **então** aparece `session: nothing pending` e `pause: no frozen game`.
3. [ ] **Dado** um jogo congelado pelo overlay, **quando** gerar de novo, **então** a seção 5 diz o nome do jogo e o PID; descongele depois.
4. [ ] **Dado** o mesmo arquivo, **quando** procurar (Ctrl+F) o seu e-mail e o seu usuário do Windows, **então** nada é encontrado.
