# Playnite in the tablet test (tablet_e2e.ps1): its list, finding, opening and leaving a game, and whether it hears the controller. Only
# functions; the settings of the run, Check and Note come from tablet_e2e.ps1.

# ---- Playnite ---------------------------------------------------------------------------------------------------------

function Get-PlayniteLog { Read-Shared (Join-Path $env:APPDATA 'Playnite\playnite.log') }

# The last "a game is starting" line of Playnite's log (not shown anywhere: it has the game's name).
function Get-LastGameStart { @((Get-PlayniteLog) -split "`n" -match '\|GamesEditor:Starting ')[-1] }

# The last game Playnite started is one of $Ids.
function Test-LastStart([string[]]$Ids) {
    $line = Get-LastGameStart
    return [bool]@($Ids | Where-Object { $_ -and $line -like "*, $_, *" }).Count
}

# The id, in Playnite's library, of the last game its list drew as selected, if that was after $From. Playnite only tells it
# by complaining of a logo it did not find; a game with a logo is not told, and then nothing is opened. The time is the one
# Playnite wrote in the line, not when the line was read: neither an old line nor a late one counts for a newer press.
function Get-SelectedGame([datetime]$From) {
    $last = [regex]::Match((Get-PlayniteLog),
        '(?m)^(\d\d-\d\d \d\d:\d\d:\d\d\.\d{3})[^\n]*\\ExtraMetadata\\Games\\([0-9a-f-]{36})\\', 'RightToLeft')
    if ($last.Success -and [datetime]::ParseExact($last.Groups[1].Value, 'dd-MM HH:mm:ss.fff', $null) -ge $From) { $last.Groups[2].Value }
}

# Moves one place and tells whether $Id was selected from that press on.
function Test-Selected([string]$Button, [string]$Id, [int]$Seconds = 1) {
    $from = Get-Date
    Press $Button; Start-Sleep $Seconds
    return (Get-SelectedGame $from) -eq $Id
}

# Goes along the list until the game $Id is the selected one: near $Right, the place it had when jr-map.json was written,
# and up to 10 places further, because a new game pushes the next ones (D-E2E-JOGO-ERRADO). False: it was not seen.
# Each find is proved: with no press on its way any more, leaving it and coming back must select it again. Presses that
# arrive late (up to 2 s) would otherwise go past it, and a neighbor with a logo would not tell.
function Select-Game([int]$Right, [string]$Id) {
    if (-not $Id) { return $false }
    $far = [Math]::Max(0, $Right - 3)
    if ($far) { Press right -Times $far }
    Start-Sleep 1
    if (-not $far -and -not (Test-Selected right $Id 2) -and (Test-Selected left $Id 2)) { return $true }   # the first one of all
    foreach ($step in 1..($Right - $far + 10)) {
        if (-not (Test-Selected right $Id)) { continue }
        Start-Sleep 1
        if (-not (Test-Selected left $Id 2) -and (Test-Selected right $Id 2)) { return $true }
    }
    return $false
}
function Reset-PlayniteList {
    foreach ($button in $jrMap.listReset.press) { Press $button; Start-Sleep -Milliseconds 900 }
    Start-Sleep 2
    Restore-ListView
}

# Playnite's list is one row or a grid: its setting HorizontalLayout, which it writes when it closes. "Right N times" needs the
# row: in the grid no press goes past the end of a line. B on the list changes one for the other in some themes
# (D-E2E-VISTA-GRADE).
$listSettings = Join-Path $env:APPDATA 'Playnite\fullscreenConfig.json'
function Test-RowView { (Read-Shared $listSettings | ConvertFrom-Json).HorizontalLayout -ne $false }

# Past Playnite's lock screen, to the list in one row. The first time, its picture right after the reset is kept.
function Open-PlayniteList {
    Press a; Start-Sleep 4
    if (-not (Test-RowView)) { Press b; Start-Sleep 2 }
    if (-not $script:listView) { Reset-PlayniteList; $script:listView = Get-ScreenPrint }
}

