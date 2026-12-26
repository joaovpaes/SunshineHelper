# The first stream of the day in the tablet test (tablet_e2e.ps1): the block `copia-JR2`. With its automatic backup on, the first Playnite of
# the day makes the backup, opens itself again and ends, so the game comes from a program that is gone. The app must still freeze and close it
# when it runs as administrator (section 9 of ADR 0017, D-PAUSA-ADMIN-PLAYNITE-BACKUP). Nothing of Playnite is changed: its settings are only
# read. Only functions; the settings of the run, Check and Note come from tablet_e2e.ps1.

# When Playnite made its last backup; nothing with the automatic backup off.
function Get-LastBackup {
    $config = Read-Shared (Join-Path $env:APPDATA 'Playnite\config.json') | ConvertFrom-Json
    if ($config.AutoBackupEnabled) { [datetime]$config.LastAutoBackup }
}

# The Playnite on screen has no living parent: the gate opened another one, which opened this one and ended.
function Test-PlayniteReopened {
    $playnite = Get-CimInstance Win32_Process -Filter "Name = 'Playnite.FullscreenApp.exe'" | Select-Object -First 1
    return [bool]($playnite -and -not (Get-Process -Id $playnite.ParentProcessId -ErrorAction SilentlyContinue))
}

# Everything in one stream: the next one opens Playnite with nothing to back up.
function Invoke-BackupBlock([string]$Jr) {
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    Test-Case "25-$Jr" "${Jr}: primeira transmissão do dia, com a cópia de segurança do Playnite" {
        $last = Get-LastBackup
        if (-not $last -or $last.Date -ge (Get-Date).Date) {
            Check 'Playnite has a backup to make' $false "nothing was opened: run it as the first stream of the day, with Playnite's automatic backup on"
            return
        }
        try {
            Start-Stream
            Check 'Playnite made its backup in this stream' (Wait-Until { (Get-LastBackup) -gt $last } 20)
            Check 'the Playnite on screen was opened by one that has ended' (Test-PlayniteReopened)
            if (-not (Open-Game $Jr $jrMap.$Jr.right $programs)) { return }
            $game = Get-ForegroundName
            Start-Sleep 25   # menus and loading
            $mark = Get-LogMark
            Open-Overlay
            $frozen = Wait-Until { Test-Frozen $game } 10
            Check 'the overlay froze the administrator game' $frozen
            Check 'the administrator helper refused nothing' ((Get-LogSince $mark) -notmatch 'not started by Sunshine')
            if (-not $frozen) { return }   # the presses below would reach the game too
            Close-Overlay
            Check 'the game goes on once the overlay leaves' (Wait-Until { -not (Test-Frozen $game) } 15)
            Open-Overlay
            if (-not (Wait-Until { Test-Frozen $game } 10)) { throw 'the second time the overlay did not freeze the game.' }
            Press down; Press a; Press a   # Close game, and yes
            Check 'the overlay closed the game' (Wait-Until { -not (Get-Process -Name $programs -ErrorAction SilentlyContinue) } 40)
            Check 'Playnite back in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
        } finally { if (Get-Session) { Stop-Session 'after the first stream of the day' } }
    }
}
