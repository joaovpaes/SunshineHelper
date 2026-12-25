# The overlay in the tablet test (tablet_e2e.ps1): the controller's presses, opening and closing, watching the screen, the Adjust screen and every
# function of the tabs. Only functions; the settings of the run, Check and Note come from tablet_e2e.ps1.

# ---- Controller and overlay -------------------------------------------------------------------------------------------

function Press([string]$Buttons, [int]$Times = 1, [int]$Hold = 0) {
    for ($i = 0; $i -lt $Times; $i++) { Stop-IfCancelled; Invoke-Press $Buttons $Hold | Out-Null; Start-Sleep -Milliseconds 250 }
}

function Open-Overlay {
    $mark = Get-LogMark
    Press 'ls,rs' -Hold 1800   # the combo asks for 1.5 s; 1400 fell short on a fast press
    if (-not (Wait-Until { (Get-LogSince $mark) -match 'overlay#2001' } 8)) { throw 'the overlay did not open (LS + RS).' }
    Start-Sleep -Milliseconds 600
}
function Close-Overlay { Press b; Start-Sleep -Milliseconds 900 }
function Get-LogTime([string]$Log, [string]$Pattern) {
    $line = [regex]::Match($Log, "(?m)^(\S+ \S+) \[\w+\] [^\n]*?$Pattern")
    if ($line.Success) { [datetime]::ParseExact($line.Groups[1].Value, 'yyyy-MM-dd HH:mm:ss.fff', $null) }
}

# How long the overlay takes over a game (D-OVERLAY-DEMORA-SENTIDA). Told from app.log: the combo (held 1.5 s
# before this), the window on screen and, over an administrator game, the front; the slide in comes on top.
# The 150 ms budget (P13) is judged from the second opening: the first of a session costs more.
function Test-OverlayOpening {
    foreach ($n in 1..3) {
        $mark = Get-LogMark
        Open-Overlay
        $log = Get-LogSince $mark
        $fired = Get-LogTime $log "combo 'overlay' fired"
        $opened = Get-LogTime $log 'overlay: opened\s*$'
        $front = Get-LogTime $log 'took the front over'
        $openMs = [regex]::Match($log, 'open-ms=(\d+)').Groups[1].Value
        if (-not $fired -or -not $opened -or -not $openMs) { Check "opening $n was told in app.log" $false }
        else {
            $text = 'combo to window {0:0} ms, open-ms {1}' -f ($opened - $fired).TotalMilliseconds, $openMs
            if ($front) { $text += ', combo to front {0:0} ms (administrator task)' -f ($front - $fired).TotalMilliseconds }
            if ($n -eq 1) { Note "opening 1: $text" }
            else { Check "opening $n within 150 ms" ([int]$openMs -le 150) $text }
        }
        Close-Overlay
    }
}
# Tabs from Home: 1 Profiles, 2 Adjust, 3 Windows, 4 Shortcuts, 5 Control, 6 Problem.
function Open-Tab([int]$Index) { Open-Overlay; Press rb -Times $Index; Start-Sleep -Milliseconds 400 }
function Close-Tab { Press b; Close-Overlay }

# ---- Watching the screen (tablet_watch.ps1) ---------------------------------------------------------------------------

# Runs $Body while a hidden process samples the screen; returns the samples (ms, accent, hash, panel, line, console).
function Watch-Screen([string]$Name, [scriptblock]$Body) {
    $out = Join-Path $runDir "watch-$Name.csv"
    $stop = "$out.stop"
    Remove-Item $out, $stop -ErrorAction SilentlyContinue
    $process = Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        "`"$(Join-Path $PSScriptRoot 'tablet_watch.ps1')`"", '-OutFile', "`"$out`"", '-StopFile', "`"$stop`""
    Wait-Until { (Test-Path $out) -and (Get-Item $out).Length -gt 0 } 20 | Out-Null
    try { & $Body | Out-Null }
    finally {
        New-Item -ItemType File -Force $stop | Out-Null
        if (-not $process.WaitForExit(10000)) { $process.Kill() }
    }
    foreach ($line in (Get-Content $out -ErrorAction SilentlyContinue)) {
        $f = $line.Split(';')
        if ($f.Count -ge 6) { [pscustomobject]@{ Ms = [int]$f[0]; Accent = [int]$f[1]; Hash = $f[2]; Panel = [int]$f[3]; Line = $f[4]; Console = $f[5] } }
    }
}

