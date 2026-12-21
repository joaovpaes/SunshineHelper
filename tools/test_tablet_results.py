# -*- coding: utf-8 -*-
"""Testes do pacote por execução do teste no tablet (ROADMAP EV1): tools/tablet_results.ps1 e o logcat por caso."""
import json, os, pathlib, shutil, subprocess, tempfile, unittest

TOOLS = pathlib.Path(__file__).resolve().parent
# No PC, o Windows PowerShell (o mesmo que roda o teste no tablet); na CI (Linux), o pwsh.
SHELL = shutil.which("powershell") or shutil.which("pwsh")

EXEMPLO = r"""
$hide = { param($t) Hide-Games $t $games }
$games = '{"probe-game.exe":"JR1"}' | ConvertFrom-Json
$ok = New-RunCase '01' 'lista'; $ok.Seconds = 12.34
$ok.Checks.Add((New-Check 'PASS' 'in front (first)' 'probe-game')); $ok.Checks.Add((New-Check 'VER' 'a note'))
$bad = New-RunCase '02-JR1' 'abre'
$bad.Checks.Add((New-Check 'PASS' 'a')); $bad.Checks.Add((New-Check 'FAIL' 'b' 'why')); $bad.Files.Add('cases/02-JR1/001-fail.png')
$run = @{ State = 'done'; Started = [datetime]'2026-01-02T10:00:00'; Seconds = 60; Blocks = @('lista')
    Script = @{ Commit = 'abc'; Dirty = $false }; App = (Get-AppBuild '0.2.0-preview.7+0123abc') }
ConvertTo-RunJson $run @($ok, $bad) @('01', '02-JR1', '04-JR1') $hide
"""


def rodar(codigo):
    with tempfile.TemporaryDirectory() as pasta:
        arquivo = pathlib.Path(pasta, "t.ps1")
        arquivo.write_text("$ErrorActionPreference = 'Stop'\n[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false\n"
                           f". '{TOOLS / 'tablet_results.ps1'}'\n{codigo}", encoding="utf-8-sig")
        feito = subprocess.run([SHELL, "-NoProfile", *(["-ExecutionPolicy", "Bypass"] if os.name == "nt" else []),
                                "-File", str(arquivo)], capture_output=True, encoding="utf-8")
    if feito.returncode:
        raise AssertionError(feito.stdout + feito.stderr)
    return feito.stdout.strip()


