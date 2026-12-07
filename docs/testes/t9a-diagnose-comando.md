# Pacote de diagnóstico v2 pela linha de comando

- ID ou PR: T9a
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: TA4: `scripts/ci-smoke-published.ps1` (`--diagnose`: caminho, seções, privacidade, tamanho, `--horas`)

**Antes:** pacote de prévia instalado e o caminho do log do Sunshine preenchido. Abra o **PowerShell** na pasta do app.

1. [ ] **Dado** o app aberto na bandeja, **quando** rodar `.\SunshineHelper.exe --diagnose | Out-String`, **então** aparece um caminho terminado em `diagnosticos\diagnostico-AAAAMMDD-HHMM.md`, nenhuma janela abre e o app da bandeja continua igual.
2. [ ] **Dado** o arquivo do passo 1, **quando** abrir no Bloco de Notas, **então** ele tem as seções 1 a 6, linhas do `app` e do `sunshine` na linha do tempo e menos de 200 KB.
3. [ ] **Dado** o arquivo do passo 1, **quando** procurar (Ctrl+F) o seu nome de usuário do Windows, o nome do PC e o IP do celular, **então** nada é encontrado; no lugar aparecem `<user>`, `<pc>` e `<ip>`.
4. [ ] **Dado** o app fechado, **quando** rodar `.\SunshineHelper.exe --diagnose --horas 24 | Out-String`, **então** o arquivo sai do mesmo jeito e a linha do tempo mostra o dia (`12-05 10:00:05.000`).
5. [ ] **Dado** um número errado, **quando** rodar `.\SunshineHelper.exe --diagnose --horas 0 2>&1 | Out-String`, **então** aparece `--horas needs a whole number from 1 to 168` e nenhum arquivo novo é criado.