# Runs $Body while a hidden process tells which programs show on the screen (tablet_front.ps1); returns its looks. The
# lines stay with the case, with the reference games as JR1, JR2...
function Watch-Front([scriptblock]$Body) {
    $file = "cases/$($script:current.Id)/screen.csv"
    $out = Join-Path $runDir $file
    New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
    $stop = "$out.stop"
    $process = Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        "`"$(Join-Path $PSScriptRoot 'tablet_front.ps1')`"", '-OutFile', "`"$out`"", '-StopFile', "`"$stop`""
    try {
        if (-not (Wait-Until { (Test-Path $out) -and (Get-Item $out).Length -gt 0 } 20)) { throw 'the screen watch did not start.' }
        & $Body | Out-Null
    } finally {
        New-Item -ItemType File -Force $stop | Out-Null
        if (-not $process.WaitForExit(10000)) { $process.Kill() }
        Remove-Item $stop -ErrorAction SilentlyContinue
        $text = Hide-Games (Read-Shared $out) $games
        [System.IO.File]::WriteAllText($out, $text)
        $script:current.Files.Add($file)
    }
    Read-ScreenLooks $text
}

function Test-NoConsole($Samples, [string]$When) {
    $shown = @($Samples | Where-Object Console | ForEach-Object Console | Select-Object -Unique)
    Check "no console window flashed $When" ($Samples.Count -gt 0 -and -not $shown) "$($Samples.Count) looks; $($shown -join ', ')"
}

# How many different pictures of the line were seen between the one before and the one after (the slide and the fade).
function Get-SlideSteps($Samples) {
    if ($Samples.Count -lt 3) { return 0 }
    @($Samples | ForEach-Object Line | Where-Object { $_ -ne $Samples[0].Line -and $_ -ne $Samples[-1].Line } | Select-Object -Unique).Count
}

# Full, gone, then sliding in: the panel was drawn in place before its entrance (D-OVERLAY-PISCA-ABERTURA).
function Test-Flashed($Samples) {
    $top = ($Samples | ForEach-Object Panel | Measure-Object -Maximum).Maximum
    $full = $false
    foreach ($sample in $Samples) {
        if ($sample.Panel -gt 0.9 * $top) { $full = $true }
        elseif ($full -and $sample.Panel -lt 0.1 * $top) { return $true }
    }
    $false
}

function Test-OverlayAnimation {
    foreach ($n in 1..2) {
        $in = @(Watch-Screen "open-$n" { Start-Sleep -Milliseconds 500; Open-Overlay; Start-Sleep -Milliseconds 500 })
        Check "opening ${n}: the panel slides in" ((Get-SlideSteps $in) -ge 4) "$(Get-SlideSteps $in) pictures between closed and open, $($in.Count) looks"
        Check "opening ${n}: the panel does not flash before sliding in" (-not (Test-Flashed $in)) "see watch-open-$n.csv"
        if ($n -eq 1) { Keep-Shot 'overlay-open' }
        $out = @(Watch-Screen "close-$n" { Start-Sleep -Milliseconds 500; Close-Overlay; Start-Sleep -Milliseconds 500 })
        Check "closing ${n}: the panel slides out" ((Get-SlideSteps $out) -ge 4) "$(Get-SlideSteps $out) pictures between open and closed, $($out.Count) looks"
    }
}

# The frames per second of each slide told in a piece of app.log.
function Get-SlideRates([string]$Log) {
    @([regex]::Matches($Log, 'overlay#2006: slide \w+: \d+ frames in \d+ ms \((\d+) per second\)') | ForEach-Object { [int]$_.Groups[1].Value } | Sort-Object)
}

# FL1 (D-RTSS-FREIA-OVERLAY): with the game's cap in 60 the overlay still moves at the screen's own rate. Held by RTSS, no
# slide ever passed 65. The median, because one hitch of Playnite behind it (FL3) slows a slide down without any cap.
function Test-OverlayUncapped {
    Open-Tab 2
    if ((Get-Asked).Fps -ne '60') { Test-Change @{ Fps = '60' } }
    Close-Tab
    $mark = Get-LogMark
    foreach ($n in 1..5) { Open-Overlay; Close-Overlay }
    Wait-Until { @(Get-SlideRates (Get-LogSince $mark)).Count -ge 10 } 5 | Out-Null   # the log is written in batches
    $rates = @(Get-SlideRates (Get-LogSince $mark))
    $median = if ($rates) { $rates[[int][Math]::Floor($rates.Count / 2)] } else { 0 }
    Check 'the cap was 60 while the overlay moved' ((Get-Asked).Fps -eq '60') "asked: $((Get-Asked).Fps)"
    Check 'every slide was told in app.log' ($rates.Count -ge 10) "$($rates.Count) of 10"
    Check 'the overlay moves above 100 per second with the cap in 60' ($median -gt 100) "median $median, all: $($rates -join ' ') (D-RTSS-FREIA-OVERLAY)"
    Open-Tab 2; Press y; Press a; Start-Sleep 3; Close-Tab
}

