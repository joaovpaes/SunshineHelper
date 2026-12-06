<#
.SYNOPSIS
    Simulates what Sunshine does around a stream: runs the Trigger "start", waits, then "end" (ROADMAP T2, ADR 0037).

.DESCRIPTION
    Sets the SUNSHINE_CLIENT_* variables only for the child processes (the shell is left untouched),
    runs SunshineHelper.Trigger.exe start, waits -Segundos, then runs it with end. Prints each exit
    code and how long it took. Pass criterion (P3): both exit codes are 0 and each call stays within
    the time budget (target 10 s, ceiling 55 s). The app must be open to actually apply a profile;
    without it the Trigger still exits 0 after the short connect timeout.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools/simular_sessao.ps1 -Nome XBOX -Largura 3840 -Altura 2160 -Fps 60 -Hdr -Segundos 30
#>
param(
    [string] $Nome = 'Simulador',
    [ValidateRange(320, 15360)] [int] $Largura = 1920,
    [ValidateRange(240, 8640)] [int] $Altura = 1080,
    [ValidateRange(1, 1000)] [int] $Fps = 60,
    [switch] $Hdr,
    [ValidateRange(0, 3600)] [int] $Segundos = 10,
    [string] $Trigger
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false

function Resolve-TriggerPath {
    param([string] $Given)
    if ($Given) { return $Given }
    $root = Split-Path -Parent $PSScriptRoot
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'SunshineHelper\SunshineHelper.Trigger.exe'),
        (Join-Path $env:LOCALAPPDATA 'SunshineHelper\current\SunshineHelper.Trigger.exe')
    )
    $built = Get-ChildItem -Path (Join-Path $root 'src\SunshineHelper.Trigger\bin') -Filter 'SunshineHelper.Trigger.exe' -Recurse -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($built) { $candidates += $built.FullName }
    return $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}

function Invoke-Trigger {
    param([string] $Exe, [string] $Verb, [hashtable] $Environment)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Exe
    $psi.Arguments = $Verb
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    foreach ($key in $Environment.Keys) { $psi.Environment[$key] = [string] $Environment[$key] }
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $process = [System.Diagnostics.Process]::Start($psi)
    $process.WaitForExit()
    $watch.Stop()
    [pscustomobject]@{ Verb = $Verb; ExitCode = $process.ExitCode; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1) }
}

$exe = Resolve-TriggerPath -Given $Trigger
if (-not $exe -or -not (Test-Path -LiteralPath $exe)) {
    Write-Output 'simular_sessao: não achei o SunshineHelper.Trigger.exe. Compile o projeto ou use -Trigger <caminho>.'
    exit 1
}

$clientEnvironment = @{
    SUNSHINE_CLIENT_NAME   = $Nome
    SUNSHINE_CLIENT_WIDTH  = $Largura
    SUNSHINE_CLIENT_HEIGHT = $Altura
    SUNSHINE_CLIENT_FPS    = $Fps
    SUNSHINE_CLIENT_HDR    = if ($Hdr) { 'true' } else { 'false' }
}

Write-Output ('simular_sessao: aparelho "{0}" {1}x{2} a {3} FPS, HDR {4}' -f $Nome, $Largura, $Altura, $Fps, $clientEnvironment.SUNSHINE_CLIENT_HDR)
$results = @()
$results += Invoke-Trigger -Exe $exe -Verb 'start' -Environment $clientEnvironment
Write-Output ('  start: saída {0} em {1} s. Aguardando {2} s de "transmissão"...' -f $results[0].ExitCode, $results[0].Seconds, $Segundos)
Start-Sleep -Seconds $Segundos
$results += Invoke-Trigger -Exe $exe -Verb 'end' -Environment @{}
Write-Output ('  end:   saída {0} em {1} s.' -f $results[1].ExitCode, $results[1].Seconds)

$failed = $results | Where-Object { $_.ExitCode -ne 0 -or $_.Seconds -gt 55 }
if ($failed) {
    Write-Output 'simular_sessao: FALHOU (saída diferente de 0 ou acima do teto de 55 s; P3).'
    exit 1
}
$slow = $results | Where-Object { $_.Seconds -gt 10 }
if ($slow) { Write-Output 'simular_sessao: ok, mas acima do alvo de 10 s.' } else { Write-Output 'simular_sessao: ok (saída 0 nas duas chamadas, dentro do alvo).' }
