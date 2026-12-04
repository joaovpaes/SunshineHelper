# PreToolUse: blocks destructive commands, asks during the freeze and checks the build
# before "git push" and "gh pr create". Exit 2 blocks the tool call (reason on stderr).
. (Join-Path $PSScriptRoot 'common.ps1')

function Block([string] $reason) {
    [Console]::Error.WriteLine("Bloqueado pelo hook: $reason")
    exit 2
}

# Splits a command line into simple commands, each one a list of words. Quotes are respected,
# so a commit message that mentions "git push --force" is not mistaken for the command.
function Split-Command([string] $text) {
    # PowerShell here-strings are data too.
    $text = [regex]::Replace($text, '(?ms)@([''"])[ \t]*\r?\n.*?^\1@', '""')
    # Here-document bodies are data, not commands.
    $text = [regex]::Replace($text, '(?ms)<<-?\s*([''"]?)(\w+)\1([^\n]*)\n.*?^\s*\2\s*$', '$3')
    $text = $text -replace '\\\r?\n', ' '
    $commands = New-Object System.Collections.ArrayList
    $words = New-Object System.Collections.ArrayList
    $word = New-Object System.Text.StringBuilder
    $has = $false
    $quote = $null
    foreach ($c in ($text + "`n").ToCharArray()) {
        if ($quote) {
            if ($c -eq $quote) { $quote = $null } else { [void]$word.Append($c) }
        }
        elseif ($c -eq '"' -or $c -eq "'") { $quote = $c; $has = $true }
        elseif (" `t`r`n;&|()".IndexOf($c) -ge 0) {
            if ($has) { [void]$words.Add($word.ToString()); [void]$word.Clear(); $has = $false }
            if ("`n;&|()".IndexOf($c) -ge 0 -and $words.Count -gt 0) {
                [void]$commands.Add($words.ToArray()); $words.Clear()
            }
        }
        else { [void]$word.Append($c); $has = $true }
    }
    if ($has) { [void]$words.Add($word.ToString()) }
    if ($words.Count -gt 0) { [void]$commands.Add($words.ToArray()) }
    return , $commands
}

function Resolve-Target([string] $path, [string] $base) {
    $p = $path -replace '^(~|\$HOME|\$\{HOME\}|\$env:USERPROFILE)(?=$|[\\/])', $env:USERPROFILE
    $p = $p -replace '^(\$CLAUDE_PROJECT_DIR|\$\{CLAUDE_PROJECT_DIR\})', $Root
    if ($p -match '[$`%]') { return $null }                       # unknown variable: cannot prove it
    if ($p -match '^/([a-zA-Z])(/.*)?$') { $p = $Matches[1] + ':' + $(if ($Matches[2]) { $Matches[2] } else { '/' }) }
    elseif ($p.StartsWith('/')) { return $null }                  # /tmp, /usr and the like
    $p = $p -replace '[*?\[\]<>]', '_'
    try {
        if (-not [System.IO.Path]::IsPathRooted($p)) { $p = Join-Path $base $p }
        return [System.IO.Path]::GetFullPath($p)
    }
    catch { return $null }
}

