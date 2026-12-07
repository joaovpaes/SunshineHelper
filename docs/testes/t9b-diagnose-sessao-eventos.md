# Pacote de diagnóstico v2: última sessão e eventos do Windows

- ID ou PR: T9b
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA4b

**Antes:** pacote de prévia instalado. Abra o **PowerShell** na pasta do app.

1. [ ] **Dado** uma sessão do Moonlight iniciada e encerrada há mais de 15 minutos, **quando** rodar `.\SunshineHelper.exe --diagnose | Out-String` e abrir o arquivo, **então** o cabeçalho diz `--diagnose (last session)`, a janela começa 2 minutos antes da sessão e termina 10 minutos depois do fim.
2. [ ] **Dado** uma sessão em andamento, **quando** gerar de novo pelo PC, **então** a janela termina na hora atual.
3. [ ] **Dado** o mesmo arquivo, **quando** olhar a seção 2, **então** há a linha `Windows event logs: N relevant events` e a seção 6 não diz que um log de eventos não pôde ser lido.
4. [ ] **Dado** o mesmo arquivo, **quando** rodar com `--horas 1`, **então** o cabeçalho diz `--diagnose (--horas 1)` e a janela é de 1 hora.
