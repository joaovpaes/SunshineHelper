# Pacote de diagnóstico v2: telas, GPU, controle e programas

- ID ou PR: T9b
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA4b

**Antes:** pacote de prévia instalado. Abra o **PowerShell** na pasta do app.

1. [ ] **Dado** o PC ligado, **quando** rodar `.\SunshineHelper.exe --diagnose | Out-String` e abrir o arquivo, **então** a seção 2 traz cada monitor ligado (resolução, taxa e HDR iguais aos de **Configurações › Sistema › Tela**), a placa de vídeo com a versão do driver e as versões do .NET, do Sunshine e do RTSS.
2. [ ] **Dado** uma sessão do Moonlight com o controle conectado, **quando** gerar de novo pelo PC, **então** a seção 2 diz `XInput controllers connected now: slots 0` (ou outro número) e `ViGEmBus driver: installed`.
3. [ ] **Dado** o mesmo arquivo, **quando** olhar a seção 5, **então** há uma linha `process:` para o Sunshine, o Playnite e o RTSS abertos, uma delas marcada `in front`, e linhas `focus` depois de abrir o overlay na sessão.
4. [ ] **Dado** o mesmo arquivo, **quando** olhar a seção 6, **então** não há aviso de monitores, GPU, ViGEmBus ou processos que não puderam ser lidos.