# The bar of the close-game card grows while View + Y is held: many widths, never going back before it is full.
function Test-CloseBar($Samples) {
    $widths = @($Samples | Where-Object { $_.Accent -gt 0 } | ForEach-Object Accent)
    $peak = 0; $top = ($widths | Measure-Object -Maximum).Maximum
    foreach ($w in $widths) { if ($w -gt $peak) { $peak = $w }; if ($peak -ge $top) { break } }
    $distinct = @($widths | Select-Object -Unique).Count
    Check 'the close-game bar fills smoothly' ($distinct -ge 25) "$distinct different widths seen over $($widths.Count) looks with the bar"
}

# ---- The Adjust screen -------------------------------------------------------------------------------------------------
# Its three rows, from the top: Resolution, Hdr and Fps. Every value is a text; '' is "Original".

function Format-Size($Size) { if ($Size.width) { "$($Size.width)x$($Size.height)" } else { '' } }

# What the session asks for in each row.
function Get-Asked {
    $now = (Get-Session).active.environment
    @{ Resolution = Format-Size $now.resolution; Hdr = "$($now.hdr)"; Fps = "$($now.fpsLimit)" }
}

# What the overlay offers in each row, in its order (AdjustModel.cs): the resolutions from the biggest, the ones the screen
# takes (from 800x600) with the tablet's and the profiles'; no FPS limit (0), then the caps from the lowest.
function Get-OverlayValues {
    $session = Get-Session
    $now = $session.active.environment
    $fixed = @{}
    foreach ($of in 'resolution', 'fpsLimit') {
        $fixed.$of = @($settings.profiles | ForEach-Object { $_.display.$of } | Where-Object { $_.mode -eq 'fixed' } | ForEach-Object { $_.fixedValue })
    }
    $sizes = @(Get-ScreenModes | Where-Object { [int]($_ -split 'x')[0] -ge 800 -and [int]($_ -split 'x')[1] -ge 600 }) +
        @($session.client, $now.resolution + $fixed.resolution | ForEach-Object { Format-Size $_ } | Where-Object { $_ })
    $caps = 30, 40, 45, 60, 90, 120, 144, $session.client.fps, $now.fpsLimit + $fixed.fpsLimit
    @{
        Resolution = @('') + @($sizes | Sort-Object { [int]($_ -split 'x')[0] }, { [int]($_ -split 'x')[1] } -Descending -Unique)
        Hdr = '', 'True', 'False'
        Fps = @('', '0') + @($caps | Where-Object { $_ -gt 0 } | Sort-Object -Unique | ForEach-Object { "$_" })
    }
}

# What this test picks in a row (D-E2E-RESOLUCOES), in an order that makes each one a change. The last resolution is the
# tablet's own: where the screen does not take it, it proves the app's warning.
function Get-TestValues([string]$Row) {
    $values = @{
        Resolution = '1280x720', '1600x900', '1920x1080', '2560x1440', '3840x2160'
        Hdr = 'True', 'False', ''
        Fps = '30', '60', '90', '120'
    }.$Row
    if ($values[0] -eq (Get-Asked).$Row) { $values = @($values[1..($values.Count - 1)]) + $values[0] }
    if ($Row -eq 'Resolution') { $values += Format-Size (Get-Session).client }
    return $values
}

