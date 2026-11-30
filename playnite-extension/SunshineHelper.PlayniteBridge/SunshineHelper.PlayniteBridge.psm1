# SunshineHelper bridge for Playnite (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md).
#
# What it does:
# - When Playnite starts a game, it writes the game's name, the process id and the install folder
#   to %LOCALAPPDATA%\SunshineHelper\playnite-game.json, so SunshineHelper can show
#   "Super Mario Odyssey" instead of "SuperOdysseyRecomp" in its alerts. When the game stops, it
#   deletes that file.
# - In Fullscreen mode, it mutes Playnite's background music while the game runs and turns it back
#   on when the game stops (ADR 0022, section 5): Playnite starts the music again when the screen
#   changes mode (an HDR switch), even with a game open. It only turns back on music it muted
#   itself, noted in %LOCALAPPDATA%\SunshineHelper\playnite-music-muted.json; music the person
#   muted stays muted. If Playnite closes while the game runs, the music comes back the next time
#   Playnite starts.
#
# Each step about the music, and any error, goes to Playnite's own log (playnite.log, lines
# starting with "SunshineHelper bridge:"), so a test on the PC shows what happened.
#
# What it does not do: it reads nothing else from Playnite, changes no other setting, writes no
# other file of its own, opens no network connection and starts no program. Any error is
# swallowed: this script runs on Playnite's own thread and must never get in its way.
# The file is plain ASCII on purpose: PowerShell 5.1 reads a script without a BOM as ANSI.

function Write-SunshineHelperLog {
    param([string]$text, [switch]$warning)

    try {
        if ($null -eq $__logger) {
            return
        }

        if ($warning) {
            $__logger.Warn('SunshineHelper bridge: ' + $text)
        }
        else {
            $__logger.Info('SunshineHelper bridge: ' + $text)
        }
    }
    catch {
        # The log is only a help.
    }
}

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

        $record = [ordered]@{
            schemaVersion    = 1
            name             = [string]$game.Name
            processId        = $processId
            installDirectory = [string]$game.InstallDirectory
            startedAt        = (Get-Date).ToUniversalTime().ToString('o')
        }

        Write-SunshineHelperFile (Get-SunshineHelperFile 'playnite-game.json') $record
    }
    catch {
        # Nothing to do: the game name is only a nicety.
    }
}

function Hide-SunshineHelperMusic {
    try {
        # Only Fullscreen mode plays background music.
        $mode = "$($PlayniteApi.ApplicationInfo.Mode)"
        if ($mode -ne 'Fullscreen') {
            Write-SunshineHelperLog ("game started in mode '" + $mode + "': the music is left alone")
            return
        }

        $settings = $PlayniteApi.ApplicationSettings.Fullscreen
        if ($null -eq $settings) {
            Write-SunshineHelperLog 'game started: Playnite gave no Fullscreen settings, the music is left alone' -warning
            return
        }

        if ($settings.IsMusicMuted) {
            # Already muted (by the person, or by an earlier game still running): leave it as it is.
            Write-SunshineHelperLog 'game started: the music was already muted, left as it is'
            return
        }

        # The note comes first: if something fails between the two steps, the worst left behind
        # is a note with the music still on, and turning it "back" on changes nothing.
        $record = [ordered]@{
            schemaVersion = 1
            mutedAt       = (Get-Date).ToUniversalTime().ToString('o')
        }
        Write-SunshineHelperFile (Get-SunshineHelperFile 'playnite-music-muted.json') $record
        $settings.IsMusicMuted = $true
        Write-SunshineHelperLog ('game started: music muted (now muted: ' + $settings.IsMusicMuted + ')')
    }
    catch {
        # The music is only a nicety too.
        Write-SunshineHelperLog ('could not mute the music: ' + $_.Exception.Message) -warning
    }
}

function Show-SunshineHelperMusic {
    try {
        $path = Get-SunshineHelperFile 'playnite-music-muted.json'
        if (-not (Test-Path -LiteralPath $path)) {
            # Not muted by this extension: the person's choice stays.
            Write-SunshineHelperLog 'no music muted by this extension to turn back on'
            return
        }

        $settings = $PlayniteApi.ApplicationSettings.Fullscreen
        if ($null -eq $settings) {
            # Keep the note, so a later start tries again.
            Write-SunshineHelperLog 'Playnite gave no Fullscreen settings, the music stays muted for now' -warning
            return
        }

        $settings.IsMusicMuted = $false
        Remove-Item -LiteralPath $path -Force
        Write-SunshineHelperLog ('music turned back on (now muted: ' + $settings.IsMusicMuted + ')')
    }
    catch {
        # Same as above.
        Write-SunshineHelperLog ('could not turn the music back on: ' + $_.Exception.Message) -warning
    }
}

function OnApplicationStarted {
    # Keep the version in step with extension.yaml: this line shows which copy Playnite loaded.
    Write-SunshineHelperLog ("loaded, version 0.2.1, mode '" + "$($PlayniteApi.ApplicationInfo.Mode)" + "'")

    # Playnite closed (or crashed) while a game ran: the music this extension muted comes back.
    Show-SunshineHelperMusic
}

function OnGameStarted {
    param($evnArgs)

    Write-SunshineHelperGame $evnArgs
    Hide-SunshineHelperMusic
}

function OnGameStopped {
    param($evnArgs)

    try {
        $path = Get-SunshineHelperFile 'playnite-game.json'
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    catch {
        # Nothing to do: the game name is only a nicety.
    }

    Show-SunshineHelperMusic
}
