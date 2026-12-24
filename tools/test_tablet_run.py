# -*- coding: utf-8 -*-
"""Uma execução do teste no tablet, com o tablet e a tela falsos: casos, fotos, cancelamento e os arquivos dos scripts."""
import json, pathlib, re, tempfile, unittest

from tablet_ps import SHELL, TOOLS, rodar


@unittest.skipUnless(SHELL, "sem PowerShell")
class FotoDaFalha(unittest.TestCase):
    def test_foto_tirada_durante_a_vigia_da_tela_vai_para_o_arquivo_dela(self):
        """Watch-Front e Watch-Screen têm a própria variável $out: a foto era gravada por cima do arquivo da vigia, e sumia."""
        codigo = r"""
Get-ToolFunction 'Get-ShotPath' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
function Watch-Probe { $out = 'screen.csv'; Get-ShotPath 'pc' }
$script:Out = 'fail.png'; Watch-Probe
"""
        self.assertEqual(rodar(codigo), "fail.png")


@unittest.skipUnless(SHELL, "sem PowerShell")
class Roteiro(unittest.TestCase):
    def test_os_arquivos_do_teste_no_tablet_nao_tem_erro_de_sintaxe(self):
        scripts = sorted(TOOLS.glob("tablet_*.ps1"))
        self.assertGreater(len(scripts), 10)
        for script in scripts:
            self.assertEqual(rodar(f"$e = $null; [void][Management.Automation.Language.Parser]::ParseFile('{script}', "
                                   "[ref]$null, [ref]$e); $e | ForEach-Object Message"), "", script.name)

    def test_nenhuma_funcao_do_tablet_esta_em_dois_arquivos(self):
        """Os arquivos são carregados um depois do outro: a segunda tomaria o lugar da primeira sem avisar."""
        nomes = [n for s in TOOLS.glob("tablet_*.ps1") for n in re.findall(r"^function ([\w-]+)", s.read_text(encoding="utf-8-sig"), re.M)]
        self.assertGreater(len(nomes), 100)
        self.assertEqual({n for n in nomes if nomes.count(n) > 1}, set())

    def test_execucao_com_tablet_e_tela_falsos(self):
        """As funções de verdade do tablet_e2e.ps1 rodam quatro casos; só o tablet, a tela e o app.log são falsos."""
        with tempfile.TemporaryDirectory() as pasta:
            rodar(FALSO.replace("PASTA", pasta).replace("TOOLS", str(TOOLS)).replace("STRANGE", ""))
            raiz = pathlib.Path(pasta)
            dados = json.loads((raiz / "results.json").read_text(encoding="utf-8"))
            self.assertEqual([(c["id"], c["result"]) for c in dados["cases"]],
                             [("01", "pass"), ("02", "fail"), ("03", "pass"), ("04", "cancelled")])
            self.assertEqual((dados["state"], dados["notRun"]), ("running", ["05"]))
            self.assertRegex(dados["script"]["commit"] or "", "^([0-9a-f]{40})?$")
            for caso in dados["cases"]:
                for arquivo in caso["files"]:
                    self.assertTrue((raiz / arquivo).is_file(), arquivo)
            fotos = sorted(f.relative_to(raiz).as_posix() for f in raiz.rglob("*.png"))
            self.assertEqual(fotos, ["cases/02/002-open.png", "cases/02/003-fail.png", "cases/03/004-tab.png"])
            app_log = (raiz / "cases/02/app.log").read_text(encoding="utf-8")
            self.assertEqual(app_log.strip(), "line of 02: <ip> JR1")
            self.assertIn("since 02", (raiz / "cases/02/moonlight.log").read_text(encoding="utf-8"))
            relatorio = (raiz / "report.md").read_text(encoding="utf-8")
            self.assertIn("- FAIL  broke (JR1)", relatorio)
            self.assertIn("com falha: 1", relatorio)
            self.assertNotIn("probe-game", relatorio + (raiz / "results.json").read_text(encoding="utf-8"))
            sumario = (raiz / "summary.md").read_text(encoding="utf-8")
            self.assertIn("- 02 · fails: broke (JR1)", sumario)
            self.assertIn("sem execução anterior", sumario)

    def test_so_jogos_do_teste_podem_abrir_em_qualquer_caso(self):
        for jogo, parou in ("id-of-jr1", "False"), ("id-of-another", "True"):
            with tempfile.TemporaryDirectory() as pasta:
                rodar(FALSO.replace("PASTA", pasta).replace("TOOLS", str(TOOLS)).replace("STRANGE", jogo))
                self.assertEqual(pathlib.Path(pasta, "stopped.txt").read_text().strip(), parou, jogo)
                caso = json.loads(pathlib.Path(pasta, "results.json").read_text(encoding="utf-8"))["cases"][-1]
                self.assertEqual((caso["id"], caso["result"]), ("02-JR1", "fail" if parou == "True" else "pass"), jogo)