# One change: picks the values of $Want (row = value), from the first row and back to it, applies them all with one A and
# checks the PC. The value is chosen by its place on the list, so the session must then ask for exactly that value.
function Test-Change([hashtable]$Want, [string]$Name) {
    $order = 'Resolution', 'Hdr', 'Fps'
    $rows = @($order | Where-Object { $Want.ContainsKey($_) })
    if (-not $Name) {
        $label = @{ Resolution = ''; Hdr = 'HDR '; Fps = 'FPS ' }
        $Name = @($rows | ForEach-Object { $label.$_ + $(if ($Want.$_) { $Want.$_ } else { 'Original' }) }) -join ', '
    }
    $offered = Get-OverlayValues
    if ($rows | Where-Object { $offered.$_ -notcontains $Want.$_ }) { Note "${Name}: the overlay does not offer it on this screen"; return }
    $now = Get-Asked
    $at = 0
    foreach ($row in $rows) {
        Press down -Times ([array]::IndexOf($order, $row) - $at)
        $at = [array]::IndexOf($order, $row)
        $steps = [array]::IndexOf($offered.$row, $Want.$row) - [array]::IndexOf($offered.$row, $now.$row)
        Press $(if ($steps -gt 0) { 'right' } else { 'left' }) -Times ([Math]::Abs($steps))
    }
    Press up -Times $at
    $mark = Get-LogMark
    Press a
    if (-not (Wait-Until { $asked = Get-Asked; -not ($rows | Where-Object { $asked.$_ -ne $Want.$_ }) } 6)) {
        Check $Name $false "the session asks for $(Format-PcState (Get-Wanted))"
        Close-Tab; Open-Tab 2   # drops what was picked and not applied
        return
    }
    Test-Applied $Name $mark   # until the change ended: before that the overlay ignores presses
    Start-Sleep 1
    # Closed by itself meanwhile is a defect: record it and open the tab again, so that the other values are still tested.
    if ((Get-LogSince $mark) -match 'overlay: closed') {
        Check "${Name}: the overlay stays open" $false 'it closed by itself (D-OVERLAY-FECHA-SOZINHO)'
        Open-Tab 2
    }
}

function Test-AdjustOneByOne {
    $start = Get-LogMark
    Open-Tab 2
    $size = Get-TestValues 'Resolution'; $hdr = Get-TestValues 'Hdr'; $fps = Get-TestValues 'Fps'
    $changes = @{ Resolution = $size[0] }, @{ Fps = $fps[0] }, @{ Resolution = $size[1] }, @{ Hdr = $hdr[0] },
        @{ Resolution = $size[2] }, @{ Fps = $fps[1] }, @{ Resolution = $size[3] }, @{ Hdr = $hdr[1] },
        @{ Resolution = $size[4] }, @{ Fps = $fps[2] }, @{ Resolution = $size[5] }, @{ Fps = $fps[3] }
    foreach ($change in $changes) { Test-Change $change }
    if ((Get-ScreenModes) -contains $size[5]) { Note "this screen takes the tablet's own $($size[5]): the warning was not proved" }
    Press y; Press a; Start-Sleep 3; Close-Tab
    $log = Get-LogSince $start
    Check 'the taskbar stays hidden through the changes' ($log -match "change module 'session-taskbar': Changed" -and
        $log -notmatch 'taskbar: auto-hide back off') 'known: D-BARRA-TROCA-NO-MEIO'
}

# The "Mouse" row is the last one of the Adjust screen (I41b). The pointer the person shows stays through a change
# (D-MOUSE-ESCONDE-DE-NOVO) and hides again from the same row.
function Test-MouseRow {
    $start = Get-LogMark
    Open-Tab 2; Press down -Times 6; Press a
    Check 'the Mouse row shows the pointer' (Wait-Until { (Get-LogSince $start) -match 'cursor: shown from the overlay' } 6)
    $shown = Get-LogMark
    Press up -Times 6
    Test-Change @{ Fps = (Get-TestValues 'Fps')[0] } 'FPS with the pointer shown'
    Check 'the pointer stays shown through the change' ((Get-LogSince $shown) -notmatch 'cursor: hidden') 'known: D-MOUSE-ESCONDE-DE-NOVO'
    Press y; Press a; Start-Sleep 3
    Press down -Times 6; Press a
    Check 'the Mouse row hides the pointer again' (Wait-Until { (Get-LogSince $shown) -match 'cursor: hidden from the overlay' } 6)
    Close-Tab
}

function Test-AdjustTogether {
    Open-Tab 2
    $size = Get-TestValues 'Resolution'; $hdr = Get-TestValues 'Hdr'; $fps = Get-TestValues 'Fps'
    foreach ($i in 0..5) { Test-Change @{ Resolution = $size[$i]; Hdr = $hdr[$i % 3]; Fps = $fps[$i % 4] } }
    Press y; Press a; Start-Sleep 3; Close-Tab
}

# FL2 (D-FOTO-PRETA-RESOLUCAO): over a frozen game, a new resolution keeps the picture of the game behind the overlay
# instead of a black screen. Only with a game: without one nothing is frozen and the app says neither.
function Test-PictureStays([int]$Start) {
    $log = Get-LogSince $Start
    Check 'the picture of the game stays on a new resolution' ($log -match 'with the game frozen: the picture of the game stays' -and
        $log -notmatch 'with the game frozen: covering what is behind') 'known: D-FOTO-PRETA-RESOLUCAO'
}

