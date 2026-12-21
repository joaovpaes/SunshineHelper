<#
.SYNOPSIS
    Writes a short list of CI errors to the job summary (ADR 0036, PR A8).

.DESCRIPTION
    Reads the captured output of the build, format and test steps and keeps only the errors,
    one per line, as "file:line · rule · message". At most -Maximum lines.
    A test that hung or took the process down has no result: its name comes from the Sequence_*.xml that
    "dotnet test --blame" leaves in -ResultsDirectory, and goes first (CI2).
#>
param(
    [string] $LogPath = 'ci.log',
    [string] $ResultsDirectory = 'TestResults',
    [int] $Maximum = 20
)

$ErrorActionPreference = 'Stop'

$workspace = if ($env:GITHUB_WORKSPACE) { $env:GITHUB_WORKSPACE } else { (Get-Location).Path }
$workspace = $workspace.Replace('\', '/').TrimEnd('/') + '/'

function Get-ShortPath([string] $path) {
    $normalized = $path.Trim().Replace('\', '/')
    if ($normalized.StartsWith($workspace, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $normalized.Substring($workspace.Length)
    }
    # Deterministic CI builds write the repository root as "/_/".
    return $normalized -replace '^/_/', ''
}

function Get-ShortText([string] $text) {
    $clean = $text.Trim()
    if ($clean.Length -gt 200) { return $clean.Substring(0, 200) + '...' }
    return $clean
}

$found = [System.Collections.Generic.List[string]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new()
$failedTest = $null
$failedAt = -1

function Add-Entry([string] $entry) {
    if ($seen.Add($entry)) { $found.Add($entry) }
}

if (Test-Path -LiteralPath $ResultsDirectory) {
    foreach ($file in Get-ChildItem -LiteralPath $ResultsDirectory -Filter 'Sequence_*.xml' -File -Recurse) {
        try { $sequence = [xml](Get-Content -LiteralPath $file.FullName -Raw -Encoding utf8) }
        catch { Write-Host "Unreadable: $($file.Name)"; continue }
        foreach ($test in $sequence.SelectNodes('//Test[@Completed="False"]')) {
            Add-Entry "teste · TRAVOU OU DERRUBOU O PROCESSO · $(Get-ShortText $test.GetAttribute('DisplayName'))"
        }
    }
}

if (Test-Path -LiteralPath $LogPath) {
    foreach ($line in Get-Content -LiteralPath $LogPath -Encoding utf8) {
        # Compiler, analyzer and dotnet format: path(line,column): error CODE: message [project]
        if ($line -match '^\s*(?<file>.+?)\((?<line>\d+),\d+\):\s+error\s+(?<rule>\w+):\s+(?<message>.+?)(\s+\[[^\]]+\])?$') {
            Add-Entry "$(Get-ShortPath $Matches.file):$($Matches.line) · $($Matches.rule) · $(Get-ShortText $Matches.message)"
        }
        # Errors with no source line (restore, SDK, MSBuild): origin : error CODE: message
        elseif ($line -match '^\s*(?<file>.+?)\s*:\s+error\s+(?<rule>\w+):\s+(?<message>.+?)(\s+\[[^\]]+\])?$') {
            Add-Entry "$(Get-ShortPath $Matches.file) · $($Matches.rule) · $(Get-ShortText $Matches.message)"
        }
        # A failed test, and then the first line of its stack that points into a source file.
        elseif ($line -match '^\s*Failed\s+(?<name>\S.*?)\s+\[[^\]]*(ms|s|m)\]\s*$') {
            $failedTest = $Matches.name
            $failedAt = $found.Count
            Add-Entry "teste · FAIL · $(Get-ShortText $failedTest)"
        }
        elseif ($failedTest -and $line -match '\sin\s+(?<file>.+?):line\s+(?<line>\d+)') {
            # One line per test: the place replaces the entry that had only the name.
            $found[$failedAt] = "$(Get-ShortPath $Matches.file):$($Matches.line) · FAIL · $(Get-ShortText $failedTest)"
            $failedTest = $null
        }
        # Messages the repository's own scripts raise (coverage gate, large PR).
        elseif ($line -match '^::error::(?<message>.+)$') {
            Add-Entry "ci · error · $(Get-ShortText $Matches.message)"
        }
    }
}

$summary = @('## Resumo de erros', '', '```')
if ($found.Count -eq 0) {
    $summary += 'Nenhuma linha de erro reconhecida: abra o passo que falhou.'
}
else {
    $summary += $found | Select-Object -First $Maximum
}
$summary += '```'
if ($found.Count -gt $Maximum) {
    $summary += "Mais $($found.Count - $Maximum) erro(s) fora da lista."
}

$summary | ForEach-Object { Write-Host $_ }
if ($env:GITHUB_STEP_SUMMARY) {
    $summary | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
