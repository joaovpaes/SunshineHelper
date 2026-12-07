# Pacote de diagnóstico v2: última sessão e eventos do Windows

- ID ou PR: T9b
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: TA4b: `scripts/ci-smoke-published.ps1` (seção 4) (cabeçalho da última sessão e linha `Windows event logs`, com um evento do Application escrito na hora); a janela de 2 min antes e 10 min depois e `--horas` têm teste de unidade (`LastSessionAndWindowsEventsTests`) e o passo 3 do TA4

**Antes:** pacote de prévia instalado. Abra o **PowerShell** na pasta do app.

1. [x] **Dado** uma sessão do Moonlight iniciada e encerrada há mais de 15 minutos, **quando** rodar `.\SunshineHelper.exe --diagnose | Out-String` e abrir o arquivo, **então** o cabeçalho diz `--diagnose (last session)`, a janela começa 2 minutos antes da sessão e termina 10 minutos depois do fim. _Automatizado (TA4b): cabeçalho `last session`; a janela em si é teste de unidade._
2. [x] **Dado** uma sessão em andamento, **quando** gerar de novo pelo PC, **então** a janela termina na hora atual. _Automatizado (TA4b): janela até agora: teste de unidade._
3. [x] **Dado** o mesmo arquivo, **quando** olhar a seção 2, **então** há a linha `Windows event logs: N relevant events` e a seção 6 não diz que um log de eventos não pôde ser lido. _Automatizado (TA4b): linha `Windows event logs: N relevant events` e sem aviso de log não lido._
4. [x] **Dado** o mesmo arquivo, **quando** rodar com `--horas 1`, **então** o cabeçalho diz `--diagnose (--horas 1)` e a janela é de 1 hora. _Automatizado (TA4b): `--horas` no passo 3 do `ci-smoke-published.ps1`._
