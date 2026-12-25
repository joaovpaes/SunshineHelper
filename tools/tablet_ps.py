# -*- coding: utf-8 -*-
"""O PowerShell dos testes do tablet (test_tablet_*.py): roda um trecho com as funções de verdade de tools/tablet_*.ps1 e o resto falso."""
import os, pathlib, shutil, subprocess, tempfile

TOOLS = pathlib.Path(__file__).resolve().parent
# No PC, o Windows PowerShell (o mesmo que roda o teste no tablet); na CI (Linux), o pwsh.
SHELL = shutil.which("powershell") or shutil.which("pwsh")

# O texto de cada função pedida, esteja em que arquivo estiver. Uma que não existe para o teste: sem ela, o falso passaria no lugar.
FUNCOES = r"""
$toolsFolder = 'TOOLS'
function Get-ToolFunction([string[]]$Names) {
    $found = @{}
    foreach ($file in Get-ChildItem -LiteralPath 'TOOLS' -Filter 'tablet_*.ps1') {
        $tree = [Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$null, [ref]$null)
        foreach ($f in $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] }, $true)) { $found[$f.Name] = $f.Extent.Text }
    }
    foreach ($name in $Names) {
        if (-not $found.ContainsKey($name)) { throw "no function $name in tools/tablet_*.ps1" }
        $found[$name]
    }
}
"""


def rodar(codigo):
    with tempfile.TemporaryDirectory() as pasta:
        arquivo = pathlib.Path(pasta, "t.ps1")
        arquivo.write_text("$ErrorActionPreference = 'Stop'\n[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false\n"
                           f". '{TOOLS / 'tablet_results.ps1'}'\n{FUNCOES.replace('TOOLS', str(TOOLS))}\n{codigo}", encoding="utf-8-sig")
        feito = subprocess.run([SHELL, "-NoProfile", *(["-ExecutionPolicy", "Bypass"] if os.name == "nt" else []),
                                "-File", str(arquivo)], capture_output=True, encoding="utf-8", timeout=120)   # um laço sem fim no bloco reprova
    if feito.returncode:
        raise AssertionError(feito.stdout + feito.stderr)
    return feito.stdout.strip()
