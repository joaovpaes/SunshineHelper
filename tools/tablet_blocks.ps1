# The blocks of the tablet test (tablet_e2e.ps1): the cases of each one, in order. Only functions; the test starts them at its end.

# ---- Blocks -------------------------------------------------------------------------------------------------------------

function Invoke-ControllerBlock {
    Test-Case '13' 'aviso de esperando o controle (I33)' {
        Test-ControllerWait
        Stop-Session 'after the controller wait'
    }
}

function Invoke-AnimationBlock {
    Test-Case '14' 'o overlay desliza para abrir e fechar' {
        Start-Stream
        Start-Sleep 2
        Test-OverlayAnimation
    }
    Test-Case '14b' 'com o limite em 60 quadros, o overlay segue fluido (FL1)' {
        Test-OverlayUncapped
        Stop-Session 'after the animation check'
    }
}

function Invoke-ListBlock {
    Test-Case '01' 'overlay logo que a lista de jogos abre' {
        Start-Stream
        Test-PlayniteResponds 'at the start'
        Test-PlayniteDeaf 'on the list'
        Test-PlayniteResponds 'after closing the overlay'
    }
    Test-Case '06' 'sem jogo: resolução, HDR e FPS um de cada vez' { Test-AdjustOneByOne }
    Test-Case '07' 'sem jogo: os três de uma vez' { Test-AdjustTogether }
    Test-Case '10a' 'sem jogo: perfis e salvar no perfil' { Test-ProfilesTab; Test-SaveToProfile }
    Test-Case '10b' 'sem jogo: pacote, problema, atalhos e outras abas' {
        Test-Package; Test-ProblemTab; Test-Shortcuts; Test-LookOnlyTabs; Test-PlayniteResponds 'after the overlay'
    }
    Test-Case '10e' 'sem jogo: linha Mouse do overlay' { Test-MouseRow }
    Test-Case '10c' 'sem jogo: Restaurar agora e sair' { Test-RestoreNow; Stop-Session 'after quitting' }
    Test-Case '10d' 'restaurar pelo menu do Playnite' {
        if (-not $jrMap.rescueMenu.press) { throw 'rescueMenu is not in jr-map.json.' }
        Start-Stream
        $mark = Get-LogMark
        foreach ($button in $jrMap.rescueMenu.press) { Press $button; Start-Sleep -Milliseconds 700 }
        Check 'the app took the request' (Wait-Until { (Get-LogSince $mark) -match '#6201' } 15)
        Check 'PC restored from the menu' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
        Stop-Session 'after the menu restore'
    }
}

function Invoke-SessionBlock {
    Test-Case '03' 'sem jogo: Voltar ao Moonlight e retomar' {
        Start-Stream
        Suspend-Stream
        Check 'PC restored while away' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
        Resume-Stream
        Test-Applied 'profile back after resuming'
        Test-PlayniteResponds 'after resuming'
    }
    Test-Case '04' 'Sair do Jogo pelo Moonlight' { Stop-Session 'after quitting' }
    Test-Case '05' 'nova transmissão: overlay na lista' {
        Start-Stream
        Test-PlayniteDeaf 'after reconnecting'
        Stop-Session 'after the second session'
    }
}

# ---- Window mode (D-MODO-JANELA-NAO-ENCERRA) ----------------------------------------------------------------------------

# Whether Playnite's question to switch to window mode is on the screen (D-E2E-DIALOGO-MODO-JANELA). Playnite shows no
# controls to Windows (UI Automation sees an empty window), so it is told by colour in the print of the screen, whose
# layout is fixed: the white "Yes" button (focused) and the dark "No" button next to it, on the 96x54 print.
function Test-PlayniteQuestion {
    if (-not (Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue)) { return $false }
    $p = Get-ScreenPrint
    ($p[29 * 96 + 30] -gt 180) -and ($p[29 * 96 + 35] -gt 180) -and ($p[29 * 96 + 43] -lt 80)
}

