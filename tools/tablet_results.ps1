# The package of one run of the tablet test (tablet_e2e.ps1, EV1): cases, checks and results.json. Only functions, with
# no tablet and no Windows API, so that the CI tests them (test_tablet_results.py). An internal format of this test
# bench: it may change at any time ("schema" goes up), nothing else may depend on it.
#
# <run>\results.json   state (running, done, cancelled, error), commit of the script, version and commit of the app, and
#                      per case: result (pass, fail, cancelled, not-judged), start, seconds, checks and files
# <run>\report.md      the same, to be read by a person
# <run>\cases\<id>\    app.log and moonlight.log of that case only (private data hidden); pictures only when it failed
# <run>\summary.md     up to 3 KB, the first thing to read (EV2): counts, and what is new, fixed and still failing
#                      against the newest earlier run of this PC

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

# $Planned: ids of the cases this run should have; the ones with no result go to "notRun".
# $Hide: takes a text and returns it with no private data.
function ConvertTo-RunJson($Run, $Cases, [string[]]$Planned, [scriptblock]$Hide) {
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
    ConvertTo-Json -Depth 6 ([ordered]@{
            schema = 1; state = $Run.State; started = $Run.Started.ToString('o'); seconds = [Math]::Round($Run.Seconds, 1)
            script = [ordered]@{ commit = $Run.Script.Commit; dirty = $Run.Script.Dirty }
            app = $Run.App; blocks = @($Run.Blocks); cases = @($list)
            notRun = @($Planned | Where-Object { $_ -and $done -notcontains $_ })
        })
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
