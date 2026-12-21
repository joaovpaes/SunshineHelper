# The package of one run of the tablet test (tablet_e2e.ps1, EV1): cases, checks and results.json. Only functions, with
# no tablet and no Windows API, so that the CI tests them (test_tablet_results.py). An internal format of this test
# bench: it may change at any time ("schema" goes up), nothing else may depend on it.
#
# <run>\results.json   state (running, done, cancelled, error), commit of the script, version and commit of the app, and
#                      per case: result (pass, fail, cancelled, not-judged), start, seconds, checks and files
# <run>\report.md      the same, to be read by a person
# <run>\cases\<id>\    app.log and moonlight.log of that case only (private data hidden); pictures only when it failed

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
