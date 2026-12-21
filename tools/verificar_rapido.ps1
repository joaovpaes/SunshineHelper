<#
.SYNOPSIS
    Quick local check before "git push" and "gh pr create" (ADR 0036, PR A9).

.DESCRIPTION
    Builds the solution and runs the Domain, Application and App tests, except the ones in quarantine
    (CI1). On failure prints at most
    20 error lines and exits 2. Without a usable .NET SDK it warns and exits 0, so a cloud
    session is never blocked.
#>
$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false

$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root

$sdk = $null
if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    $sdk = & dotnet --version 2>$null
    if ($LASTEXITCODE -ne 0) { $sdk = $null }
}
if (-not $sdk) {
    Write-Output 'verificar_rapido: SDK .NET indisponível; sem verificação local (o CI compila).'
    exit 0
}

$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$log = [System.IO.Path]::GetTempFileName()
$failed = $false
try {
    & dotnet build -v q -clp:ErrorsOnly --nologo 2>&1 | ForEach-Object { "$_" } | Set-Content -LiteralPath $log -Encoding utf8
    if ($LASTEXITCODE -ne 0) {
        $failed = $true
    }
    else {
        # Both projects run even when the first fails, so the summary shows every failure.
        foreach ($project in 'tests/SunshineHelper.Domain.Tests', 'tests/SunshineHelper.Application.Tests', 'tests/SunshineHelper.App.Tests') {
            & dotnet test $project --no-build --nologo -v q --filter 'Category!=Quarantine' --logger 'console;verbosity=minimal' 2>&1 |
                ForEach-Object { "$_" } | Add-Content -LiteralPath $log -Encoding utf8
            if ($LASTEXITCODE -ne 0) { $failed = $true }
        }
    }

    if (-not $failed) {
        Write-Output 'verificar_rapido: OK (build e testes de Domain, Application e App).'
        exit 0
    }

    # Same parser as the CI summary; only the lines inside its code block are kept.
    $env:GITHUB_STEP_SUMMARY = $null
    $env:GITHUB_WORKSPACE = $root
    # In this process, so the text keeps its encoding; the parser writes with Write-Host (stream 6).
    $summary = & (Join-Path $root 'scripts/ci-resumo-erros.ps1') -LogPath $log -Maximum 20 6>&1 | ForEach-Object { "$_" }
    $inside = $false
    Write-Output 'verificar_rapido: FALHOU'
    foreach ($line in $summary) {
        if ($line -eq '```') { $inside = -not $inside; continue }
        if ($inside) { Write-Output $line }
    }
    exit 2
}
finally {
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
}
