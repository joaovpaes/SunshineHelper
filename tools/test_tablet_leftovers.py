# -*- coding: utf-8 -*-
"""O bloco `encerrar` do teste no tablet (CE3) com um app de mentira: o que ele aceita, o que reprova e o que nunca deixa para trás."""
import concurrent.futures, unittest

from tablet_ps import SHELL, rodar


def bloco(ligado="$true", app=""):
    return rodar(FALSO.replace("LIGADO", ligado).replace("# APP", app)).splitlines()


@unittest.skipUnless(SHELL, "sem PowerShell")
class OQueSeguraATransmissao(unittest.TestCase):
    def test_o_app_que_faz_tudo_certo_passa_e_nada_fica_aberto(self):
        linhas = bloco()
        self.assertEqual([l for l in linhas if l.startswith("FAIL")], [])
        self.assertEqual([l for l in linhas if l.startswith("CASE")], [f"CASE 20{l}" for l in ("", "b", "c", "d", "e")])
        self.assertEqual([l for l in linhas if l.startswith("LEFT")], ["LEFT nothing"] * 5)
        self.assertEqual(len([l for l in linhas if l.startswith("PASS")]), 34, linhas)
        self.assertNotIn("STOP", linhas, "a transmissão acabou sozinha em todos os casos")

    def test_com_o_interruptor_desligado_nada_comeca(self):
        self.assertEqual([l.split(":")[0] for l in bloco(ligado="$false")], ["CASE 20", "NOTE closeGame.endLeftovers is off in settings.json"])

    def test_cada_defeito_reprova_o_caso_dele_e_nada_fica_aberto(self):
        defeitos = (
            # O defeito de 2026-12-23, nos dois jeitos de sair: ninguém fecha o programa e a transmissão continua.
            ("$ends = $false", "20", "it was ended after its 15 s"),
            ("$ends = $false", "20", "the stream ended by itself after End session"),
            ("$ends = $false", "20d", "the store was ended"),
            ("$endAfter = 5", "20", "it was ended after its 15 s"),
            ("$asks = $false", "20b", "the curtain asks about it after 15 s"),
            ("$asksAll = $true", "20", "nobody was asked"),
            ("$asksAll = $true", "20d", "nobody was asked"),
            ("$impatient = $true", "20c", "nothing is ended while it asks"),
            ("$ignoresB = $true", "20c", "it was left open, and the stream with it"),
            ("$deaf = $true", "20d", "the gate told the app"),
            ("$seesGame = $false", "20e", "the app closed nothing"),
            ("$seesGame = $false", "20e", "the program is still open, and the stream with it"),
        )
        nomes = list(dict.fromkeys(defeito for defeito, _, _ in defeitos))
        with concurrent.futures.ThreadPoolExecutor(4) as juntos:
            saidas = dict(zip(nomes, juntos.map(lambda defeito: bloco(app=defeito), nomes)))
        for defeito, caso, texto in defeitos:
            with self.subTest(defeito, caso=caso, texto=texto):
                linhas = saidas[defeito]
                do_caso = "\n".join(linhas).split(f"CASE {caso}\n")[1].split("CASE ")[0]
                self.assertIn(f"\nFAIL {texto}", "\n" + do_caso)
                self.assertEqual([l for l in linhas if l.startswith("LEFT")], ["LEFT nothing"] * 5)


