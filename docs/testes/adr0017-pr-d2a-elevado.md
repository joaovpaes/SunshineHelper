# Modo elevated-close do auxiliar, chamado à mão

- ID ou PR: PR D2a do ADR 0017
- Versão: —
- Situação: automatizado
- Destino: E48d: TA3 e TA3b: `ElevatedCloseChainTests` (close, kill, outro horário não encerra, fora do Sunshine recusado, nome proibido recusado), `ElevatedCloseRulesTests` (15, 13, 17) e `scripts/ci-smoke-elevated-task.ps1` (11 e 17 pela tarefa real)

**Antes:** código atualizado, **PowerShell como administrador** na pasta do projeto, uma transmissão com um jogo aberto pelo Playnite. Comando: `$g = Get-Process <processo-do-jogo>` e `dotnet run --project src\SunshineHelper.Trigger -- elevated-close close $g.Id $g.StartTime.ToFileTime(); $LASTEXITCODE`. Códigos: `0` feito, `11` não achou, `13` nome proibido, `15` não elevado, `17` não veio do Sunshine, `18` sem janela, `20` o Windows recusou, `30` erro inesperado.

1. [x] **Dado** um jogo aberto como administrador, **quando** rodar o comando, **então** mostra `0` e o jogo fecha; se não fechar com código `0`, use `kill` no lugar de `close`. _2026-11-28: `0` e fechou._
2. [ ] **Dado** o jogo aberto, **quando** usar `($g.StartTime.ToFileTime() + 1)`, **então** mostra `11` e nada fecha.
3. [x] **Dado** um programa comum (jogo sem administrador ou `Get-Process Playnite.FullscreenApp`), **quando** rodar, **então** mostra `15` e nada fecha. _2026-11-28: `15`._
4. [ ] **Dado** `$g = Get-Process explorer | Select-Object -First 1`, **quando** rodar, **então** mostra `13` e nada fecha.
5. [ ] **Dado** o Bloco de Notas aberto como administrador fora da transmissão (`$g = Get-Process notepad`), **quando** rodar, **então** mostra `17` e nada fecha.