# Back to the row when B changed the view in the middle of a session: told by that picture.
function Restore-ListView {
    if (-not $script:listView -or (Compare-ScreenPrint $script:listView (Get-ScreenPrint)) -le 25) { return }
    Press b; Start-Sleep 2
    $left = Compare-ScreenPrint $script:listView (Get-ScreenPrint)
    if ($left -le 25) { Note "Playnite's list was in the other view; put back with B"; return }
    Press b; Start-Sleep 2
    Note "Playnite's list does not look as it did at the start ($left% different)"
}

# ---- Playnite's input --------------------------------------------------------------------------------------------------

function Test-PlayniteResponds([string]$When) {
    # The overlay combo can leave a Playnite panel open behind it (D-OVERLAY-PLAYNITE-ENTRADA): close it and try again.
    foreach ($try in 1, 2) {
        $one = Get-ScreenPrint; Start-Sleep -Milliseconds 1500; $two = Get-ScreenPrint
        $noise = Compare-ScreenPrint $one $two
        Press right; Start-Sleep -Milliseconds 1500
        $moved = Compare-ScreenPrint $two (Get-ScreenPrint)
        if ($moved -gt $noise + 1.5) { Press left }
        else {
            # The selection may be at the end of a row, where right goes nowhere.
            Press left; Start-Sleep -Milliseconds 1500
            $moved = Compare-ScreenPrint $two (Get-ScreenPrint)
            if ($moved -gt $noise + 1.5) { Press right }
        }
        if ($moved -gt $noise + 1.5 -or $try -eq 2) { break }
        Note "Playnite did not move $When; pressed B once (a panel open?) and tried again"
        Press b; Start-Sleep 1
    }
    Check "Playnite answers the controller $When" ($moved -gt $noise + 1.5) "screen changed $moved%, still $noise%"
}

# With the overlay open the d-pad must not reach Playnite: the screen behind is the same after closing.
function Test-PlayniteDeaf([string]$When) {
    Start-Sleep 2
    $one = Get-ScreenPrint; Start-Sleep -Milliseconds 1500; $before = Get-ScreenPrint
    $noise = Compare-ScreenPrint $one $before
    Open-Overlay
    Press right -Times 2; Press down
    Close-Overlay; Start-Sleep -Milliseconds 800
    $changed = Compare-ScreenPrint $before (Get-ScreenPrint)
    Check "Playnite gets no command with the overlay $When" ($changed -le $noise + 1.5) "screen changed $changed%, still $noise%; known: D-OVERLAY-PLAYNITE-ENTRADA"
    if ($changed -gt $noise + 1.5) { Press b }   # a panel the combo opened in Playnite (D-OVERLAY-PLAYNITE-ENTRADA)
}

# ---- One game ----------------------------------------------------------------------------------------------------------

# Picks the game on Playnite's list and waits for it to take the front by itself (D-JOGO-ATRAS-DO-PLAYNITE).
# Puts Playnite's selection on $Jr and opens nothing. False: it was not found, and the case says so.
function Find-Game([string]$Jr, [int]$Right) {
    Reset-PlayniteList
    # On another view (or on Playnite's "game running" screen), "right N times" would open some other game.
    if ($script:listView -and (Compare-ScreenPrint $script:listView (Get-ScreenPrint)) -gt 25) {
        Check "Playnite's list on screen to open $Jr" $false 'nothing was pressed'
        return $false
    }
    $found = Select-Game $Right $jrMap.$Jr.id
    if (-not $found) { Reset-PlayniteList; $found = Select-Game $Right $jrMap.$Jr.id }   # a late press may have gone past it
    Check "$Jr is the game selected on Playnite's list" $found $(if (-not $found) { 'nothing was opened; check its "right" and "id" in jr-map.json' })
    return $found
}