# Asked to switch to window mode while a task runs in the background (such as the library update right after Playnite
# opens), Playnite first asks whether to cancel it, with "Yes" focused. A answers it, as the person would; Enter on the
# PC only if A did not, so the test never hangs on it.
function Confirm-WindowModeQuestion {
    Wait-Until { (Test-PlayniteQuestion) -or -not (Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue) } 15 | Out-Null
    if (-not (Test-PlayniteQuestion)) { return }
    Note 'Playnite asked to cancel a background task before switching to window mode'
    Press a
    $answered = Wait-Until { -not (Test-PlayniteQuestion) } 5
    Check "Playnite's question answered with A" $answered
    if (-not $answered) { Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}') }
}

function Invoke-DesktopModeBlock {
    Test-Case '16' 'Mudar para o modo janela encerra a transmissao' {
        Start-Stream
        # Asked from the PC, which Playnite handles as its menu item: that item sits next to "shut down the system",
        # one press too many away.
        $exe = Join-Path $env:LOCALAPPDATA 'Playnite\Playnite.DesktopApp.exe'
        Start-Process $exe
        Confirm-WindowModeQuestion
        Check 'Playnite window mode opened' (Wait-Until { Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue } 40)
        $ended = Wait-Until { -not (Get-Session) } 40
        Check 'the stream ended by itself' $ended 'known: D-MODO-JANELA-NAO-ENCERRA'
        if (-not $ended) {
            # Over window mode the overlay must not treat Playnite as the game (D-OVERLAY-CONGELA-MODO-JANELA).
            $mark = Get-LogMark
            try { Open-Overlay; Start-Sleep 1; Close-Overlay } catch { Note 'the overlay did not open over window mode' }
            Check 'window mode is not frozen by the overlay' ((Get-LogSince $mark) -notmatch "paused (the launcher )?'Playnite\.DesktopApp'")
            Invoke-Quit | Out-Null
        }
        Test-Restored 'after switching to window mode'
        Start-Sleep 10   # Sunshine ends what is left 5 s after it asks
        # Open before the stream: it comes back. Otherwise Playnite ends closed, as it was (ADR 0062, addendum 11).
        $desktopOpen = [bool](Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue)
        if ($DesktopFirst) { Check 'window mode stays open afterwards' $desktopOpen 'D-MODO-JANELA-FECHADO-NO-FIM' }
        else { Check 'window mode ends closed, as before the stream' (-not $desktopOpen) }
        # The next block needs Playnite closed (or window mode open, with -DesktopFirst).
        if (-not $DesktopFirst) {
            Start-Process $exe -ArgumentList '--shutdown'
            Check 'Playnite closed for the next block' (Wait-Until { -not (Get-Process Playnite.* -ErrorAction SilentlyContinue) } 30)
        }
    }
}

# app.log of a closing: from the curtain going up to Playnite saying the game stopped, the curtain never left.
$coveredUntilStopped = '(?s)curtain#\d+: (shown \(Close\)|now Close)(?:(?!curtain#\d+: left).)*?curtain#\d+: notice: Stopped'

# Before any game is opened: each one of this run is found on the list, by its id. One that is not found ends the test.
function Invoke-FindBlock([string[]]$Jrs) {
    Test-Case '00' 'os jogos do teste estão na lista (nenhum é aberto)' {
        Start-Stream
        $missing = 0
        foreach ($jr in $Jrs) { if (-not (Find-Game $jr $jrMap.$jr.right)) { $missing++ } }
        Stop-Session 'after finding the games'
        if ($missing) { throw 'CANCELLED' }
    }
}

