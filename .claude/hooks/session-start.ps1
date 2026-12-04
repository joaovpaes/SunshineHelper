# SessionStart: "Agora" section of ESTADO.md, last CI run and environment check, 16 lines at most.
. (Join-Path $PSScriptRoot 'common.ps1')
$Maximum = 16
Set-Location -LiteralPath $Root

$now = @()
$state = Join-Path $Root 'docs/ESTADO.md'
if (Test-Path -LiteralPath $state) {
    $inside = $false
    foreach ($line in Get-Content -LiteralPath $state -Encoding utf8) {
        if ($line -match '^##\s') { $inside = $line -match '^##\s+Agora\b'; if (-not $inside) { continue } }
        if ($inside -and $line.Trim()) { $now += $line }
    }
}

$ci = 'CI: não verificada (gh indisponível)'
if (Get-Command gh -ErrorAction SilentlyContinue) {
    $json = & gh run list -L 1 --json conclusion,status,workflowName,headBranch 2>$null
    if ($LASTEXITCODE -eq 0 -and $json) {
        $run = @(($json -join '') | ConvertFrom-Json)[0]
        if ($run) {
            $result = if ($run.conclusion) { $run.conclusion } else { $run.status }
            $ci = "CI (última): $result · $($run.workflowName) · $($run.headBranch)"
        }
    }
}

$environment = @()
if (Get-Command python -ErrorAction SilentlyContinue) {
    $env:PYTHONUTF8 = '1'
    $environment = @(& python (Join-Path $Root 'tools/conferir_ambiente.py') 2>$null)
}
if (-not $environment.Count) { $environment = @('Ambiente do Claude: não verificado (python indisponível)') }

# Over the limit: drop the items that need no action, then the end of "Agora". MISSING and AVOID stay.
if ($now.Count + 1 + $environment.Count -gt $Maximum) {
    $environment = @($environment | Where-Object { $_ -cnotmatch '^\s+(OK|ainda não)\s' })
}
$room = $Maximum - 1 - $environment.Count
$now | Select-Object -First $room
$ci
$environment | Select-Object -First ($Maximum - 1)
exit 0