@unittest.skipUnless(SHELL, "sem PowerShell")
class Pacote(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.dados = json.loads(rodar(EXEMPLO))

    def test_execucao(self):
        d = self.dados
        self.assertEqual((d["schema"], d["state"], d["blocks"]), (1, "done", ["lista"]))
        self.assertEqual(d["script"], {"commit": "abc", "dirty": False})
        self.assertEqual(d["app"], {"version": "0.2.0-preview.7", "commit": "0123abc"})
        self.assertTrue(d["started"].startswith("2026-01-02T10:00:00"))

    def test_caso_que_passou_com_nota_e_nome_do_jogo_oculto(self):
        caso = self.dados["cases"][0]
        self.assertEqual((caso["id"], caso["result"], caso["seconds"], caso["files"]), ("01", "pass", 12.3, []))
        self.assertEqual(caso["checks"][0], {"verdict": "PASS", "name": "in front (first)", "detail": "JR1"})

    def test_caso_que_falhou_leva_a_foto(self):
        caso = self.dados["cases"][1]
        self.assertEqual((caso["result"], caso["files"]), ("fail", ["cases/02-JR1/001-fail.png"]))

    def test_caso_previsto_que_nao_rodou_aparece(self):
        self.assertEqual(self.dados["notRun"], ["04-JR1"])

    def test_resultado_do_caso(self):
        for vereditos, esperado in ((["PASS", "CANCEL"], "cancelled"), (["FAIL", "CANCEL"], "fail"),
                                    (["VER"], "not-judged"), ([], "not-judged")):
            checks = ",".join(f"(New-Check '{v}' 'x')" for v in vereditos)
            self.assertEqual(rodar(f"Get-CaseResult @({checks})"), esperado, vereditos)

    def test_versao_sem_commit(self):
        self.assertEqual(json.loads(rodar("ConvertTo-Json (Get-AppBuild '0.1.0')")), {"version": "0.1.0", "commit": None})

    def test_nome_do_jogo_so_como_palavra_inteira(self):
        self.assertEqual(rodar("""Hide-Games "Probe.exe 'probe' probes" ('{"probe.exe":"JR2"}' | ConvertFrom-Json)"""),
                         "JR2 'JR2' probes")

    def test_foto_so_fica_se_o_caso_falhou(self):
        codigo = """
$dir = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()); New-Item -ItemType Directory $dir | Out-Null
$case = New-RunCase '01' 'x'; $case.Checks.Add((New-Check '%s' 'x'))
'a.png', 'b.png' | ForEach-Object { Set-Content (Join-Path $dir $_) 'x' }
$case.Files.Add('a.png'); $case.Files.Add('b.png'); $case.Asked.Add('b.png')
Remove-UnneededShots $case $dir
"$($case.Files -join ',')|$((Get-ChildItem $dir).Name -join ',')"
Remove-Item -Recurse $dir"""
        self.assertEqual(rodar(codigo % "PASS"), "b.png|b.png")
        self.assertEqual(rodar(codigo % "FAIL"), "a.png,b.png|a.png,b.png")


@unittest.skipUnless(SHELL, "sem PowerShell")
class Roteiro(unittest.TestCase):
    def test_os_arquivos_do_teste_no_tablet_nao_tem_erro_de_sintaxe(self):
        for nome in ("tablet_e2e.ps1", "tablet_adb.ps1", "tablet_results.ps1"):
            self.assertEqual(rodar(f"$e = $null; [void][Management.Automation.Language.Parser]::ParseFile('{TOOLS / nome}', "
                                   "[ref]$null, [ref]$e); $e | ForEach-Object Message"), "", nome)

    def test_execucao_com_tablet_e_tela_falsos(self):
        """As funções de verdade do tablet_e2e.ps1 rodam quatro casos; só o tablet, a tela e o app.log são falsos."""
        with tempfile.TemporaryDirectory() as pasta:
            rodar(FALSO.replace("PASTA", pasta).replace("TOOLS", str(TOOLS)))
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


# Tudo de tablet_e2e.ps1 entre "Report" e "Playnite", com o que fala com o aparelho trocado por falsos.
FALSO = r"""
foreach ($file in 'tablet_adb.ps1', 'tablet_e2e.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/$file", [ref]$null, [ref]$null)
    $wanted = 'Hide-Private', 'Get-HiddenNames', 'Write-Hidden', 'Check', 'Note', 'Keep-Shot', 'Test-Case', 'Complete-Case', 'Get-ScriptBuild', 'Save-Report'
    $functions = $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $wanted -contains $n.Name }, $true)
    $functions | ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
    $rules = $tree.Find({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$script:redactRules' }, $true)
    if ($rules) { . ([scriptblock]::Create($rules.Extent.Text)) }
}
$runDir = 'PASTA'; $PcName = 'GAMING-RIG'; $UserName = 'jogador'; $SunshineConfig = 'PASTA'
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
function Get-LastGameStart { }
function Set-Status { }
$run = @{ State = 'running'; Started = Get-Date; Seconds = 0; Blocks = @('lista'); Script = Get-ScriptBuild; App = Get-AppBuild '1.0+a' }
Test-Case '01' 'passes' { Keep-Shot 'open'; Check 'fine' $true }
Test-Case '02' 'fails' { $script:log += "line of 02: 192.168.0.9 probe-game`n"; Keep-Shot 'open'; Check 'broke' $false 'probe-game' }
Test-Case '03' 'to look at' { Check 'fine' $true; Keep-Shot 'tab' -Asked }
try { Test-Case '04' 'cancelled' { Keep-Shot 'open'; throw 'CANCELLED' } } catch { if ($_.Exception.Message -ne 'CANCELLED') { throw } }
"""


if __name__ == "__main__":
    unittest.main()
