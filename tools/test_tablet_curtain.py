# -*- coding: utf-8 -*-
"""O bloco `saida` do teste no tablet (CE2) com um app de mentira: o que ele aceita, o que reprova e o que nunca faz."""
import json, pathlib, re, tempfile, unittest

from tablet_ps import SHELL, rodar


def bloco(pasta, ligado="$true", steam="$true", app=""):
    return rodar(FALSO.replace("PASTA", pasta).replace("LIGADO", ligado).replace("OPEN_STEAM", steam).replace("# APP", app)).splitlines()


@unittest.skipUnless(SHELL, "sem PowerShell")
class SaidaDaCortina(unittest.TestCase):
    def test_o_app_que_faz_tudo_certo_passa_em_todos_os_casos(self):
        with tempfile.TemporaryDirectory() as pasta:
            linhas = bloco(pasta)
            aviso = json.loads(pathlib.Path(pasta, "playnite-event.json").read_text(encoding="utf-8"))
        self.assertEqual([l for l in linhas if not l.startswith("PASS")], ["CASE 19", "CASE 19b", "STEAM", "CASE 19c", "STOP"])
        self.assertEqual(len([l for l in linhas if l.startswith("PASS")]), 9, linhas)
        self.assertEqual((aviso["schemaVersion"], aviso["event"], aviso["installDirectory"]), (1, "starting", ""))
        self.assertRegex(aviso["at"], r"^\d{4}-\d\d-\d\dT[\d:.]+Z$")

    def test_com_o_interruptor_desligado_nada_comeca(self):
        with tempfile.TemporaryDirectory() as pasta:
            linhas = bloco(pasta, ligado="$false")
            self.assertEqual(list(pathlib.Path(pasta).iterdir()), [])
        self.assertEqual([l.split(":")[0] for l in linhas], ["CASE 19", "NOTE transitions.curtainExit is off in settings.json"])

    def test_sem_a_steam_aberta_o_caso_da_loja_so_avisa(self):
        with tempfile.TemporaryDirectory() as pasta:
            linhas = bloco(pasta, steam="$false")
        self.assertNotIn("STEAM", linhas)
        self.assertIn("NOTE Steam is closed", linhas[linhas.index("CASE 19b") + 1])

    def test_cada_defeito_reprova_o_caso_dele(self):
        for defeito, caso, texto in (
            ("$exitAfter = 99", "19", "the way out shows up after 15 s"),
            ("$exitAfter = 22", "19", "the way out shows up after 15 s"),
            ("$deaf = $true", "19", "B goes back to Playnite"),
            ("$afterStore = 60", "19b", "with no game it goes back to Playnite 30 s later"),
            ("$backWithExit = $false", "19b", "the curtain comes back with the way out"),
        ):
            with self.subTest(defeito), tempfile.TemporaryDirectory() as pasta:
                linhas = bloco(pasta, app=defeito)
                do_caso = "\n".join(linhas).split(f"CASE {caso}\n")[1].split("CASE ")[0]
                self.assertRegex(do_caso, f"(?m)^FAIL {re.escape(texto)}")


# As funções de verdade do bloco; o relógio, o controle, a Steam e o app são falsos. O app escreve no log o que a cortina escreveria.
FALSO = r"""
Get-ToolFunction 'Test-FeatureOn', 'Send-FalseStart', 'Test-ExitTaken', 'Invoke-ExitBlock', 'Get-LogTime' | ForEach-Object { . ([scriptblock]::Create($_)) }
$tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsFolder 'tablet_blocks.ps1'), [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -match '^\$exit(Shown|Taken)$' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$appData = 'PASTA'
$settings = [pscustomobject]@{ features = [pscustomobject]@{ flags = [pscustomobject]@{ 'transitions.curtainExit' = LIGADO } } }
$exitAfter = 15; $afterStore = 30; $deaf = $false; $backWithExit = $true
# APP
$script:now = [datetime]'2026-12-24T20:00:00'; $script:log = "before`n"; $script:events = @(); $script:mode = 'none'; $script:front = 'Playnite.FullscreenApp'
function Say([string]$Text) { $script:log += "$($script:now.ToString('yyyy-MM-dd HH:mm:ss.fff')) [INFO] curtain#6300: $Text`n" }
function At([double]$Seconds, [scriptblock]$Do) { $script:events += [pscustomobject]@{ Time = $script:now.AddSeconds($Seconds); Do = $Do } }
function Start-Sleep([double]$Seconds) {
    $end = $script:now.AddSeconds($Seconds)
    while ($next = $script:events | Where-Object Time -le $end | Sort-Object Time | Select-Object -First 1) {
        $script:events = @($script:events | Where-Object { $_ -ne $next }); $script:now = $next.Time; & $next.Do
    }
    $script:now = $end
}
function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $end = $script:now.AddSeconds($TimeoutSeconds)
    while (-not (& $Condition)) { if ($script:now -ge $end) { return $false }; Start-Sleep 0.5 }
    return $true
}
function Leave { $script:mode = 'none'; $script:events = @(); Say 'left: the target is in front' }
function Ask-Exit { $script:mode = 'exit'; Say 'shows the way out (Launch)' }
function Press([string]$Buttons) {
    if ($Buttons -eq 'b' -and $script:mode -eq 'exit' -and -not $deaf) { Say 'the person goes back to Playnite (B)'; Leave }
    if ($Buttons -eq 'a' -and $script:mode -eq 'store') { $script:mode = 'pulled'; Say 'pulled back to show the launcher (A)' }
}
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-ForegroundName { $script:front }
function Start-Stream { }
function Stop-Session { 'STOP' }
function Restore-ListView { }
function Keep-Shot { }
function Test-PlayniteResponds { }
function Note([string]$Text) { "NOTE $Text" }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail" }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) { "CASE $Id"; & $Body; $script:mode = 'none'; $script:events = @() }
$realStart = ${function:Send-FalseStart}
function Send-FalseStart { . $realStart; $script:events = @(); $script:mode = 'covering'; Say 'shown (Launch)'; At $exitAfter { if ($script:mode -eq 'covering') { Ask-Exit } } }
function Start-Process([string]$FilePath) { 'STEAM'; At 8 { $script:mode = 'store'; Say 'asking about Steam' } }
$window = [pscustomobject]@{ MainWindowHandle = 5 }
$window | Add-Member ScriptMethod CloseMainWindow {
    At 2.5 { if ($backWithExit) { Ask-Exit }; At $afterStore { Say 'now BackToPlaynite'; Leave } }
}
function Get-Process([string]$Name) { if ($Name -eq 'steam') { if (OPEN_STEAM) { 'steam' } } else { $window } }
Invoke-ExitBlock
"""


if __name__ == "__main__":
    unittest.main()
