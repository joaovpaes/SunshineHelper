<#
.SYNOPSIS
    Gathers what explains a failed CI run in one folder, which the workflow uploads (CI2, ADR 0036).

.DESCRIPTION
    Copies, when they exist: the test results (TRX), the list of tests of a run that hung or crashed (Sequence_*.xml),
    the pictures of the screen tests that failed, the pictures that differ from the reference, the app.log of the app
    run by the CI, and its measurements (perf-smoke.json, ui-test.json). A missing file is normal: it depends on the
    step that failed. It never fails, so it cannot hide the real error.
#>
param(
    [string] $ResultsDirectory = 'TestResults',
    [string] $AppData = (Join-Path $env:LOCALAPPDATA 'SunshineHelper'),
    [string] $Destination = 'evidencias'
)

$ErrorActionPreference = 'Continue'

function Copy-Evidence([string] $From, [string] $Filter, [string] $To, [switch] $Recurse) {
    if (-not (Test-Path -LiteralPath $From)) { return }
    $files = @(Get-ChildItem -LiteralPath $From -Filter $Filter -File -Recurse:$Recurse)
    if ($files.Count -eq 0) { return }
    $folder = Join-Path $Destination $To
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    # The same name twice is the same file: the test runner keeps two copies of each attachment.
    $files | Copy-Item -Destination $folder -Force
}

Copy-Evidence $ResultsDirectory '*.trx' 'testes' -Recurse
Copy-Evidence $ResultsDirectory 'Sequence_*.xml' 'testes' -Recurse
Copy-Evidence (Join-Path $ResultsDirectory 'ui-falhas') '*.png' 'telas'
Copy-Evidence (Join-Path $ResultsDirectory 'ui-diff') '*.png' 'ui-diff'
Copy-Evidence (Join-Path $AppData 'logs') 'app.log*' 'app'
Copy-Evidence (Join-Path $AppData 'diagnosticos') '*.json' 'app'

if (Test-Path -LiteralPath $Destination) {
    Get-ChildItem -LiteralPath $Destination -Recurse -File | ForEach-Object { Write-Host "$($_.Directory.Name)/$($_.Name) ($($_.Length) bytes)" }
}
else { Write-Host 'No evidence found.' }
exit 0
