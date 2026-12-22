# The package of one run of the tablet test (tablet_e2e.ps1, EV1): cases, checks and results.json. Only functions, with
# no tablet and no Windows API, so that the CI tests them (test_tablet_results.py). An internal format of this test
# bench: it may change at any time ("schema" goes up), nothing else may depend on it.
#
# <run>\results.json   state (running, done, cancelled, error), commit of the script, version and commit of the app, and
#                      per case: result (pass, fail, cancelled, not-judged), start, seconds, checks and files
# <run>\report.md      the same, to be read by a person
# <run>\cases\<id>\    app.log and moonlight.log of that case only (private data hidden); pictures only when it failed;
#                      screen.csv in the block "cortina" (tablet_front.ps1)
# <run>\summary.md     up to 3 KB, the first thing to read (EV2): counts, the metrics (EV6), and what is new, fixed
#                      and still failing against the newest earlier run of this PC

function New-Check([string]$Verdict, [string]$Name, [string]$Detail = '') {
    [pscustomobject]@{ Verdict = $Verdict; Name = $Name; Detail = $Detail }
}

function Format-Check($Check) {
    $Check.Verdict.PadRight(4) + '  ' + $Check.Name + $(if ($Check.Detail) { " ($($Check.Detail))" })
}

# Files: what the case left, relative to the run's folder. Asked: the pictures a person must look at even when it passed.
function New-RunCase([string]$Id, [string]$Title) {
    [pscustomobject]@{
        Id = $Id; Title = $Title; Started = Get-Date; Seconds = 0.0
        Checks = New-Object System.Collections.Generic.List[object]
        Files = New-Object System.Collections.Generic.List[string]
        Asked = New-Object System.Collections.Generic.List[string]
    }
}

# "not-judged": the case only left notes (a switch off, something only a person can tell).
function Get-CaseResult($Checks) {
    $verdicts = @($Checks | ForEach-Object { $_.Verdict })
    if ($verdicts -contains 'FAIL') { return 'fail' }
    if ($verdicts -contains 'CANCEL') { return 'cancelled' }
    if ($verdicts -contains 'PASS') { return 'pass' }
    return 'not-judged'
}

# "0.2.0-preview.7+<commit>", the product version of the program.
function Get-AppBuild([string]$ProductVersion) {
    $version, $commit = $ProductVersion -split '\+', 2
    [ordered]@{ version = $version; commit = $commit }
}

# The reference games' programs become JR1, JR2... ($Games: "jogos" of matriz-local.json). A game's title is not known here.
function Hide-Games([string]$Text, $Games) {
    if (-not $Games) { return $Text }
    foreach ($game in $Games.PSObject.Properties) {
        $program = [regex]::Escape(($game.Name -replace '\.exe$'))
        $Text = $Text -replace "(?<![\p{L}\p{N}_])$program(\.exe)?(?![\p{L}\p{N}_])", $game.Value
    }
    return $Text
}

function Remove-UnneededShots($Case, [string]$RunDir) {
    if ((Get-CaseResult $Case.Checks) -eq 'fail') { return }
    foreach ($file in @($Case.Files | Where-Object { $_ -like '*.png' -and -not $Case.Asked.Contains($_) })) {
        Remove-Item -LiteralPath (Join-Path $RunDir $file) -ErrorAction SilentlyContinue
        [void]$Case.Files.Remove($file)
    }
}

# ---- What showed on the screen (E23) ----------------------------------------------------------------------------------
# From the lines of tablet_front.ps1: which programs a person would have seen on the PC's screen, and for how long.

function Read-ScreenLooks([string]$Text) {
    foreach ($line in $Text -split "`r?`n") {
        $fields = $line.Trim() -split ';', 3
        if ($fields.Count -lt 3) { continue }   # empty, or caught mid-write
        $shown = [ordered]@{}
        foreach ($part in $fields[2] -split ',') {
            $name, $share = $part -split '=', 2
            if ($share) { $shown[$name] = [double]::Parse($share, [Globalization.CultureInfo]::InvariantCulture) }
        }
        [pscustomobject]@{ At = [datetime]::ParseExact($fields[0], 'yyyy-MM-dd HH:mm:ss.fff', [Globalization.CultureInfo]::InvariantCulture); Gap = [int]$fields[1]; Shown = $shown }
    }
}