function Test-InsideRepo([string] $full) {
    if (-not $full) { return $false }
    $prefix = [System.IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    return $full.TrimEnd('\').StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)
}

$script:isCommit = $false
$script:isPush = $false

function Test-Commands([string] $text, [string] $dir, [int] $depth) {
    foreach ($words in (Split-Command $text)) {
        $w = @($words)
        while ($w.Count -gt 0 -and ($w[0] -match '^\w+=' -or $w[0] -in 'sudo', 'command', 'time', 'then', 'do', 'else', '{')) {
            $w = @($w | Select-Object -Skip 1)
        }
        if ($w.Count -eq 0) { continue }
        $name = (($w[0] -split '[\\/]')[-1] -replace '\.exe$', '').ToLowerInvariant()
        $rest = @($w | Select-Object -Skip 1)

        if ($name -in 'cd', 'sl', 'chdir', 'pushd', 'set-location' -and $rest.Count -gt 0) {
            $next = Resolve-Target $rest[-1] $dir
            if ($next) { $dir = $next } else { $dir = 'C:\__unknown__' }
            continue
        }

        # bash -c "..." and powershell -Command "..." carry another command line.
        if ($depth -lt 3 -and $name -in 'bash', 'sh', 'powershell', 'pwsh', 'cmd') {
            for ($i = 0; $i -lt $rest.Count - 1; $i++) {
                if ($rest[$i] -match '^(-l?c|-command|/c)$') {
                    Test-Commands (($rest | Select-Object -Skip ($i + 1)) -join ' ') $dir ($depth + 1)
                    break
                }
            }
            continue
        }

        if ($name -eq 'git') {
            $gitDir = $dir
            $i = 0
            while ($i -lt $rest.Count -and $rest[$i].StartsWith('-')) {
                if ($rest[$i] -ceq '-C' -and $i + 1 -lt $rest.Count) { $gitDir = Resolve-Target $rest[$i + 1] $dir; $i += 2 }
                elseif ($rest[$i] -ceq '-c') { $i += 2 }
                else { $i += 1 }
            }
            if ($i -ge $rest.Count) { continue }
            $sub = $rest[$i]
            $a = @($rest | Select-Object -Skip ($i + 1))
            if ($sub -eq 'reset' -and $a -contains '--hard') { Block 'git reset --hard apaga trabalho não salvo.' }
            if ($sub -eq 'commit') { $script:isCommit = $true }
            if ($sub -eq 'push') {
                $script:isPush = $true
                if (@($a | Where-Object { $_ -cmatch '^(--force($|=|-with-lease|-if-includes)|-[a-zA-Z]*f)' -or $_ -match '^\+' }).Count) {
                    Block 'push forçado reescreve o histórico no GitHub.'
                }
                if ($a -contains '--all' -or $a -contains '--mirror') { Block 'push de todos os ramos inclui a main.' }
                $positional = @($a | Where-Object { -not $_.StartsWith('-') -and $_ -notmatch '^\d*[<>]' })
                $refs = @($positional | Select-Object -Skip 1)
                if ($refs.Count -eq 0 -and $a -notcontains '--tags') { $refs = @('HEAD') }
                foreach ($ref in $refs) {
                    $target = ($ref -split ':')[-1] -replace '^refs/heads/', ''
                    if ($target -in 'HEAD', '@') { $target = (& git -C $gitDir rev-parse --abbrev-ref HEAD 2>$null) }
                    if ($target -eq 'main') { Block 'push direto na main é proibido; use um ramo e um PR.' }
                }
            }
            continue
        }

        if ($name -eq 'gh' -and $rest.Count -ge 2 -and $rest[0] -eq 'pr' -and $rest[1] -eq 'create') {
            $script:isPush = $true
            continue
        }

        $recursive = $false
        if ($name -eq 'rm') { $recursive = @($rest | Where-Object { $_ -match '^(--recursive|-[a-qs-z]*r[a-z]*|-recurse)$' }).Count -gt 0 }
        elseif ($name -in 'remove-item', 'ri', 'del', 'erase', 'rd', 'rmdir') {
            $recursive = @($rest | Where-Object { $_ -match '^(-r(e(c(u(r(s(e)?)?)?)?)?)?(:.*)?|/s)$' }).Count -gt 0
        }
        if ($recursive) {
            $targets = @($rest | Where-Object { $_ -notmatch '^(-|/[sqfa]$|\d*[<>]|[{}]$)' } | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
            if ($targets.Count -eq 0) { Block 'remoção recursiva sem destino verificável.' }
            foreach ($t in $targets) {
                if (-not (Test-InsideRepo (Resolve-Target $t $dir))) { Block "remoção recursiva fora do repositório: $t" }
            }
        }
    }
}

$data = Read-HookInput
if (-not $data -or -not $data.tool_input.command) { exit 0 }
$cwd = if ($data.cwd) { [string]$data.cwd } else { $Root }

$command = [string]$data.tool_input.command
if ($data.tool_name -eq 'PowerShell') {
    # Script blocks hold commands: "if ($?) {git push}". "${name}" is a variable and stays.
    $command = $command -replace '(?<!\$)\{', ';' -replace '(?<!\$\{\w{0,60})\}', ';' -replace '`\r?\n', ' '
}
Test-Commands $command $cwd 0

$ask = $null
if (($script:isCommit -or $script:isPush) -and (Test-Frozen)) {
    $files = @(& git -C $Root diff --name-only 'origin/main...HEAD' 2>$null)
    if ($script:isCommit) { $files += @(& git -C $Root status --porcelain 2>$null | ForEach-Object { $_.Substring(3) }) }
    $hit = @($files | Where-Object { $_ -match '^"?(src|tests)/' } | Select-Object -Unique)
    if ($hit.Count) {
        $ask = "Congelamento até o A10: o ramo toca src/ ou tests/ ($($hit.Count) arquivo(s), ex.: $($hit[0])). Confirmar?"
    }
}

if ($script:isPush) {
    $check = Join-Path $Root 'tools/verificar_rapido.ps1'
    $out = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $check)
    if ($LASTEXITCODE -eq 2) {
        [Console]::Error.WriteLine("Bloqueado pelo hook: a verificação local falhou. Corrija e tente de novo.")
        $out | ForEach-Object { [Console]::Error.WriteLine($_) }
        exit 2
    }
}

if ($ask) {
    @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = 'ask'; permissionDecisionReason = $ask } } |
        ConvertTo-Json -Compress -Depth 4 | Write-Output
}
exit 0
