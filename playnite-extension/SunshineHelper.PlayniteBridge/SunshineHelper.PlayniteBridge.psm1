# SunshineHelper bridge for Playnite (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md).
#
# What it does: when Playnite starts a game, it writes the game's name, the process id and the
# install folder to %LOCALAPPDATA%\SunshineHelper\playnite-game.json, so SunshineHelper can show
# "Super Mario Odyssey" instead of "SuperOdysseyRecomp" in its alerts. When the game stops, it
# deletes that file.
#
# What it does not do: it reads nothing else from Playnite, writes no other file, opens no
# network connection and starts no program. Any error is swallowed: this script runs on
# Playnite's own thread and must never get in its way.
# The file is plain ASCII on purpose: PowerShell 5.1 reads a script without a BOM as ANSI.

function Get-SunshineHelperGameFile {
    $base = [Environment]::GetFolderPath('LocalApplicationData')
    return (Join-Path (Join-Path $base 'SunshineHelper') 'playnite-game.json')
}

function OnGameStarted {
    param($evnArgs)

    try {
        $game = $evnArgs.Game
        if ($null -eq $game -or [string]::IsNullOrWhiteSpace($game.Name)) {
            return
        }

        $processId = 0
        if ($null -ne $evnArgs.StartedProcessId) {
            $processId = [int]$evnArgs.StartedProcessId
        }

        $record = [ordered]@{
            schemaVersion    = 1
            name             = [string]$game.Name
            processId        = $processId
            installDirectory = [string]$game.InstallDirectory
            startedAt        = (Get-Date).ToUniversalTime().ToString('o')
        }

        $path = Get-SunshineHelperGameFile
        $folder = Split-Path -Parent $path
        if (-not (Test-Path -LiteralPath $folder)) {
            New-Item -ItemType Directory -Path $folder -Force | Out-Null
        }

        # Written to a temporary file and renamed, so SunshineHelper never reads half of it.
        $temp = $path + '.tmp'
        $utf8 = New-Object System.Text.UTF8Encoding($false)
        [System.IO.File]::WriteAllText($temp, ($record | ConvertTo-Json -Compress), $utf8)
        Move-Item -LiteralPath $temp -Destination $path -Force
    }
    catch {
        # Nothing to do: the game name is only a nicety.
    }
}

function OnGameStopped {
    param($evnArgs)

    try {
        $path = Get-SunshineHelperGameFile
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    catch {
        # Same as above.
    }
}