# Every program out of $Allowed that showed between $From and $To: "shown", or "flashes" when it lasted under $FlashMs
# (three frames at 60 per second). "complete" is false when the watch did not cover the whole time: then it proves nothing.
function Measure-ScreenWatch($Looks, [string[]]$Allowed, [datetime]$From, [datetime]$To, [int]$FlashMs = 50, [int]$MaxGapMs = 500) {
    $looks = @($Looks | Where-Object { $_ })
    $spans = New-Object System.Collections.Generic.List[object]
    $drawn = New-Object System.Collections.Generic.List[string]
    $open = @{}; $gap = 0
    $complete = $looks.Count -gt 0 -and $looks[0].At -le $From -and ($To - $looks[-1].At).TotalMilliseconds -le 1500
    for ($i = 0; $i -lt $looks.Count; $i++) {
        $look = $looks[$i]
        $start = if ($look.At -gt $From) { $look.At } else { $From }
        $end = if ($i + 1 -lt $looks.Count -and $looks[$i + 1].At -lt $To) { $looks[$i + 1].At } else { $To }
        if ($start -ge $end) { continue }
        $gap = [Math]::Max($gap, $look.Gap)
        $now = @{}
        foreach ($name in $look.Shown.Keys) {
            if ($Allowed -contains $name) { continue }
            if ($name -eq '?') { $complete = $false; continue }
            if ($name[0] -eq '~') { if (-not $drawn.Contains($name.Substring(1))) { $drawn.Add($name.Substring(1)) }; continue }
            $span = $open[$name]
            if (-not $span) {
                $span = [pscustomobject]@{ program = $name; at = $start.ToString('HH:mm:ss.fff'); ms = 0; share = 0.0 }
                $spans.Add($span)
            }
            $span.ms += [int][Math]::Round(($end - $start).TotalMilliseconds)
            $span.share = [Math]::Max($span.share, $look.Shown[$name])
            $now[$name] = $span
        }
        $open = $now
    }
    [pscustomobject]@{
        complete = $complete -and $gap -le $MaxGapMs; longestGapMs = $gap; drawnOver = $drawn.ToArray()
        shown = @($spans | Where-Object { $_.ms -ge $FlashMs }); flashes = @($spans | Where-Object { $_.ms -lt $FlashMs })
    }
}

# "steamwebhelper 1000 ms at 10:00:02.000 (35% of the screen)", up to five.
function Format-ScreenSpans($Spans) {
    $spans = @($Spans)
    $text = @($spans | Select-Object -First 5 | ForEach-Object { "$($_.program) $($_.ms) ms at $($_.at) ($($_.share)% of the screen)" }) -join '; '
    if ($spans.Count -gt 5) { $text += "; and $($spans.Count - 5) more" }
    $text
}

# ---- Metrics (EV6) ----------------------------------------------------------------------------------------------------
# From the app.log of the cases, in order: how long the overlay took to open ("open-ms" of the "open report:" lines), the
# first of each session apart from the next ones, over a common game apart from one run as administrator (the app asked
# the administrator task for the front); and the overlay's frames over 100 ms by screen, with the changes of screen and
# the changes of resolution or HDR apart (the "frames by screen" line the app writes when the overlay closes).

$script:adminFocus = 'refused-asked-task', 'taken-with-freeze', 'asked-with-freeze'

# Count, median and p95 (nearest rank) of a list of milliseconds, in the order they came.
function Measure-Times([int[]]$Values) {
    $sorted = @($Values | Sort-Object)
    $n = $sorted.Count
    $median = if (-not $n) { $null } elseif ($n % 2) { $sorted[($n - 1) / 2] } else { [int][Math]::Floor(($sorted[$n / 2 - 1] + $sorted[$n / 2]) / 2) }
    [ordered]@{ values = @($Values); count = $n; median = $median; p95 = $(if ($n) { $sorted[[int][Math]::Ceiling(0.95 * $n) - 1] }) }
}