# ---- Overlay functions -------------------------------------------------------------------------------------------------

# A switch as the app reads it: the file only has the keys the person changed, and one it does not mention is on, as in FeatureCatalog (PV0).
function Test-FeatureOn([string]$Key) { $settings.features.flags.$Key -ne $false }

# "Desktop mode" is the second row of the Problem tab, only with its switch on: the rows below it go down by one (CE5).
function Get-ProblemRow([int]$Row) { if (Test-FeatureOn 'overlay.desktopMode') { $Row + 1 } else { $Row } }

function Test-Package {
    $folder = Join-Path $appData 'diagnosticos'
    $count = @(Get-ChildItem $folder -ErrorAction SilentlyContinue).Count
    Open-Tab 6; Press down -Times (Get-ProblemRow 1); Press a
    Check 'diagnostic package made' (Wait-Until { @(Get-ChildItem $folder -ErrorAction SilentlyContinue).Count -gt $count } 30)
    Start-Sleep 2; Close-Tab
}

function Test-ProfilesTab {
    Open-Tab 1
    Press up -Times 3
    foreach ($i in 0..2) {
        if ($i -gt 0) { Press down }
        Press a
        $ok = Wait-Until { (Get-Session).active.profileId -eq $settings.profiles[$i].id } 10
        Check "profile $($i + 1) picked" $ok
        if ($ok) { Test-Applied "profile $($i + 1) on the PC" }
        Start-Sleep 1
    }
    Close-Tab   # the last profile is the tablet's own
}

function Get-TabletProfileKey {
    $id = (Get-Session).active.profileId
    ConvertTo-Json ((Read-Shared $settingsFile | ConvertFrom-Json).profiles | Where-Object id -eq $id).display -Compress
}
function Test-SaveToProfile {
    $original = Get-TabletProfileKey
    Open-Tab 2
    $fps = (Get-Asked).Fps
    Test-Change @{ Fps = (Get-TestValues 'Fps')[0] } 'FPS changed before saving'
    Press x; Press a
    Check 'Save to profile writes it' (Wait-Until { (Get-TabletProfileKey) -ne $original } 10)
    Test-Change @{ Fps = $fps } 'FPS back before saving'
    Press x; Press a
    Check 'Save to profile puts it back' (Wait-Until { (Get-TabletProfileKey) -eq $original } 10)
    Close-Tab
}

function Test-ProblemTab {
    $mark = Get-LogMark
    Open-Tab 6; Press down -Times (Get-ProblemRow 2)
    Press a
    Check 'Mark problem answered in the log' (Wait-Until { (Get-LogSince $mark) -match '(?i)problem|evidence' } 15)
    Start-Sleep 2; Close-Tab
}

function Test-LookOnlyTabs {
    foreach ($tab in @{ Name = 'windows'; Index = 3 }, @{ Name = 'control'; Index = 5 }) {
        Open-Tab $tab.Index
        Keep-Shot "tab-$($tab.Name)" -Asked
        Note "tab $($tab.Name): look at the screenshot"
        Close-Tab
    }
}

# The rows are the app's factory order (ShortcutsSettings.cs), told by the tests: a wrong row once sent Alt + F4 for Alt + Tab
# and ended the stream. The RTSS row left this screen in I41b (D-E2E-ATALHO-LINHA).
function Test-Shortcuts {
    $mark = Get-LogMark
    Open-Tab 4; Press down -Times 2; Press a   # "Desktop" (Win+D)
    $sent = Wait-Until { (Get-LogSince $mark) -match "shortcut: sent '[^']*' \(Win \+ D\)" } 6
    Check 'the app sent Win+D (the right row was chosen)' $sent
    if (-not $sent) { return }   # another row was sent: do not press more shortcuts blind (Alt + F4 closes Playnite)
    Check 'shortcut Win+D leaves Playnite' (Wait-Until { (Get-ForegroundName) -notmatch 'Playnite' } 6) (Get-ForegroundName)
    Start-Sleep 1
    $mark = Get-LogMark
    Open-Tab 4; Press down; Press a   # "Switch window" (Alt+Tab)
    Check 'the app sent Alt+Tab (the right row was chosen)' (Wait-Until { (Get-LogSince $mark) -match "shortcut: sent '[^']*' \(Alt \+ Tab\)" } 6)
    Check 'shortcut Alt+Tab returns to Playnite' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 6) (Get-ForegroundName)
}

function Test-RestoreNow {
    Open-Tab 6; Press a; Press a
    Check 'Restore now puts the PC back' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
    Close-Tab
}
