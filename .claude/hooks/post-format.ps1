# PostToolUse (Edit|Write): formats only the C# file that changed. Silent when nothing changes.
. (Join-Path $PSScriptRoot 'common.ps1')

$data = Read-HookInput
if (-not $data) { exit 0 }
$file = [string]$data.tool_input.file_path
if ($file -notmatch '\.cs$' -or -not (Test-Path -LiteralPath $file)) { exit 0 }

$full = [System.IO.Path]::GetFullPath($file)
$prefix = [System.IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
if (-not $full.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) { exit 0 }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { exit 0 }

Set-Location -LiteralPath $Root
$relative = $full.Substring($prefix.Length).Replace('\', '/')
$before = (Get-FileHash -LiteralPath $full).Hash
& dotnet format SunshineHelper.sln --include $relative 2>&1 | Out-Null
if ((Get-FileHash -LiteralPath $full).Hash -ne $before) {
    @{ hookSpecificOutput = @{ hookEventName = 'PostToolUse'; additionalContext = "dotnet format ajustou $relative; releia antes de editar de novo." } } |
        ConvertTo-Json -Compress -Depth 4 | Write-Output
}
exit 0