function Measure-AppLogs([string[]]$Logs) {
    $open = @{}
    foreach ($key in 'normal-first', 'normal-next', 'admin-first', 'admin-next') { $open[$key] = New-Object System.Collections.Generic.List[int] }
    $frames = [ordered]@{}
    $changes = [ordered]@{ frames = 0; slow = 0; longestMs = 0 }
    $display = [ordered]@{ frames = 0; slow = 0; longestMs = 0 }
    $firstPending = $false
    foreach ($line in @($Logs | Where-Object { $_ }) -split "`r?`n") {
        if ($line -match "op 'session-start', ok True") { $firstPending = $true; continue }
        if ($line -match 'open report: focus=([^;]*);.*open-ms=(\d+)') {
            $kind = if ($script:adminFocus -contains $Matches[1]) { 'admin' } else { 'normal' }
            $open["$kind-$(if ($firstPending) { 'first' } else { 'next' })"].Add([int]$Matches[2])
            $firstPending = $false
            continue
        }
        if ($line -notmatch 'frames by screen \([^)]*\): (.+)$') { continue }
        foreach ($part in $Matches[1] -split '; ') {
            if ($part -notmatch '^(.+) (\d+) (\d+) (\d+)\s*$') { continue }
            $slot = if ($Matches[1] -eq 'screen changes') { $changes } elseif ($Matches[1] -eq 'display changes') { $display } else {
                if (-not $frames.Contains($Matches[1])) { $frames[$Matches[1]] = [ordered]@{ frames = 0; slow = 0; longestMs = 0 } }
                $frames[$Matches[1]]
            }
            $slot.frames += [int]$Matches[2]; $slot.slow += [int]$Matches[3]
            $slot.longestMs = [Math]::Max($slot.longestMs, [int]$Matches[4])
        }
    }
    $openings = [ordered]@{}
    foreach ($kind in 'normal', 'admin') {
        $openings[$kind] = [ordered]@{ first = Measure-Times $open["$kind-first"].ToArray(); next = Measure-Times $open["$kind-next"].ToArray() }
    }
    [ordered]@{ openings = $openings; frames = $frames; screenChanges = $changes; displayChanges = $display }
}

# The app.log of each case of $Cases that left one, in order.
function Read-CaseLogs([string]$RunDir, $Cases) {
    foreach ($case in $Cases) {
        $file = Join-Path $RunDir "cases/$($case.Id)/app.log"
        if (Test-Path -LiteralPath $file) { [System.IO.File]::ReadAllText($file) }
    }
}

# The lines of the summary's "Métricas" section; none when the run measured nothing.
function Format-RunMetrics($Metrics, $Before) {
    if (-not $Metrics) { return @() }
    $group = {
        param($now, $was)
        if (-not $now.count) { return 'sem medida' }
        $text = if ($now.count -eq 1) { "$($now.median) ms" } else { "mediana $($now.median), p95 $($now.p95) ms" }
        $text + " ($($now.count)" + $(if ($was.count) { "; antes $($was.median)" }) + ')'
    }
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($kind in @(@('normal', 'jogo comum'), @('admin', 'administrador'))) {
        $now = $Metrics.openings.($kind[0]); $was = $Before.openings.($kind[0])
        if (-not ($now.first.count + $now.next.count)) { $lines.Add("- Abertura, $($kind[1]): sem medida"); continue }
        $lines.Add("- Abertura, $($kind[1]): 1ª $(& $group $now.first $was.first) · seguintes $(& $group $now.next $was.next)")
    }
    $names = @{ Home = 'Início'; Profiles = 'Perfis'; Adjust = 'Ajustes'; Shortcuts = 'Atalhos'; Control = 'Controle'; Windows = 'Janelas'; Problem = 'Problema' }
    $screens = @($Metrics.frames.PSObject.Properties | Sort-Object { $_.Value.slow }, { $_.Value.frames } -Descending | ForEach-Object {
            $name = if ($names.ContainsKey($_.Name)) { $names[$_.Name] } else { $_.Name }
            "$name $($_.Value.slow) de $($_.Value.frames) (máx. $($_.Value.longestMs) ms)" })
    $lines.Add('- Quadros > 100 ms: ' + $(if ($screens) { $screens -join ' · ' } else { 'sem medida' }))
    $c = $Metrics.screenChanges
    if ($c.frames) { $lines.Add("- Trocas de tela: $($c.slow) de $($c.frames) acima de 100 ms (máx. $($c.longestMs) ms)") }
    # PV3: Windows stalls every window while it switches resolution or HDR; not the overlay's.
    $d = $Metrics.displayChanges
    if ($d.frames) { $lines.Add("- Durante a troca de resolução ou HDR (do Windows): $($d.slow) de $($d.frames) acima de 100 ms (máx. $($d.longestMs) ms)") }
    return $lines.ToArray()
}