function Invoke-GameBlock([string]$Jr) {
    $right = $jrMap.$Jr.right
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    $number = [int]($Jr -replace '\D')
    $script:game = $null
    Test-Case "02-$Jr" "$Jr abre pelo Playnite" {
        if ($null -eq $right -or -not $programs) { throw "$Jr is not in jr-map.json and matriz-local.json." }
        $mark = Get-LogMark
        Start-Stream
        $ok = Open-Game $Jr $right $programs
        if (-not $ok) { throw 'without the game the other cases of this block mean nothing.' }
        $script:game = Get-ForegroundName
        Start-Sleep 25   # menus and loading
        Test-PlayniteSound 'muted' "with $Jr open"
        Check 'curtain shown and gone' ((Get-LogSince $mark) -match 'curtain#\d+: shown' -and (Get-LogSince $mark) -match 'curtain#\d+: left')
    }
    if (-not $script:game) { try { Invoke-Cleanup } catch { }; return }
    Test-Case "17-$Jr" "${Jr}: aviso falso de 'parou' com o jogo à frente não cobre" {
        $notice = Join-Path $appData 'playnite-event.json'
        $mark = Get-LogMark
        $json = '{ "schemaVersion": 1, "event": "stopped", "name": "E2E false stop", "source": "", "installDirectory": "", "coverPath": "", "at": "' + [DateTimeOffset]::UtcNow.ToString('O') + '" }'
        [IO.File]::WriteAllText($notice, $json)
        Start-Sleep 8
        $log = Get-LogSince $mark
        Check "${Jr}: aviso 'parou' ignorado com o jogo à frente" ($log -match 'stopped ignored')
        Check "${Jr}: cortina não abriu" (-not ($log -match 'curtain#\d+: shown \(GameEnded\)'))
        Check "$Jr ainda à frente" ((Get-ForegroundName) -eq $script:game) (Get-ForegroundName)
    }
    Test-Case "12-$Jr" "${Jr}: tempo para abrir o overlay" {
        $looks = @(Watch-Screen "openings-$Jr" { Test-OverlayOpening })
        Test-NoConsole $looks "while the overlay opened and closed over $Jr"
        Check "$Jr still in front after the overlay" (Wait-Until { (Get-ForegroundName) -eq $script:game } 10) (Get-ForegroundName)
    }
    Test-Case "08-$Jr" "${Jr}: resolução, HDR e FPS" { $start = Get-LogMark; Test-AdjustOneByOne; Test-AdjustTogether; Test-PictureStays $start }
    Test-Case "10-$Jr" "${Jr}: perfis e pacote pelo overlay" { Test-ProfilesTab; Test-Package }
    Test-Case "03-$Jr" "${Jr}: Voltar congela o jogo; retomar solta" {
        Suspend-Stream
        # The app freezes a game only with the overlay; nothing is decided for a disconnect, so this is only told.
        if (Wait-Until { Test-Frozen $script:game } 30) { Note 'the game is frozen while away' }
        else { Note 'the game keeps running while away (the app freezes it only with the overlay)' }
        Resume-Stream
        Check 'game running after resuming' (Wait-Until { -not (Test-Frozen $script:game) } 30)
        Test-Applied 'profile back after resuming'
    }
    Test-Case "09-$Jr" "${Jr}: fechar o jogo e conferir o controle" {
        $mark = Get-LogMark
        if ($number % 2) {   # odd games: Back to Playnite, then Close game, both from the overlay
            Open-Overlay; Press a
            Check 'Back to Playnite puts Playnite in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
            Check 'game frozen behind Playnite' (Wait-Until { Test-Frozen $script:game } 10)
            Test-PlayniteDeaf 'with the game frozen'
            Open-Overlay; Press down; Press a; Press a
        } else {             # even games: the close combo (View + Y)
            $looks = @(Watch-Screen "close-$Jr" { Press 'view,y' -Hold 6500 })   # closes on release; an A after it would start the game again in Playnite
            Test-CloseBar $looks
            Test-NoConsole $looks "while $Jr closed by the combo"
        }
        Check 'game closed' (Wait-Until { -not (Get-Process -Name $script:game -ErrorAction SilentlyContinue) } 40)
        Start-Sleep 8
        # The stream was paused and resumed before this case: the app must still know that Playnite runs the game.
        Check 'the curtain waited for Playnite to let go of the game' ((Get-LogSince $mark) -match $coveredUntilStopped) 'known: D-CORTINA-FECHAR-APOS-RETOMADA'
        Check 'Playnite back in front' ((Get-ForegroundName) -match 'Playnite') (Get-ForegroundName)
        Test-PlayniteSound 'audible' "after $Jr closed"
        Test-PlayniteResponds 'after leaving the game'
    }
    Test-Case "15-$Jr" "${Jr}: sair por dentro do jogo mostra a cortina" {
        # After a game Playnite may keep it selected, and "right N times" counts from the first one: only a new stream
        # is sure to open the list afresh (D-E2E-LISTA-NAO-VOLTA).
        Stop-Session "before leaving $Jr from inside"
        Start-Stream
        if (-not (Open-Game $Jr $right $programs)) { return }
        $inside = Get-ForegroundName
        Start-Sleep 25
        Test-QuitFromInside $Jr $inside
    }
    Test-Case "04-$Jr" "${Jr}: Sair do Jogo pelo Moonlight" { Stop-Session "after $Jr" }
}

