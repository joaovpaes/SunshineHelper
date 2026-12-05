# Pacote de diagnóstico não mostra o número da conta Steam

- ID ou PR: F-4
- Versão: v0.1.0-preview.22
- Situação: passou (2026-12-05, preview.22; relato do autor)

**Antes:** prévia que inclui o F-4 instalada, Playnite com a biblioteca da Steam já aberta ao menos uma vez nas últimas horas.

1. [x] **Dado** o app aberto, **quando** clicar em "Gerar pacote de diagnóstico" na tela Log, **então** a lista do que foi ocultado mostra "Identificação da conta Steam".
2. [x] **Dado** o arquivo gerado, **quando** procurar por `Steam user ID`, **então** a linha termina em `<steamid>`, sem número.