# $Planned: ids of the cases this run should have; the ones with no result go to "notRun".
# $Hide: takes a text and returns it with no private data. $Metrics: Measure-AppLogs's answer, when there is one.
function ConvertTo-RunJson($Run, $Cases, [string[]]$Planned, [scriptblock]$Hide, $Metrics = $null) {
    $done = @($Cases | ForEach-Object { $_.Id })
    $list = foreach ($case in $Cases) {
        $checks = foreach ($check in $case.Checks) {
            [ordered]@{ verdict = $check.Verdict; name = [string](& $Hide $check.Name); detail = [string](& $Hide $check.Detail) }
        }
        [ordered]@{
            id = $case.Id; title = [string](& $Hide $case.Title); result = Get-CaseResult $case.Checks
            started = $case.Started.ToString('o'); seconds = [Math]::Round($case.Seconds, 1)
            checks = @($checks); files = @($case.Files.ToArray())
        }
    }
    $data = [ordered]@{
        schema = 1; state = $Run.State; started = $Run.Started.ToString('o'); seconds = [Math]::Round($Run.Seconds, 1)
        script = [ordered]@{ commit = $Run.Script.Commit; dirty = $Run.Script.Dirty }
        app = $Run.App; blocks = @($Run.Blocks); cases = @($list)
        notRun = @($Planned | Where-Object { $_ -and $done -notcontains $_ })
    }
    if ($Metrics) { $data.metrics = $Metrics }
    ConvertTo-Json -Depth 8 $data
}

# The newest run of this PC before $RunDir with a results.json of this schema and at least one case; $null when there
# is none. The folders' names (e2e-<date>-<time>) sort by time.
function Find-PreviousRun([string]$StateDir, [string]$RunDir) {
    $mine = Split-Path -Leaf $RunDir
    $folders = Get-ChildItem -LiteralPath $StateDir -Directory -Filter 'e2e-*' -ErrorAction SilentlyContinue |
        Where-Object { [string]::CompareOrdinal($_.Name, $mine) -lt 0 } | Sort-Object Name -Descending
    foreach ($folder in $folders) {
        $file = Join-Path $folder.FullName 'results.json'
        if (-not (Test-Path -LiteralPath $file)) { continue }
        try { $data = [System.IO.File]::ReadAllText($file) | ConvertFrom-Json } catch { continue }
        if ($data.schema -eq 1 -and @($data.cases).Count -gt 0) { return [pscustomobject]@{ Name = $folder.Name; Data = $data } }
    }
    return $null
}

# One line of the summary: the case and, when it failed, what failed.
function Format-SummaryCase($Case, [string]$Id) {
    if (-not $Case) { return "- $Id" }
    $line = "- $($Case.id) · $($Case.title)"
    $failed = @($Case.checks | Where-Object { $_.verdict -eq 'FAIL' } | ForEach-Object {
            $_.name + $(if ($_.detail) { " ($($_.detail))" }) })
    if ($failed) { $line += ': ' + ($failed -join '; ') }
    if ($line.Length -gt 200) { $line = $line.Substring(0, 199) + '…' }
    return $line
}