function Open-Game([string]$Jr, [int]$Right, [string[]]$Programs) {
    $mark = Get-LogMark
    if (-not (Find-Game $Jr $Right)) { return $false }
    $before = Get-LastGameStart
    Press a; Start-Sleep 2; Press a
    if ((Wait-Until { (Get-LastGameStart) -ne $before } 20) -and -not (Test-LastStart @($jrMap.$Jr.id))) {
        Check "the game Playnite started is $Jr" $false 'it is another one: the test stops here; see whether it is still open'
        throw 'CANCELLED'
    }
    $ok = Wait-Until { $Programs -contains (Get-ForegroundName) } 120
    $behind = @(Get-Process -Name $Programs -ErrorAction SilentlyContinue).Count -gt 0
    Check "$Jr is in front" $ok $(if (-not $ok) { "in front: $(Get-ForegroundName); $(if ($behind) { 'the game is running behind' } else { 'the game is not running' })" })
    Check "the curtain did not give up waiting for $Jr" ((Get-LogSince $mark) -notmatch 'gave up waiting')
    # Left running behind, it would spoil the next blocks.
    if (-not $ok -and $behind) { Stop-Process -Name $Programs -Force -ErrorAction SilentlyContinue }
    return $ok
}

# The game's own menu is on screen: its points are white in two looks.
function Test-QuitMenu($Bar) {
    foreach ($look in 1, 2) {
        $print = Get-ScreenPrint
        foreach ($point in $Bar) { if ($print[$point[1] * 96 + $point[0]] -lt 190) { return $false } }
        Start-Sleep -Milliseconds 700
    }
    return $true
}

# Leaves by the game's own menu, as the person does. False when the menu never showed.
function Invoke-QuitByMenu([string]$Jr, $Quit) {
    # A change of HDR with the game open came before the game that stayed stuck (D-JOGO-PRESO-APOS-SAIR).
    Open-Tab 2
    $hdr = (Get-Asked).Hdr
    Test-Change @{ Hdr = (Get-TestValues 'Hdr')[0] } 'HDR changed before leaving'
    Test-Change @{ Hdr = $hdr } 'HDR back before leaving'
    Close-Tab
    $found = $false
    foreach ($try in 1..12) {
        if (Test-QuitMenu $Quit.bar) { $found = $true; break }
        Press a; Start-Sleep 10
    }
    if (-not $found) { Note "${Jr}: its menu was never recognized; left by closing the window instead"; return $false }
    foreach ($button in $Quit.press) { Press $button; Start-Sleep -Milliseconds 700 }
    Start-Sleep 2
    Keep-Shot "quit-$Jr"
    foreach ($button in $Quit.confirm) { Press $button }
    return $true
}

# Leaving from inside the game, by its menu when jr-map.json tells how; otherwise the PC closes the window, as the
# game's own "quit" does (the app is not asked either way).
function Test-QuitFromInside([string]$Jr, [string]$Game) {
    $mark = Get-LogMark
    $byMenu = $jrMap.$Jr.quit -and (Invoke-QuitByMenu $Jr $jrMap.$Jr.quit)
    $script:gone = $false
    $looks = @(Watch-Screen "inside-$Jr" {
            if (-not $byMenu) {
                Get-Process -Name $Game -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | ForEach-Object { $_.CloseMainWindow() }
            }
            # The PC cannot close an administrator game's window: nothing to judge then. JR2 is one, and João left it from
            # inside by hand (2026-12-22): no note for it.
            $script:deaf = -not $byMenu -and -not (Wait-Until { -not (Get-Process -Name $Game -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 }) } 10)
            if ($script:deaf) { return }
            $asked = [System.Diagnostics.Stopwatch]::StartNew()
            $script:gone = Wait-Until { -not (Get-Process -Name $Game -ErrorAction SilentlyContinue) } 90
            $script:goneSeconds = [int]$asked.Elapsed.TotalSeconds
            Start-Sleep 8
        })
    if ($script:deaf) {
        if ($Jr -ne 'JR2') { Note "${Jr}: it did not obey the window close (administrator game?); needs its menu in jr-map.json" }
        return
    }
    Check "$Jr process ends after leaving from inside" $script:gone "$($script:goneSeconds) s; known: D-JOGO-PRESO-APOS-SAIR"
    if (-not $script:gone) { Stop-Process -Name $Game -Force -ErrorAction SilentlyContinue; Start-Sleep 5 }
    Check "curtain shown when $Jr is left from inside" ((Get-LogSince $mark) -match 'curtain#\d+: shown \((Close|GameEnded)\)') 'known: D-CORTINA-SAIDA-PELO-JOGO'
    Test-NoConsole $looks "while $Jr was left from inside"
    Check 'Playnite back in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 20) (Get-ForegroundName)
}
