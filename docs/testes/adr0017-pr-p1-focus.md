# A tarefa de administrador ganha a operação focus

- ID ou PR: PR P1 do adendo do ADR 0017
- Versão: —
- Situação: automatizado
- Destino: E48d: TA3 e TA3b: `ElevatedCloseFocusRulesTests` (focus só no app; sem a janela por cima, 18; as outras operações nunca alcançam o app, 13), `ElevatedCloseSetupStateTests` (versão diferente pede Atualizar) e `scripts/ci-smoke-elevated-task.ps1` (instalar pela tarefa real)

**Antes:** o app passa a usar a operação só no P2; aqui só se confere o auxiliar.

1. [ ] **Dado** Geral → "Fechar o jogo", **quando** aparecer **Atualizar**, clicar e aceitar o aviso do Windows, **então** o botão volta ao normal.
2. [ ] **Dado** o app aberto e o overlay fechado, **quando** rodar o PowerShell abaixo (sem administrador), **então** o resultado é **18**; trocando `focus` por `close`, **13**.
3. [ ] **Dado** um jogo de administrador, **quando** fechar, pausar e usar "Janelas", **então** tudo igual aos roteiros do D2c e do PR I2.

```powershell
$p = Get-Process SunshineHelper | Select-Object -First 1
$svc = New-Object -ComObject Schedule.Service; $svc.Connect()
$t = $svc.GetFolder('\').GetTask('SunshineHelper Close Elevated Game')
$null = $t.RunEx(@('focus', "$($p.Id)", "$($p.StartTime.ToFileTime())"), 0, 0, '')
Start-Sleep 3; $t.LastTaskResult
```