# O relatório do tablet_e2e.ps1 (seção "Report"), com o que fala com o aparelho trocado por falsos.
FALSO = r"""
Get-ToolFunction 'Hide-Private', 'Get-HiddenNames', 'Write-Hidden', 'Check', 'Note', 'Keep-Shot', 'Test-Case', 'Complete-Case', 'Get-ScriptBuild', 'Save-Report', 'Test-LastStart' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_adb.ps1", [ref]$null, [ref]$null)
$rules = $tree.Find({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$script:redactRules' }, $true)
. ([scriptblock]::Create($rules.Extent.Text))
$runDir = 'PASTA'; $previous = $null; $PcName = 'GAMING-RIG'; $UserName = 'jogador'; $SunshineConfig = 'PASTA'
$games = '{"probe-game.exe":"JR1"}' | ConvertFrom-Json
$plan = [ordered]@{ '01' = 1; '02' = 1; '03' = 1; '04' = 1; '05' = 1 }
$results = New-Object System.Collections.Generic.List[object]
$clock = [Diagnostics.Stopwatch]::StartNew(); $script:shotNumber = 1; $script:cancelArmed = $true; $cancelFile = 'PASTA/none'
$script:log = "before`n"
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-TabletClock { "since $($script:current.Id)" }
function Invoke-Logcat([string]$From) { Write-Hidden $From $Out }
function Invoke-PcShot { Set-Content -LiteralPath $Out 'picture' }
$script:lastStart = $null; $jrMap = '{"JR1":{"id":"id-of-jr1"}}' | ConvertFrom-Json
function Get-LastGameStart { $script:lastStart }
function Set-Status { }
$run = @{ State = 'running'; Started = Get-Date; Seconds = 0; Blocks = @('lista'); Script = Get-ScriptBuild; App = Get-AppBuild '1.0+a' }
Test-Case '01' 'passes' { Keep-Shot 'open'; Check 'fine' $true }
Test-Case '02' 'fails' { $script:log += "line of 02: 192.168.0.9 probe-game`n"; Keep-Shot 'open'; Check 'broke' $false 'probe-game' }
Test-Case '03' 'to look at' { Check 'fine' $true; Keep-Shot 'tab' -Asked }
try { Test-Case '04' 'cancelled' { Keep-Shot 'open'; throw 'CANCELLED' } } catch { if ($_.Exception.Message -ne 'CANCELLED') { throw } }
if ('STRANGE') {
    $script:stopped = $false
    try { Test-Case '02-JR1' 'opens another game' { Check 'fine' $true; $script:lastStart = 'x|GamesEditor:Starting Probe, STRANGE, y' } } catch { $script:stopped = $_.Exception.Message -eq 'CANCELLED' }
    Set-Content 'PASTA/stopped.txt' "$script:stopped"
}
"""


if __name__ == "__main__":
    unittest.main()