# As funções de verdade do bloco; o relógio, o controle, o Playnite e o app são falsos. O app escreve no log o que o de verdade escreveria.
FALSO = r"""
Get-ToolFunction 'Test-FeatureOn', 'Get-LogTime', 'Test-LeftoverOpen', 'Stop-Leftover', 'Request-EndSession', 'Close-PlayniteByItself', 'Get-SecondsBetween',
    'Test-StreamEnds', 'Test-LeftoverCase', 'Test-LeftoverQuestion', 'Invoke-LeftoversBlock' | ForEach-Object { . ([scriptblock]::Create($_)) }
$tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsFolder 'tablet_leftovers.ps1'), [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$leftoverAsked' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$settings = [pscustomobject]@{ features = [pscustomobject]@{ flags = [pscustomobject]@{ 'closeGame.endLeftovers' = LIGADO } } }
$ends = $true; $endAfter = 15; $asks = $true; $asksAll = $false; $impatient = $false; $ignoresB = $false; $deaf = $false; $seesGame = $true
# APP
$script:now = [datetime]'2026-12-25T20:00:00'; $script:log = "before`n"; $script:events = @()
function Say([string]$Area, [string]$Text) { $script:log += "$($script:now.ToString('yyyy-MM-dd HH:mm:ss.fff')) [INFO] ${Area}: $Text`n" }
function At([double]$Seconds, [scriptblock]$Do) { $script:events += [pscustomobject]@{ Time = $script:now.AddSeconds($Seconds); Do = $Do } }
function Start-Sleep([double]$Seconds) {
    $end = $script:now.AddSeconds($Seconds)
    while ($next = $script:events | Where-Object Time -le $end | Sort-Object Time | Select-Object -First 1) {
        $script:events = @($script:events | Where-Object { $_ -ne $next }); $script:now = $next.Time; & $next.Do
    }
    $script:now = $end
    # Sunshine: nobody left in the group, no stream.
    if ($script:playniteGone -and -not (Test-LeftoverOpen)) { $script:stream = $false }
}
function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $end = $script:now.AddSeconds($TimeoutSeconds)
    while (-not (& $Condition)) { if ($script:now -ge $end) { return $false }; Start-Sleep 0.5 }
    return $true
}
function Start-Stream { $script:stream = $true; $script:playniteGone = $false; $script:game = $false; $script:question = $false; $script:presses = @(); $script:front = 'Playnite.FullscreenApp' }
function Stop-Session { 'STOP'; $script:stream = $false }
function Start-Leftover([string]$Name, [switch]$Window) {
    $script:leftover = [pscustomobject]@{ Name = $Name; Window = [bool]$Window; HasExited = $false }
    $script:leftover | Add-Member ScriptMethod Kill { $this.HasExited = $true }
}
function End-Left([string]$Why) { $script:leftover.HasExited = $true; Say 'endSession#4035' "ended '$($script:leftover.Name)': $Why" }
# What the app does once Playnite closed: $First is how the last line begins.
function Close-Left([string]$First) {
    $script:playniteGone = $true
    if ($First -like 'the person*' -and $deaf) { return }
    if ($script:game -and $seesGame) { Say 'endSession#4034' 'the person left by Playnite, and nothing was closed: a game is open'; return }
    $script:first = $First
    At 1 { Say 'endSession#4034' "still open in the stream after Playnite closed: '$($script:leftover.Name)'" }
    At $endAfter {
        $person = $script:leftover.Window -and $script:leftover.Name -ne 'Battle.net'
        if ($asksAll -or ($person -and $asks)) { $script:question = $true; Say 'curtain#6313' 'a program keeps the stream open: asking whether to end it'; if ($impatient) { $script:leftover.HasExited = $true } }
        elseif ($ends) { End-Left 'it did not close within 15 s'; Say 'endSession#4032' "${script:first}; nobody holds the stream and the gate left" }
    }
}
function Press([string]$Buttons, [int]$Times = 1) {
    if ($script:question) {
        $script:question = $false
        if ($Buttons -eq 'a') { End-Left 'the person chose to end it' }
        elseif ($ignoresB) { $script:leftover.HasExited = $true }
        else { $script:front = $script:leftover.Name }
        return
    }
    $script:presses += @($Buttons) * $Times
    if (($script:presses -join ' ') -eq 'overlay down down down a a') { Close-Left 'Playnite closed in 900 ms' }
}
function Open-Overlay { $script:presses = @('overlay') }
function Send-FalseStart { $script:game = $true }
function Get-Process { [pscustomobject]@{ Path = 'Playnite.FullscreenApp.exe' } }
function Start-Process([string]$FilePath, [string]$ArgumentList) {
    if ("$FilePath $ArgumentList" -ne 'Playnite.FullscreenApp.exe --shutdown') { throw "$FilePath $ArgumentList" }
    At 5 { Close-Left 'the person left by Playnite' }
}
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-ForegroundName { $script:front }
function Get-Session { if ($script:stream) { 'session' } }
function Test-StreamShown { $script:stream }
function Test-Restored([string]$When) { Check "PC back as before $When" (-not $script:stream) }
function Keep-Shot { }
function Note([string]$Text) { "NOTE $Text" }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { Write-Host "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail".Trim() }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    Write-Host "CASE $Id"; $script:events = @(); $script:leftover = $null
    & $Body
    if ($script:leftover) { Write-Host 'LEFT the program' } elseif (Test-FeatureOn 'closeGame.endLeftovers') { Write-Host 'LEFT nothing' }
}
Invoke-LeftoversBlock
"""


if __name__ == "__main__":
    unittest.main()
