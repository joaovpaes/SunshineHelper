<#
.SYNOPSIS
    Phase 1 gate, item 5 (docs/historico/fase1-portao.md): line coverage of SunshineHelper.Domain and
    SunshineHelper.Application must be at least the minimum.

.DESCRIPTION
    Reads every Cobertura file the test run produced. Each test project reports the
    assemblies it touched, so the same line can appear in several files: a line counts as
    covered if any test project hit it. Writes a table to the job summary and fails when an
    assembly is below the minimum.

    The assemblies in -ReportOnly are measured and shown the same way but never fail the run on
    the minimum (E48, TA1). Code the compiler generates (files under obj\, *.g.cs) is left out:
    it is not ours to test and it hid real gaps.

    Ratchet (E48, TA7): with -Baseline, every assembly listed in that JSON file fails the run
    when its coverage falls more than "tolerancePoints" below the recorded value. When it rises
    one point or more above it, a notice asks to raise the value in the same PR.
#>
param(
    [string] $ResultsDirectory = 'TestResults',
    [double] $Minimum = 80,
    [string[]] $Assemblies = @('SunshineHelper.Domain', 'SunshineHelper.Application'),
    [string[]] $ReportOnly = @(),
    [string] $Baseline = ''
)

$ErrorActionPreference = 'Stop'

# assembly -> recorded percent (TA7)
$base = @{}
$tolerance = 0
if ($Baseline) {
    $json = Get-Content -Raw -Path $Baseline | ConvertFrom-Json
    $tolerance = [double] $json.tolerancePoints
    foreach ($entry in $json.assemblies.PSObject.Properties) { $base[$entry.Name] = [double] $entry.Value }
}
$measured = @(@($Assemblies) + @($ReportOnly) + @($base.Keys) | Select-Object -Unique)

$files = Get-ChildItem -Path $ResultsDirectory -Recurse -Filter 'coverage.cobertura.xml'
if ($files.Count -eq 0) {
    Write-Error "Nenhum arquivo de cobertura encontrado em '$ResultsDirectory'."
}

# assembly -> (file:line -> covered)
$lines = @{}
foreach ($assembly in $measured) { $lines[$assembly] = @{} }

foreach ($file in $files) {
    [xml] $xml = Get-Content -Raw -Path $file.FullName
    # Coverlet writes class file names relative to a <source> root in some reports and as
    # full paths in others; the same file must count once, so every name is made full.
    $roots = @($xml.coverage.sources.source | Where-Object { $_ })
    foreach ($package in $xml.coverage.packages.package) {
        if (-not $lines.ContainsKey($package.name)) { continue }
        $seen = $lines[$package.name]
        foreach ($class in $package.classes.class) {
            $path = $class.filename
            if (-not [System.IO.Path]::IsPathRooted($path)) {
                foreach ($root in $roots) {
                    $candidate = Join-Path $root $path
                    if (Test-Path -LiteralPath $candidate) { $path = $candidate; break }
                }
            }
            $path = [System.IO.Path]::GetFullPath($path).ToLowerInvariant()
            if ($path -match '[\\/]obj[\\/]' -or $path.EndsWith('.g.cs')) { continue }
            foreach ($line in $class.lines.line) {
                $key = "$($path):$($line.number)"
                $hit = [int] $line.hits -gt 0
                if ($seen.ContainsKey($key)) { $seen[$key] = $seen[$key] -or $hit }
                else { $seen[$key] = $hit }
            }
        }
    }
}

$failed = $false
$summary = @('| Assembly | Linhas cobertas | Total | Cobertura | Mínimo | Linha de base (catraca) |', '| --- | ---: | ---: | ---: | --- | --- |')
foreach ($assembly in $measured) {
    $gated = $Assemblies -contains $assembly
    $seen = $lines[$assembly]
    $total = $seen.Count
    $covered = @($seen.Values | Where-Object { $_ }).Count
    $percent = if ($total -eq 0) { 0 } else { [math]::Round(100 * $covered / $total, 1) }
    $shown = if ($total -eq 0) { 'sem medição' } else { "$percent%" }
    $ratchet = '—'
    if ($base.ContainsKey($assembly)) {
        $recorded = $base[$assembly]
        if ($percent -lt $recorded - $tolerance) {
            $ratchet = "$recorded% · **caiu**"
            Write-Host "::error::$assembly caiu para $percent% de cobertura; a linha de base e $recorded% (tolerancia $tolerance ponto). Ponha teste no codigo novo."
            $failed = $true
        }
        elseif ($percent -ge $recorded + 1) {
            $ratchet = "$recorded% · subiu: grave $percent"
            Write-Host "::notice::$assembly subiu para $percent%; suba a linha de base em $Baseline neste PR."
        }
        else { $ratchet = "$recorded% · ok" }
    }
    $summary += "| $assembly | $covered | $total | $shown | $(if ($gated) { "$Minimum%" } else { '—' }) | $ratchet |"
    $console = if ($total -eq 0) { 'sem medicao' } else { "$percent%" }
    Write-Host "$assembly`: $covered/$total linhas ($console)$(if (-not $gated) { ' [so relatorio]' })"
    # Where the missing lines are, so the next tests can go straight there.
    $seen.GetEnumerator() |
        Where-Object { -not $_.Value } |
        Group-Object { $_.Key.Substring(0, $_.Key.LastIndexOf(':')) } |
        Sort-Object Count -Descending |
        Select-Object -First 15 |
        ForEach-Object { Write-Host ("    {0,4} sem teste  {1}" -f $_.Count, $_.Name) }

    if ($gated -and ($total -eq 0 -or $percent -lt $Minimum)) {
        Write-Host "::error::$assembly com $percent% de cobertura, abaixo do minimo de $Minimum%."
        $failed = $true
    }
}

if ($env:GITHUB_STEP_SUMMARY) {
    ("## Cobertura (mínimo $Minimum% em Domain e Application; catraca: não cai abaixo da linha de base menos $tolerance ponto; código gerado fora)", '') + $summary | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}

if ($failed) { exit 1 }
