# Permitir fechar jogos de administrador (tela Geral)

- ID ou PR: PR D2b do ADR 0017
- Versão: —
- Situação: testado no PC

**Antes:** passou em 2026-11-28. o pacote de prévia (o botão precisa do `SunshineHelper.Trigger.exe` ao lado do app); feche o app aberto e abra o do pacote. Sem transmissão. A tarefa rodou num PowerShell comum, sem aviso, e deu `10`.

1. [x] **Dado** Geral → "Jogos que rodam como administrador", **quando** abrir, **então** aparece "Não permitido.", **Permitir** ligado e **Remover** desligado.
2. [x] **Dado** o botão Permitir, **quando** clicar e responder **Não** no aviso do Windows, **então** aparece "Cancelado no aviso do Windows. Nada mudou." e a situação não muda.
3. [x] **Dado** o botão Permitir, **quando** responder **Sim**, **então** aparece "Pronto: permitido.", a situação vira "Permitido.", Permitir desliga e Remover liga.
4. [x] **Dado** a permissão dada, **quando** conferir, **então** existe `C:\Program Files\SunshineHelper\SunshineHelper.Trigger.exe`, o Agendador mostra "SunshineHelper Close Elevated Game" e o app continua **sem** administrador (Elevado = Não).
5. [x] **Dado** um PowerShell **comum**, **quando** rodar `schtasks /Run /TN "SunshineHelper Close Elevated Game"` e `schtasks /Query /TN "SunshineHelper Close Elevated Game" /V /FO LIST | Select-String "Resultado|Result"`, **então** responde "ÊXITO" sem aviso do Windows e o último resultado é `10` (recusou de propósito: sem jogo).