# ---- The way out of a curtain that takes long (CE2) ---------------------------------------------------------------------

$exitShown = 'curtain#\d+: shows the way out \(Launch\)'
$exitTaken = 'curtain#\d+: the person goes back to Playnite \(B\)'

# What Playnite's extension writes when a game starts, with no game behind it: the curtain waits for a window that never comes, the
# same way every time, and nothing is opened.
function Send-FalseStart {
    $notice = [ordered]@{ schemaVersion = 1; event = 'starting'; name = 'Teste da cortina'; installDirectory = ''; source = ''; coverPath = ''
        at = [datetime]::UtcNow.ToString('o') }
    [System.IO.File]::WriteAllText((Join-Path $appData 'playnite-event.json'), (ConvertTo-Json $notice -Compress), [System.Text.UTF8Encoding]::new($false))
}

# B on the curtain: it leaves with Playnite in front, and not because its limit came.
function Test-ExitTaken([int]$Mark) {
    Start-Sleep 2   # a press in the first second does not count
    Press b
    Check 'B goes back to Playnite' (Wait-Until { (Get-LogSince $Mark) -match "(?s)$exitTaken.*curtain#\d+: left" } 10)
    Check 'the curtain did not wait for its limit' ((Get-LogSince $Mark) -notmatch 'curtain#\d+: gave up waiting')
    Check 'Playnite in front' ((Get-ForegroundName) -match 'Playnite') (Get-ForegroundName)
    Start-Sleep 1
    Restore-ListView   # Playnite heard that B too
}

function Invoke-ExitBlock {
    if (-not $settings.features.flags.'transitions.curtainExit') {
        Test-Case '19' 'cortina que demora: a saída no B (CE2)' { Note 'transitions.curtainExit is off: turn it on in the General screen first' }
        return
    }
    Test-Case '19' 'cortina que demora: a saída no B (CE2)' {
        Start-Stream
        $mark = Get-LogMark
        Send-FalseStart
        $shown = Wait-Until { (Get-LogSince $mark) -match $exitShown } 25
        $log = Get-LogSince $mark
        $wait = if ($shown) { [Math]::Round(((Get-LogTime $log $exitShown) - (Get-LogTime $log 'curtain#\d+: shown \(Launch\)')).TotalSeconds, 1) }
        Check 'the way out shows up after 15 s' ($shown -and $wait -ge 14.5 -and $wait -le 17) "$wait s"
        Keep-Shot 'exit' -Asked
        Test-ExitTaken $mark
        Test-PlayniteResponds 'after the way out'
    }
    Test-Case '19b' 'loja fechada pela pessoa: a cortina volta com a saída (D-LOJA-FECHADA-CORTINA)' {
        if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Note 'Steam is closed: leave it open in the background before the test'; return }
        $mark = Get-LogMark
        Send-FalseStart
        Start-Sleep 1
        Start-Process 'steam://open/main'
        $asked = Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: asking about Steam' } 25
        Check 'the curtain asks about the store' $asked
        if (-not $asked) { Wait-Until { (Get-LogSince $mark) -match $exitShown } 20 | Out-Null; Test-ExitTaken $mark; return }
        Start-Sleep 2; Press a
        Check 'A shows the store' (Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: pulled back' } 5)
        Start-Sleep 4
        $closed = Get-LogMark
        Get-Process steamwebhelper -ErrorAction SilentlyContinue | Where-Object MainWindowHandle -ne 0 | ForEach-Object { $_.CloseMainWindow() | Out-Null }
        $back = Wait-Until { (Get-LogSince $closed) -match $exitShown } 8
        Check 'the curtain comes back with the way out' $back
        # Nobody presses anything: it goes to Playnite by itself, 30 s later.
        $alone = Wait-Until { (Get-LogSince $closed) -match 'curtain#\d+: now BackToPlaynite' } 40
        $log = Get-LogSince $closed
        $wait = if ($back -and $alone) { [Math]::Round(((Get-LogTime $log 'curtain#\d+: now BackToPlaynite') - (Get-LogTime $log $exitShown)).TotalSeconds, 1) }
        Check 'with no game it goes back to Playnite 30 s later' ($back -and $alone -and $wait -ge 29 -and $wait -le 33) "$wait s"
        Check 'Playnite in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
    }
    Test-Case '19c' 'sair depois da saída da cortina' { Stop-Session 'after the way out' }
}

