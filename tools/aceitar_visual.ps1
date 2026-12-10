# Rewrites the reference pictures of the L2 tests (tests/ui/referencias) from the screens as they draw now.
# Run only after the author says "pode aprovar visual" (ADR 0048). Never fails on a missing file: it only warns.
param([string]$Filter = "Rendering")
$root = Split-Path -Parent $PSScriptRoot
$env:SUNSHINEHELPER_UI_ACCEPT = "1"
dotnet test (Join-Path $root "tests/SunshineHelper.App.Tests") --configuration Release --nologo -v q --filter "FullyQualifiedName~$Filter&(FullyQualifiedName~matches_its_reference|FullyQualifiedName~within_its_rule_baseline)"
$count = @(Get-ChildItem (Join-Path $root "tests/ui/referencias") -Filter *.png -ErrorAction SilentlyContinue).Count
Write-Output "Referencias: $count imagens em tests/ui/referencias. Rode 'git status' para ver o que mudou."
