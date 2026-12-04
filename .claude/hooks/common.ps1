# Shared by the Claude Code hooks (PR A9). Windows PowerShell 5.1, no jq and no bash.
$ErrorActionPreference = 'Continue'
$Utf8 = New-Object System.Text.UTF8Encoding $false
[Console]::OutputEncoding = $Utf8
$Root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

# The hook input is one JSON object on standard input, always UTF-8.
function Read-HookInput {
    try {
        $reader = New-Object System.IO.StreamReader ([Console]::OpenStandardInput()), $Utf8
        return ($reader.ReadToEnd() | ConvertFrom-Json)
    }
    catch { return $null }
}

# The freeze of src/ and tests/ lasts until the end of the adaptation (A10).
function Test-Frozen {
    $state = Join-Path $Root 'docs/ESTADO.md'
    if (-not (Test-Path -LiteralPath $state)) { return $false }
    $text = Get-Content -LiteralPath $state -Raw -Encoding utf8
    return ($text -match 'congelad') -and ($text -notmatch 'congelamento encerrado')
}