# summary.md (EV2), from the parsed results.json of this run and Find-PreviousRun's answer. Both come already with no
# private data. Past $MaxBytes the lists are cut and the last line points to results.json.
function ConvertTo-RunSummary($Current, $Previous, [int]$MaxBytes = 3072) {
    $results = @{}
    foreach ($case in @($Current.cases)) { $results[$case.id] = $case }
    $before = @{}
    if ($Previous) { foreach ($case in @($Previous.Data.cases)) { $before[$case.id] = $case } }
    $count = { param($r) @($Current.cases | Where-Object { $_.result -eq $r }).Count }

    $new = New-Object System.Collections.Generic.List[string]; $still = New-Object System.Collections.Generic.List[string]
    $fixed = New-Object System.Collections.Generic.List[string]; $unknown = New-Object System.Collections.Generic.List[string]
    foreach ($case in @($Current.cases)) {
        $was = if ($before.ContainsKey($case.id)) { $before[$case.id].result }
        if ($case.result -eq 'fail') {
            if ($was -eq 'fail') { $still.Add((Format-SummaryCase $case)) } else { $new.Add((Format-SummaryCase $case)) }
        } elseif ($was -eq 'fail') {
            if ($case.result -eq 'pass') { $fixed.Add((Format-SummaryCase $case)) } else { $unknown.Add((Format-SummaryCase $case)) }
        }
    }
    foreach ($id in @($before.Keys | Sort-Object)) {
        if ($before[$id].result -eq 'fail' -and -not $results.ContainsKey($id)) { $unknown.Add((Format-SummaryCase $null $id)) }
    }

    $states = @{ running = 'em andamento'; done = 'concluído'; cancelled = 'cancelado'; error = 'erro' }
    $started = $Current.started
    if ($started -isnot [datetime]) { $started = [datetime]::Parse($started, [Globalization.CultureInfo]::InvariantCulture) }
    $script = if ($Current.script.commit) { -join "$($Current.script.commit)".ToCharArray()[0..6] + $(if ($Current.script.dirty) { ' (alterado)' }) } else { 'sem git' }
    $app = "app $($Current.app.version)" + $(if ($Current.app.commit) { " ($($Current.app.commit))" })
    $notRun = @($Current.notRun)
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("# Resumo · teste no tablet · $($started.ToString('yyyy-MM-dd HH:mm'))")
    $lines.Add("$app · roteiro $script · $($states[$Current.state]) · $([TimeSpan]::FromSeconds($Current.seconds).ToString('hh\:mm\:ss'))")
    $lines.Add("Casos: $(@($Current.cases).Count) · passaram $(& $count 'pass') · falharam $(& $count 'fail') · só nota $(& $count 'not-judged') · cancelados $(& $count 'cancelled') · não rodaram $($notRun.Count)")
    if ($Previous) {
        $was = $Previous.Data.app
        $lines.Add("Comparado com $($Previous.Name) (app $($was.version)" + $(if ($was.commit) { ", $($was.commit)" }) + ')')
    } else { $lines.Add('Comparado com: sem execução anterior neste PC; toda falha conta como nova') }
    $metrics = @(Format-RunMetrics $Current.metrics $(if ($Previous) { $Previous.Data.metrics }))
    if ($metrics) { $lines.Add(''); $lines.Add('## Métricas'); foreach ($line in $metrics) { $lines.Add($line) } }
    if (-not ($new.Count + $still.Count + $fixed.Count + $unknown.Count)) { $lines.Add(''); $lines.Add('Nada mudou contra a execução anterior.') }
    foreach ($section in @(@('Novas falhas', $new), @('Persistentes', $still), @('Falharam antes, sem resultado agora', $unknown),
            @('Consertados', $fixed), @('Não rodaram', @($notRun | ForEach-Object { "- $_" })))) {
        $items = @($section[1])
        if (-not $items.Count) { continue }
        $lines.Add(''); $lines.Add("## $($section[0]) ($($items.Count))")
        foreach ($item in $items) { $lines.Add($item) }
    }

    $utf8 = [System.Text.UTF8Encoding]::new($false)
    $footer = 'Lista cortada para caber em 3 KB: o resto está em results.json'
    $room = $MaxBytes - $utf8.GetByteCount($footer) - 2
    $out = New-Object System.Collections.Generic.List[string]
    $size = 0
    foreach ($line in $lines) {
        $size += $utf8.GetByteCount($line) + 1
        if ($size -gt $room) { $out.Add($footer); break }
        $out.Add($line)
    }
    return ($out -join "`n")
}