# ---- The curtain, many times over (E23) ----------------------------------------------------------------------------------

# From the moment the PC answered the stream until the game closed, only what belongs there was on the screen.
function Test-NoWindows($Looks, [string]$Jr, $From, $To) {
    if (-not $From -or -not $To) { Check 'the time to judge was told in app.log' $false; return }
    $seen = Measure-ScreenWatch $Looks @('SunshineHelper', 'backdrop', 'Playnite.FullscreenApp', $Jr) $From $To
    Check 'the screen was watched the whole time' $seen.complete "$([int]($To - $From).TotalSeconds) s; longest pause $($seen.longestGapMs) ms"
    Check 'nothing of Windows on the screen' (-not $seen.shown) (Format-ScreenSpans $seen.shown)
    if ($seen.flashes) { Note "on the screen for under 50 ms: $(Format-ScreenSpans $seen.flashes)" }
    if ($seen.drawnOver) { Note "drawn over the screen by other tools, not a window: $($seen.drawnOver -join ', ')" }
}

# One round: a new stream, the game from Playnite's list, close it (odd rounds from the overlay, even ones by View + Y)
# and quit. What the PC shows after the quit is not judged: nobody sees it.
function Invoke-CurtainRound([string]$Jr, [int]$Number, [int]$Right, [string[]]$Programs) {
    Test-Case ('18-{0}-{1:00}' -f $Jr, $Number) "${Jr}: conectar, abrir e fechar sem o Windows aparecer (volta $Number)" {
        $script:from = $null; $script:to = $null
        $looks = @(Watch-Front {
                $mark = Get-LogMark
                try {
                    Start-Stream
                    $script:from = Get-LogTime (Get-LogSince $mark) "op 'session-start', ok True"
                    Check 'curtain shown when connecting' ((Get-LogSince $mark) -match 'curtain#\d+: shown \(Connect\)')
                    if (Open-Game $Jr $Right $Programs) {
                        Start-Sleep 25   # menus and loading
                        $game = Get-ForegroundName
                        $closing = Get-LogMark
                        if ($Number % 2) {
                            Open-Overlay; Press a   # Back to Playnite
                            Check 'Back to Playnite puts Playnite in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
                            Open-Overlay; Press down; Press a; Press a   # Close game, and yes
                        } else { Press 'view,y' -Hold 6500 }
                        Check 'game closed' (Wait-Until { -not (Get-Process -Name $Programs -ErrorAction SilentlyContinue) } 40) "in front before: $game"
                        Check 'the curtain left after the game' (Wait-Until { (Get-LogSince $closing) -match '(?s)curtain#\d+: (shown \(Close\)|now Close).*curtain#\d+: left' } 40)
                        Start-Sleep 5
                        Check 'the curtain waited for Playnite to let go of the game' ((Get-LogSince $closing) -match $coveredUntilStopped)
                        Check 'Playnite back in front' ((Get-ForegroundName) -match 'Playnite') (Get-ForegroundName)
                    }
                } finally {
                    $script:to = Get-Date
                    if (Get-Session) { Stop-Session "after round $Number" }
                }
            })
        Test-NoWindows $looks $Jr $script:from $script:to
        # Left open, the reference game this round opened would spoil the next one.
        $left = @(Get-Process -Name $Programs -ErrorAction SilentlyContinue)
        Check 'no game left for the next round' ($left.Count -eq 0)
        $left | Stop-Process -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-CurtainBlock([string]$Jr) {
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    if ($null -eq $jrMap.$Jr.right -or -not $programs) { throw "$Jr is not in jr-map.json and matriz-local.json." }
    $failed = 0
    foreach ($n in 1..$Rounds) {
        Invoke-Block { Invoke-CurtainRound $Jr $n $jrMap.$Jr.right $programs }
        if ((Get-CaseResult $results[$results.Count - 1].Checks) -eq 'fail') { $failed++ } else { $failed = 0 }
        if ($failed -ge 3) { Write-Host "${Jr}: three rounds in a row failed, its other rounds did not run."; return }
    }
}
