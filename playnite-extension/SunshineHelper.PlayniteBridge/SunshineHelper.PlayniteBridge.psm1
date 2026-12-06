# SunshineHelper bridge for Playnite (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md).
#
# What it does:
# - When Playnite starts a game, it writes the game's name, the process id and the install folder
#   to %LOCALAPPDATA%\SunshineHelper\playnite-game.json, so SunshineHelper can show
#   "Super Mario Odyssey" instead of "SuperOdysseyRecomp" in its alerts. When the game stops, it
#   deletes that file.
# - When Playnite starts, it deletes the note playnite-music-muted.json that version 0.2.0 could
#   leave behind. Version 0.3.0 no longer touches the music (ADR 0022, section 6): Playnite already
#   mutes it while a game runs, and what brings it back on a screen change is Playnite's own
#   "Mute when in background" option, which no extension can reach.
#
# What it does not do: it reads nothing else from Playnite, changes no setting, writes no other
# file, opens no network connection and starts no program. Any error is swallowed: this script
# runs on Playnite's own thread and must never get in its way.
# The file is plain ASCII on purpose: PowerShell 5.1 reads a script without a BOM as ANSI.

function Get-SunshineHelperFile {
    param([string]$name)

    $base = [Environment]::GetFolderPath('LocalApplicationData')
    return (Join-Path (Join-Path $base 'SunshineHelper') $name)
}

function Write-SunshineHelperFile {
    param([string]$path, $record)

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

function Remove-SunshineHelperFile {
    param([string]$name)

    try {
        $path = Get-SunshineHelperFile $name
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    catch {
        # Nothing to do: these files are only a nicety.
    }
}

function Write-SunshineHelperGame {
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

        # The library Playnite opened the game from (Steam, Epic, manual...); informational only.
        $source = ''
        if ($null -ne $game.Source -and -not [string]::IsNullOrWhiteSpace($game.Source.Name)) {
            $source = [string]$game.Source.Name
        }

        $record = [ordered]@{
            schemaVersion    = 1
            name             = [string]$game.Name
            processId        = $processId
            installDirectory = [string]$game.InstallDirectory
            source           = $source
            startedAt        = (Get-Date).ToUniversalTime().ToString('o')
        }

        Write-SunshineHelperFile (Get-SunshineHelperFile 'playnite-game.json') $record
    }
    catch {
        # Nothing to do: the game name is only a nicety.
    }
}

function OnApplicationStarted {
    # Leftover of version 0.2.0: the note only, never the music setting (the person's choice stays).
    Remove-SunshineHelperFile 'playnite-music-muted.json'
}

function OnGameStarted {
    param($evnArgs)

    Write-SunshineHelperGame $evnArgs
}

function OnGameStopped {
    param($evnArgs)

    Remove-SunshineHelperFile 'playnite-game.json'
}
