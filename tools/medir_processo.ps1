<#
.SYNOPSIS
    Samples CPU, memory and GPU of the running app, plus the .NET counters (ROADMAP PF0, ADR 0043).

.DESCRIPTION
    Only observes. CPU is the share of the whole machine, as in Task Manager. The .NET counters
    need the dotnet-counters global tool; without it the other measures are still taken.
    Files go to %LOCALAPPDATA%\SunshineHelper\diagnosticos\perf (numbers only).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools/medir_processo.ps1 -Minutos 10 -Rotulo ocioso
#>
param(
    [ValidateRange(1, 180)] [int] $Minutos = 10,
    [ValidatePattern('^[a-z0-9-]+$')] [string] $Rotulo = 'ocioso',
    [ValidateRange(1, 60)] [int] $IntervaloSegundos = 2
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false

$app = Get-Process -Name 'SunshineHelper' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $app) {
    Write-Output 'medir_processo: o SunshineHelper não está aberto.'
    exit 1
}

$folder = Join-Path $env:LOCALAPPDATA 'SunshineHelper\diagnosticos\perf'
New-Item -ItemType Directory -Force $folder | Out-Null
$base = Join-Path $folder ('{0}-{1}' -f (Get-Date -Format 'yyyyMMdd-HHmmss'), $Rotulo)
$version = ($app.MainModule.FileVersionInfo.ProductVersion -split '\+')[0]

$counters = $null
$tool = Get-Command dotnet-counters -ErrorAction SilentlyContinue
if ($tool) {
    $duration = '00:{0:00}:{1:00}:00' -f [math]::Floor($Minutos / 60), ($Minutos % 60)
    $counters = Start-Process -FilePath $tool.Source -WindowStyle Hidden -PassThru -ArgumentList @(
        'collect', '--process-id', $app.Id, '--counters', 'System.Runtime', '--format', 'csv',
        '--refresh-interval', $IntervaloSegundos, '--duration', $duration, '--output', "`"$base-dotnet.csv`"")
}

$samples = New-Object System.Collections.Generic.List[object]
$end = (Get-Date).AddMinutes($Minutos)
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$app.Refresh()
$cpuBefore = $app.TotalProcessorTime.TotalSeconds
$timeBefore = $clock.Elapsed.TotalSeconds

while ((Get-Date) -lt $end) {
    Start-Sleep -Seconds $IntervaloSegundos
    $app.Refresh()
    if ($app.HasExited) { break }
    $cpuNow = $app.TotalProcessorTime.TotalSeconds
    $timeNow = $clock.Elapsed.TotalSeconds
    # "GPU Engine" keeps its English name on a translated Windows.
    # Filtered here: no engine for the process means it used no GPU; a failed read stays empty.
    $gpu = $null
    try {
        $engines = (Get-Counter -Counter '\GPU Engine(*)\Utilization Percentage').CounterSamples |
            Where-Object { $_.InstanceName -like "pid_$($app.Id)_*" }
        $gpu = [double]0
        foreach ($engine in $engines) { $gpu += $engine.CookedValue }
    }
    catch { }
    $samples.Add([pscustomobject]@{
        Hora = Get-Date -Format 'HH:mm:ss'
        CpuPct = [math]::Round(100 * ($cpuNow - $cpuBefore) / (($timeNow - $timeBefore) * [Environment]::ProcessorCount), 3)
        MemoriaMB = [math]::Round($app.WorkingSet64 / 1MB, 1)
        PrivadaMB = [math]::Round($app.PrivateMemorySize64 / 1MB, 1)
        GpuPct = $gpu
        Threads = $app.Threads.Count
        Handles = $app.HandleCount
    })
    $cpuBefore = $cpuNow
    $timeBefore = $timeNow
}

if ($samples.Count -eq 0) {
    Write-Output 'medir_processo: o app fechou antes da primeira amostra.'
    exit 1
}
$samples | Export-Csv -LiteralPath "$base.csv" -NoTypeInformation -Encoding UTF8

if ($counters) { $counters.WaitForExit(30000) | Out-Null }

Write-Output ('medir_processo: {0} · versão {1} · {2} amostras em {3:0.0} min · {4} processadores' -f
    $Rotulo, $version, $samples.Count, $clock.Elapsed.TotalMinutes, [Environment]::ProcessorCount)
foreach ($column in 'CpuPct', 'MemoriaMB', 'PrivadaMB', 'GpuPct', 'Threads', 'Handles') {
    $values = @($samples | ForEach-Object { $_.$column } | Where-Object { $null -ne $_ })
    if ($values.Count -eq 0) {
        Write-Output "$($column): não medido"
        continue
    }
    $stats = $values | Measure-Object -Average -Maximum
    Write-Output ('{0}: média {1:0.###} · máximo {2:0.###}' -f $column, $stats.Average, $stats.Maximum)
}
if (Test-Path -LiteralPath "$base-dotnet.csv") {
    # Only the counters the baseline compares; the CSV keeps all of them.
    $rows = Import-Csv -LiteralPath "$base-dotnet.csv"
    foreach ($counter in 'dotnet.gc.last_collection.memory.committed_size', 'dotnet.gc.heap.total_allocated', 'dotnet.gc.collections', 'dotnet.gc.pause.time', 'dotnet.thread_pool.work_item.count') {
        $rows | Where-Object { $_.'Counter Name'.StartsWith($counter) } | Group-Object 'Counter Name' | ForEach-Object {
            $stats = $_.Group | ForEach-Object { [double]::Parse($_.'Mean/Increment', [Globalization.CultureInfo]::InvariantCulture) } |
                Measure-Object -Average -Maximum
            Write-Output ('.NET {0}: média {1:0.###} · máximo {2:0.###}' -f $_.Name, $stats.Average, $stats.Maximum)
        }
    }
}
else {
    Write-Output '.NET: sem contadores (dotnet-counters ausente ou sem resposta).'
}
Write-Output "Arquivos: $base*.csv"
