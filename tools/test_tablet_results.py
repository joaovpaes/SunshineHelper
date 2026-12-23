# -*- coding: utf-8 -*-
"""Testes do pacote por execução do teste no tablet (ROADMAP EV1, EV2): tools/tablet_results.ps1, o logcat por caso, o
summary.md com a diferença contra a execução anterior e o vigia da tela do bloco "cortina" (E23)."""
import json, os, pathlib, re, shutil, subprocess, tempfile, unittest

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


def execucao(casos, nao_rodaram=(), estado="done"):
    """Um results.json mínimo; casos: (id, resultado, [nomes das verificações que falharam])."""
    lista = [{"id": i, "title": f"caso {i}", "result": r, "seconds": 1.0, "files": [],
              "checks": [{"verdict": "FAIL", "name": n, "detail": "por quê"} for n in falhas] or
                        [{"verdict": "PASS", "name": "ok", "detail": ""}]} for i, r, falhas in casos]
    return {"schema": 1, "state": estado, "started": "2026-01-02T10:00:00", "seconds": 125.0,
            "script": {"commit": "a" * 40, "dirty": True}, "app": {"version": "0.2.0-preview.7", "commit": "0123abc"},
            "blocks": ["lista"], "cases": lista, "notRun": list(nao_rodaram)}


def resumo(atual, anterior):
    """summary.md da execução atual contra a anterior (None: sem anterior)."""
    with tempfile.TemporaryDirectory() as pasta:
        pathlib.Path(pasta, "atual.json").write_text(json.dumps(atual), encoding="utf-8")
        carrega = "$null"
        if anterior is not None:
            pathlib.Path(pasta, "anterior.json").write_text(json.dumps(anterior), encoding="utf-8")
            carrega = (f"[pscustomobject]@{{ Name = 'e2e-20260101-090000'; "
                       f"Data = (Get-Content -Raw -Encoding UTF8 '{pasta}/anterior.json' | ConvertFrom-Json) }}")
        return rodar(f"$atual = Get-Content -Raw -Encoding UTF8 '{pasta}/atual.json' | ConvertFrom-Json\n"
                     f"ConvertTo-RunSummary $atual ({carrega})")


@unittest.skipUnless(SHELL, "sem PowerShell")
class Resumo(unittest.TestCase):
    """EV2: o summary.md diz o que é novo, consertado e persistente contra a execução anterior."""

    def test_diferenca_contra_a_anterior(self):
        anterior = execucao([("01", "pass", []), ("02", "fail", ["b"]), ("03", "fail", ["c"]), ("05", "fail", ["e"]),
                             ("06", "fail", ["f"])])
        atual = execucao([("01", "fail", ["quebrou"]), ("02", "pass", []), ("03", "fail", ["c"]), ("04", "fail", ["d"]),
                          ("06", "not-judged", [])], nao_rodaram=["05"])
        texto = resumo(atual, anterior)
        secoes = {bloco.split("\n")[0]: bloco for bloco in texto.split("## ")[1:]}
        self.assertIn("e2e-20260101-090000", texto)
        self.assertIn("- 01 · caso 01: quebrou (por quê)", secoes["Novas falhas (2)"])
        self.assertIn("- 04 · caso 04: d (por quê)", secoes["Novas falhas (2)"])
        self.assertIn("- 03 · caso 03: c (por quê)", secoes["Persistentes (1)"])
        self.assertIn("- 02 · caso 02", secoes["Consertados (1)"])
        sem_noticia = secoes["Falharam antes, sem resultado agora (2)"]
        self.assertIn("- 05", sem_noticia)
        self.assertIn("- 06", sem_noticia)
        self.assertIn("- 05", secoes["Não rodaram (1)"])
        self.assertIn("passaram 1 · falharam 3 · só nota 1", texto)
        self.assertIn("app 0.2.0-preview.7 (0123abc) · roteiro aaaaaaa (alterado)", texto)

    def test_sem_execucao_anterior(self):
        texto = resumo(execucao([("01", "fail", ["x"]), ("02", "pass", [])]), None)
        self.assertIn("sem execução anterior", texto)
        self.assertIn("- 01 · caso 01: x (por quê)", texto)
        self.assertNotIn("Consertados", texto)

    def test_nada_mudou(self):
        texto = resumo(execucao([("01", "pass", [])]), execucao([("01", "pass", [])]))
        self.assertIn("Nada mudou", texto)

    def test_ate_3_kb(self):
        atual = execucao([(f"{i:02}-JR1", "fail", ["uma verificação comprida " * 4] * 3) for i in range(80)])
        texto = resumo(atual, None)
        self.assertLessEqual(len(texto.encode("utf-8")), 3072)
        self.assertIn("results.json", texto.splitlines()[-1])

    def test_execucao_anterior_mais_recente_e_valida(self):
        with tempfile.TemporaryDirectory() as pasta:
            raiz = pathlib.Path(pasta)
            def pasta_com(nome, conteudo):
                (raiz / nome).mkdir()
                if conteudo is not None:
                    (raiz / nome / "results.json").write_text(conteudo, encoding="utf-8")
            pasta_com("e2e-20260101-080000", json.dumps(execucao([("01", "pass", [])])))
            pasta_com("e2e-20260101-090000", json.dumps(execucao([("02", "pass", [])])))
            pasta_com("e2e-20260101-100000", None)                       # recusou a autorização: sem results.json
            pasta_com("e2e-20260101-103000", "{quebrado")
            pasta_com("e2e-20260101-104000", json.dumps({**execucao([("03", "pass", [])]), "schema": 99}))
            pasta_com("e2e-20260101-105000", json.dumps(execucao([])))   # nenhum caso
            pasta_com("e2e-20260101-110000", None)                       # esta execução
            pasta_com("e2e-20260101-120000", json.dumps(execucao([("04", "pass", [])])))  # depois desta
            saida = rodar(f"$p = Find-PreviousRun '{pasta}' '{pasta}/e2e-20260101-110000'; \"$($p.Name)|$($p.Data.cases[0].id)\"")
            self.assertEqual(saida, "e2e-20260101-090000|02")
            self.assertEqual(rodar(f"$null -eq (Find-PreviousRun '{pasta}' '{pasta}/e2e-20260101-080000')"), "True")


def linha(texto):
    return f"2026-01-02 10:00:00.000 [Info] {texto}"


SESSAO = linha("session: op 'session-start', ok True")


def abertura(ms, foco="taken"):
    return linha(f"overlay: open report: focus={foco}; before='x'; 100ms=overlay; 300ms=overlay; got-front=yes; pause=off; open-ms={ms}")


def quadros(texto):
    return linha(f"overlay: frames by screen (frames, over 100 ms, longest ms): {texto}")


def medir(logs):
    """Measure-AppLogs sobre os app.log dos casos, na ordem."""
    with tempfile.TemporaryDirectory() as pasta:
        for i, texto in enumerate(logs):
            pathlib.Path(pasta, f"{i}.log").write_text(texto, encoding="utf-8")
        lista = ",".join(f"(Get-Content -Raw -Encoding UTF8 '{pasta}/{i}.log')" for i in range(len(logs)))
        return json.loads(rodar(f"ConvertTo-Json -Depth 6 (Measure-AppLogs @({lista}))"))


@unittest.skipUnless(SHELL, "sem PowerShell")
class Metricas(unittest.TestCase):
    """EV6: abertura do overlay (1ª da sessão e seguintes; comum e administrador; mediana e p95) e quadros > 100 ms por
    tela, com as trocas de tela à parte, tirados dos app.log dos casos."""

    def test_abertura_primeira_da_sessao_e_seguintes(self):
        m = medir(["\n".join([SESSAO, abertura(300), abertura(100), abertura(120)]),
                   "\n".join([abertura(90), SESSAO, abertura(280), abertura(140, "refused-asked-task")])])
        comum = m["openings"]["normal"]
        self.assertEqual(comum["first"], {"values": [300, 280], "count": 2, "median": 290, "p95": 300})
        self.assertEqual(comum["next"], {"values": [100, 120, 90], "count": 3, "median": 100, "p95": 120})
        self.assertEqual(m["openings"]["admin"]["next"]["values"], [140])
        self.assertEqual(m["openings"]["admin"]["first"]["count"], 0)

    def test_administrador_pela_tarefa(self):
        m = medir(["\n".join([SESSAO, abertura(400, "taken-with-freeze"), abertura(200, "asked-with-freeze"),
                              abertura(150, "refused-asked-task")])])
        self.assertEqual(m["openings"]["admin"]["first"]["values"], [400])
        self.assertEqual(m["openings"]["admin"]["next"]["values"], [200, 150])
        self.assertEqual(m["openings"]["normal"]["next"]["count"], 0)

    def test_p95_pelo_posto_mais_proximo(self):
        m = medir(["\n".join([SESSAO, abertura(999)] + [abertura(ms) for ms in range(1, 21)])])
        self.assertEqual((m["openings"]["normal"]["next"]["median"], m["openings"]["normal"]["next"]["p95"]), (10, 19))

    def test_abertura_antes_de_qualquer_sessao_conta_como_seguinte(self):
        m = medir([abertura(130)])
        self.assertEqual(m["openings"]["normal"]["next"]["values"], [130])

    def test_quadros_somados_por_tela_e_trocas_a_parte(self):
        m = medir([quadros("Home 10 0 33; Adjust 20 2 180; screen changes 3 1 140"),
                   quadros("Adjust 5 1 240; Profiles 4 0 50; screen changes 1 0 60")])
        self.assertEqual(m["frames"]["Adjust"], {"frames": 25, "slow": 3, "longestMs": 240})
        self.assertEqual(m["frames"]["Home"], {"frames": 10, "slow": 0, "longestMs": 33})
        self.assertNotIn("screen changes", m["frames"])
        self.assertEqual(m["screenChanges"], {"frames": 4, "slow": 1, "longestMs": 140})

    def test_troca_de_resolucao_ou_hdr_a_parte(self):
        # PV3: a espera enquanto o Windows troca a resolução ou o HDR não é da tela.
        m = medir([quadros("Adjust 20 0 40; display changes 3 2 420"), quadros("Profiles 4 0 50; display changes 2 1 1069")])
        self.assertNotIn("display changes", m["frames"])
        self.assertEqual(m["displayChanges"], {"frames": 5, "slow": 3, "longestMs": 1069})

    def test_sem_nada_nos_logs(self):
        m = medir(["", "nada aqui"])
        self.assertEqual((m["frames"], m["screenChanges"]["frames"], m["displayChanges"]["frames"],
                          m["openings"]["normal"]["next"]["count"]), ({}, 0, 0, 0))

    def test_resumo_mostra_as_metricas_e_a_mediana_anterior(self):
        atual = execucao([("01", "pass", [])])
        atual["metrics"] = medir(["\n".join([SESSAO, abertura(300), abertura(100), abertura(120),
                                             quadros("Adjust 20 2 180; Home 10 0 33; screen changes 3 1 140; display changes 2 1 900")])])
        anterior = execucao([("01", "pass", [])])
        anterior["metrics"] = medir(["\n".join([SESSAO, abertura(310), abertura(90)])])
        texto = resumo(atual, anterior)
        self.assertIn("## Métricas", texto)
        self.assertIn("Abertura, jogo comum: 1ª 300 ms (1; antes 310) · seguintes mediana 110, p95 120 ms (2; antes 90)", texto)
        self.assertIn("Abertura, administrador: sem medida", texto)
        self.assertIn("Quadros > 100 ms: Ajustes 2 de 20 (máx. 180 ms) · Início 0 de 10 (máx. 33 ms)", texto)
        self.assertIn("Trocas de tela: 1 de 3 acima de 100 ms (máx. 140 ms)", texto)
        self.assertIn("Durante a troca de resolução ou HDR (do Windows): 1 de 2 acima de 100 ms (máx. 900 ms)", texto)
        self.assertLess(texto.index("## Métricas"), texto.index("Nada mudou"))

    def test_resumo_sem_metricas(self):
        self.assertNotIn("Métricas", resumo(execucao([("01", "pass", [])]), None))

    def test_metricas_entram_no_results_json(self):
        dados = json.loads(rodar(EXEMPLO.replace("ConvertTo-RunJson $run @($ok, $bad) @('01', '02-JR1', '04-JR1') $hide",
                                                 "ConvertTo-RunJson $run @($ok) @('01') $hide (Measure-AppLogs @('x'))")))
        self.assertEqual(dados["metrics"]["frames"], {})


def olhares(*linhas):
    """Linhas do tablet_front.ps1: (segundo, maior intervalo em ms, "programa=%,programa=%")."""
    return "\n".join(f"2026-01-02 10:00:{s:06.3f};{intervalo};{tela}" for s, intervalo, tela in linhas)


def vigia(texto, de="10:00:00", ate="10:00:10"):
    """Measure-ScreenWatch sobre as linhas, com a cortina, o fundo, o Playnite e o JR1 permitidos."""
    return json.loads(rodar(f"""
$looks = Read-ScreenLooks @'
{texto}
'@
ConvertTo-Json -Depth 5 (Measure-ScreenWatch $looks @('SunshineHelper', 'backdrop', 'Playnite.FullscreenApp', 'JR1') ([datetime]'2026-01-02 {de}') ([datetime]'2026-01-02 {ate}'))"""))


@unittest.skipUnless(SHELL, "sem PowerShell")
class VigiaDaTela(unittest.TestCase):
    """E23: qual programa aparece na tela, do começo da transmissão até o jogo fechar (tablet_front.ps1)."""

    def test_so_o_que_pode(self):
        m = vigia(olhares((0, 16, "SunshineHelper=100"), (1, 20, "Playnite.FullscreenApp=100"), (2, 16, "JR1=98.5,backdrop=1.5"),
                          (9.5, 16, "Playnite.FullscreenApp=100")))
        self.assertEqual((m["complete"], m["longestGapMs"], m["shown"], m["flashes"]), (True, 20, [], []))

    def test_intruso_soma_as_linhas_seguidas_e_guarda_a_maior_parte(self):
        m = vigia(olhares((0, 16, "SunshineHelper=100"), (2, 16, "steamwebhelper=20,SunshineHelper=80"),
                          (2.5, 16, "steamwebhelper=35,backdrop=65"), (3, 16, "JR1=100"),
                          (6, 16, "steamwebhelper=5,JR1=95"), (6.2, 16, "JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual([(i["program"], i["ms"], i["share"]) for i in m["shown"]], [("steamwebhelper", 1000, 35), ("steamwebhelper", 200, 5)])
        self.assertTrue(m["shown"][0]["at"].startswith("10:00:02"))

    def test_piscada_de_menos_de_50_ms_vai_a_parte(self):
        m = vigia(olhares((0, 16, "JR1=100"), (2, 16, "explorer(taskbar)=4,JR1=96"), (2.04, 16, "JR1=100"),
                          (3, 16, "explorer(taskbar)=4,JR1=96"), (3.05, 16, "JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual([i["ms"] for i in m["flashes"]], [40])
        self.assertEqual([i["ms"] for i in m["shown"]], [50])

    def test_so_conta_dentro_do_periodo(self):
        # Antes de a transmissão começar e depois do fim, a área de trabalho pode aparecer: ninguém vê.
        texto = olhares((0, 16, "explorer(desktop)=100"), (2, 16, "SunshineHelper=100"), (7.9, 16, "JR1=100"), (8, 16, "explorer(desktop)=100"))
        self.assertEqual(vigia(texto, "10:00:02", "10:00:08")["shown"], [])
        self.assertEqual([i["ms"] for i in vigia(texto, "10:00:01.5", "10:00:08.25")["shown"]], [500, 250])

    def test_desenho_por_cima_de_outra_ferramenta_nao_e_janela(self):
        m = vigia(olhares((0, 16, "~osd=100,JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual((m["shown"], m["drawnOver"]), ([], ["osd"]))

    def test_vigia_que_parou_ou_piscou_nao_prova_nada(self):
        cheio = [(s, 16, "JR1=100") for s in range(11)]
        self.assertTrue(vigia(olhares(*cheio))["complete"])
        self.assertFalse(vigia(olhares(*cheio[:6]))["complete"])                                # morreu no meio
        self.assertFalse(vigia(olhares(*cheio[4:]))["complete"])                                # começou tarde
        self.assertFalse(vigia(olhares(*cheio[:5], (5, 900, "JR1=100"), *cheio[6:]))["complete"])  # 0,9 s sem olhar
        self.assertFalse(vigia(olhares(*cheio[:5], (5, 16, "?=100"), *cheio[6:]))["complete"])  # não conseguiu ler a tela
        self.assertFalse(vigia("")["complete"])

    def test_parte_da_tela_que_cada_janela_mostra(self):
        def partes(*janelas):
            pilha = "\n".join(f"$pile.Add((New-Object ShWindow -Property @{{ Name = '{n}'; Left = {l}; Top = {t}; Right = {r}; Bottom = {b}; Covers = ${c} }}))"
                              for n, l, t, r, b, c in janelas)
            return rodar(f". '{TOOLS / 'tablet_front.ps1'}'\n$pile = New-Object 'System.Collections.Generic.List[ShWindow]'\n{pilha}\n"
                         "[ShFront]::Describe($pile, 1000, 500)")
        self.assertEqual(partes(("cortina", 0, 0, 1000, 500, "true"), ("loja", 100, 100, 600, 400, "true")), "cortina=100")
        self.assertEqual(partes(("loja", 0, 0, 500, 500, "true"), ("jogo", 0, 0, 1000, 500, "true"), ("mesa", 0, 0, 1000, 500, "true")), "jogo=50,loja=50")
        # Cortina ainda clareando: aparece, e o que está atrás dela também.
        self.assertEqual(partes(("cortina", 0, 0, 1000, 500, "false"), ("loja", 250, 125, 750, 375, "true"), ("fundo", 0, 0, 1000, 500, "true")),
                         "cortina=100,fundo=75,loja=25")
        self.assertEqual(partes(("fora", -500, 0, 0, 500, "true"), ("borda", 0, 0, 1000, 1, "true"), ("jogo", 0, 0, 1000, 500, "true")), "borda=0.2,jogo=99.8")
        self.assertEqual(partes(("ponto", 0, 0, 20, 20, "true"), ("jogo", 0, 0, 1000, 500, "true")), "jogo=99.9")  # < 0,2%: fora


BLOCO = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_e2e.ps1", [ref]$null, [ref]$null)
$wanted = 'Test-NoWindows', 'Invoke-CurtainRound', 'Invoke-CurtainBlock'
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $wanted -contains $n.Name }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$jrMap = '{"JR1":{"right":3}}' | ConvertFrom-Json; $games = '{"probe-game.exe":"JR1"}' | ConvertFrom-Json
$results = New-Object System.Collections.Generic.List[object]; $Rounds = ROUNDS; $script:n = 0; $script:said = @()
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    $script:current = New-RunCase $Id $Title; $script:n++
    & $Body; $results.Add($script:current)
}
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:current.Checks.Add((New-Check $(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail)) }
function Note([string]$Text) { $script:current.Checks.Add((New-Check 'VER' $Text)) }
function Invoke-Block([scriptblock]$Body) { & $Body }
function Watch-Front([scriptblock]$Body) { & $Body | Out-Null; Read-ScreenLooks (SCREEN) }
function Get-LogMark { 0 }
function Get-LogSince { "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff') [INFO] channel#1001: request answered: op 'session-start', ok True`ncurtain#6301: shown (Connect)`ncurtain#6301: shown (Close)`ncurtain#6302: left: x" }
function Get-LogTime { (Get-Date).AddSeconds(-1) }
function Wait-Until([scriptblock]$Condition) { [bool](& $Condition) }
function Start-Stream { }
function Open-Game { $true }
function Open-Overlay { $script:said += 'overlay' }
function Press([string]$Buttons, [int]$Times = 1, [int]$Hold = 0) { $script:said += $Buttons }
function Get-ForegroundName { 'Playnite.FullscreenApp' }
function Get-Session { $true }
function Stop-Session { $script:said += 'quit' }
function Start-Sleep { }
function Write-Host { }
$coveredUntilStopped = 'curtain'
Invoke-CurtainBlock 'JR1'
ConvertTo-Json -Depth 4 @{ said = $script:said; cases = @($results | ForEach-Object { @{ id = $_.Id; result = (Get-CaseResult $_.Checks) } }) }
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class BlocoDaCortina(unittest.TestCase):
    """E23: o bloco das 10 voltas roda de verdade; só o tablet, o jogo e a tela são falsos."""

    def rodar_bloco(self, voltas, tela):
        linhas = "'" + "'; '".join(["{0};16;" + tela, "{1};16;" + tela]) + "'"
        tela_ps = f"@({linhas.replace('; ', ', ')} -join \"`n\") -f (Get-Date).AddSeconds(-2).ToString('yyyy-MM-dd HH:mm:ss.fff'), (Get-Date).ToString('yyyy-MM-dd HH:mm:ss.fff')"
        return json.loads(rodar(BLOCO.replace("TOOLS", str(TOOLS)).replace("ROUNDS", str(voltas)).replace("SCREEN", tela_ps)))

    def test_dez_voltas_alternando_o_jeito_de_fechar(self):
        d = self.rodar_bloco(10, "JR1=100")
        self.assertEqual([c["id"] for c in d["cases"]], [f"18-JR1-{i:02}" for i in range(1, 11)])
        self.assertEqual({c["result"] for c in d["cases"]}, {"pass"})
        self.assertEqual((d["said"].count("view,y"), d["said"].count("quit")), (5, 10))

    def test_janela_estranha_reprova_e_para_na_terceira_seguida(self):
        d = self.rodar_bloco(10, "JR1=80,steamwebhelper=20")
        self.assertEqual([c["result"] for c in d["cases"]], ["fail"] * 3)


ABRIR = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_e2e.ps1", [ref]$null, [ref]$null)
$wanted = 'Get-LastGameStart', 'Test-LastStart', 'Get-SelectedGame', 'Test-Selected', 'Select-Game', 'Find-Game', 'Open-Game', 'Invoke-FindBlock'
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $wanted -contains $n.Name }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$list = LIST; $jrMap = 'MAP' | ConvertFrom-Json; $stateDir = 'none'
# A list that starts over for each try. $Slow: the presses, from the first to the last, that arrive only $Lag seconds later.
function New-List([int[]]$Logos = @(), [int[]]$Slow = @(0, 0), [double]$Lag = 0, [bool]$Late = $false, [string]$Other = '') {
    $script:logos = $Logos; $script:slow = $Slow; $script:lag = $Lag; $script:late = $Late; $script:other = $Other
    $script:now = [datetime]::Today.AddHours(12); $script:last = $script:now; $script:way = New-Object System.Collections.Queue
    $script:at = 0; $script:log = "STALE`n"; $script:unread = ''; $script:presses = 0; $script:page = 0
    $script:said = @(); $script:checks = @(); $script:ended = 0
}
# Playnite writes one line for each game it selects, unless the game has a logo; $Late: it is read only after the next one.
function Show {
    if ($script:logos -contains $script:at) { return }
    $line = "$($script:now.ToString('dd-MM HH:mm:ss.fff'))|WARN |Probe:Image not found: C:\ExtraMetadata\Games\$($list[$script:at])\Logo.png`n"
    if ($script:late) { $script:log += $script:unread; $script:unread = $line } else { $script:log += $line }
}
function Receive([string]$Button) {
    $to = $script:at + $(switch ($Button) { 'right' { 1 } 'left' { -1 } default { 0 } })
    if ($to -ne $script:at -and $to -ge 0 -and $to -lt $list.Count) { $script:at = $to; Show }
    if ($Button -eq 'a' -and ++$script:page % 2 -eq 0) {   # the first A only opens the game's page
        $game = if ($script:other) { $script:other } else { $list[$script:at] }
        $script:said += $game; $script:log += "x|INFO |GamesEditor:Starting Probe, $game, ActivityId`n"
    }
}
# The clock of the test: presses on their way arrive in order, each at its time.
function Step-Clock([double]$Seconds) {
    $until = $script:now.AddSeconds($Seconds)
    while ($script:way.Count -and $script:way.Peek().At -le $until) { $next = $script:way.Dequeue(); $script:now = $next.At; Receive $next.Button }
    $script:now = $until
}
function Get-Date { $script:now }
function Start-Sleep([double]$Seconds) { Step-Clock $Seconds }
function Wait-Until([scriptblock]$Condition, [int]$Seconds) {
    foreach ($i in 0..($Seconds * 2)) { if (& $Condition) { return $true }; Step-Clock 0.5 }
    return $false
}
function Press([string]$Buttons, [int]$Times = 1) {
    foreach ($i in 1..$Times) {
        $script:presses++
        $lag = if ($script:presses -ge $script:slow[0] -and $script:presses -le $script:slow[1]) { $script:lag } else { 0.05 }
        $at = $script:now.AddSeconds($lag)
        if ($at -lt $script:last) { $at = $script:last }
        $script:last = $at; $script:way.Enqueue(@{ At = $at; Button = $Buttons })
        Step-Clock 0.3
    }
}
function Get-PlayniteLog { $script:log }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:checks += "$Ok $Name" }
function Reset-PlayniteList { $script:at = 0; Show }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) { & $Body }
function Start-Stream { }
function Stop-Session { $script:ended++ }
function Get-LogMark { 0 }
function Get-LogSince { '' }
function Get-ForegroundName { 'probe' }
NEWLIST
try { $ok = ACTION } catch { $ok = $_.Exception.Message }
ConvertTo-Json @{ ok = $ok; opened = @($script:said); checks = $script:checks; ended = $script:ended }
"""


TOQUES = r"""& {
    $count = @{ few = @{ right = 0; none = 0; wrong = 0 }; all = @{ right = 0; none = 0; wrong = 0 } }
    foreach ($lag in 0.7, 1.4, 1.9) { foreach ($logos in @(), @(2), @(4)) { foreach ($first in 1..9) { foreach ($many in 1, 2, 99) {
        New-List -Logos $logos -Slow $first, ($first + $many - 1) -Lag $lag
        try { [void](Open-Game 'JR2' 3 @('probe')) } catch { }   # another game started: counted below
        $what = if (-not $script:said) { 'none' } elseif ($script:said[0] -eq $list[3]) { 'right' } else { 'wrong' }
        $count[$(if ($many -gt 2) { 'all' } else { 'few' })][$what]++
    } } } }
    $count
}"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class JogoCerto(unittest.TestCase):
    """D-E2E-JOGO-ERRADO: o roteiro só abre o jogo que o jr-map.json diz; na dúvida, não abre nada."""

    IDS = [f"{i:08x}-0000-0000-0000-000000000000" for i in range(20)]

    def rodar(self, acao, mapa, antiga="", lista=""):
        linha = f"01-01 00:00:00.000|WARN |Probe:C:\\ExtraMetadata\\Games\\{antiga}\\Logo.png" if antiga else ""
        codigo = ABRIR
        for de, para in (("TOOLS", str(TOOLS)), ("LIST;", "@('" + "','".join(self.IDS) + "');"), ("MAP", json.dumps(mapa)),
                         ("STALE", linha), ("NEWLIST", f"New-List {lista}"), ("ACTION", acao)):
            codigo = codigo.replace(de, para)
        return json.loads(rodar(codigo))

    def abrir(self, posicao, jogo, mapa_com_id=True, **como):
        mapa = {"JR2": {"right": posicao, **({"id": jogo} if mapa_com_id else {})}}
        return self.rodar(f"Open-Game 'JR2' {posicao} @('probe')", mapa, **como)

    def test_na_posicao_do_mapa(self):
        d = self.abrir(3, self.IDS[3])
        self.assertEqual((d["ok"], d["opened"]), (True, [self.IDS[3]]))

    def test_longe_na_lista(self):
        self.assertEqual(self.abrir(15, self.IDS[15])["opened"], [self.IDS[15]])

    def test_primeiro_da_lista(self):
        self.assertEqual(self.abrir(0, self.IDS[0])["opened"], [self.IDS[0]])

    def test_jogo_novo_empurrou_a_lista_procura_adiante(self):
        self.assertEqual(self.abrir(3, self.IDS[5])["opened"], [self.IDS[5]])

    def test_jogo_nao_achado_nao_abre_nada(self):
        d = self.abrir(5, self.IDS[2])
        self.assertEqual((d["ok"], d["opened"]), (False, []))
        self.assertTrue(d["checks"][0].startswith("False"))

    def test_mapa_sem_o_jogo_nao_abre_nada(self):
        self.assertEqual(self.abrir(3, self.IDS[3], mapa_com_id=False)["opened"], [])

    def test_linha_antiga_do_jogo_nao_conta(self):
        """O jogo jogado por último aparece no log antes da busca, e o primeiro da lista, com logo, não aparece."""
        self.assertEqual(self.abrir(3, self.IDS[3], antiga=self.IDS[3], lista="-Logos 0")["opened"], [self.IDS[3]])

    def test_linha_lida_com_atraso_nao_abre_o_vizinho(self):
        self.assertEqual(self.abrir(3, self.IDS[3], lista="-Late $true")["opened"], [])

    def test_vizinhos_com_logo_nao_atrapalham(self):
        self.assertEqual(self.abrir(5, self.IDS[5], lista="-Logos 4, 6")["opened"], [self.IDS[5]])

    def test_toques_atrasados_nunca_abrem_outro_jogo(self):
        """243 situações: toques que chegam até 2 s depois, com e sem vizinho que não aparece no log."""
        d = self.rodar(TOQUES, {"JR2": {"right": 3, "id": self.IDS[3]}})["ok"]
        self.assertEqual(d["few"], {"right": 162, "none": 0, "wrong": 0}, "um ou dois atrasados: sempre acha o certo")
        self.assertEqual(d["all"]["wrong"], 0, "todos atrasados: pode desistir, nunca errar")

    def test_playnite_iniciou_outro_jogo_o_teste_inteiro_para(self):
        d = self.abrir(3, self.IDS[3], lista=f"-Other '{self.IDS[9]}'")
        self.assertEqual(d["ok"], "CANCELLED")
        self.assertTrue(d["checks"][-1].startswith("False"))

    def test_antes_de_tudo_acha_todos_os_jogos_sem_abrir_nenhum(self):
        mapa = {"JR1": {"right": 3, "id": self.IDS[3]}, "JR2": {"right": 9, "id": self.IDS[9]}}
        d = self.rodar("Invoke-FindBlock @('JR1', 'JR2')", mapa)
        self.assertNotEqual(d["ok"], "CANCELLED")
        self.assertEqual((d["opened"], d["ended"]), ([], 1))
        self.assertEqual([x[:4] for x in d["checks"]], ["True", "True"])

    def test_faltou_um_jogo_o_teste_para_antes_de_abrir_qualquer_um(self):
        mapa = {"JR1": {"right": 9, "id": self.IDS[2]}, "JR2": {"right": 9, "id": self.IDS[9]}}
        d = self.rodar("Invoke-FindBlock @('JR1', 'JR2')", mapa)
        self.assertEqual((d["ok"], d["opened"], d["ended"]), ("CANCELLED", [], 1))


# Uma sessão de verdade do tablet_e2e.ps1 (Start-Stream e Stop-Session) com um Playnite falso: na lista, o B troca a fileira
# pela grade; com algo aberto por cima, só fecha. A vista vai para o arquivo dele quando ele fecha. Depois de um jogo, a lista fica
# nele ("game"), e a tela não se parece com a do começo em nenhuma das duas vistas.
VISTA = r"""
$wanted = 'Test-RowView', 'Open-PlayniteList', 'Reset-PlayniteList', 'Restore-ListView', 'Start-Stream', 'Stop-Session', 'Restore-PersonView', 'Compare-ScreenPrint', 'Read-Shared'
foreach ($file in 'tablet_pc_state.ps1', 'tablet_e2e.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/$file", [ref]$null, [ref]$null)
    $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $wanted -contains $n.Name }, $true) |
        ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
}
$stateDir = 'PASTA'; $listSettings = 'PASTA/fullscreenConfig.json'; $DesktopFirst = $false; $script:seen = @()
$jrMap = '{"listReset":{"press":["ls","a"]}}' | ConvertFrom-Json
function Save-Playnite { [IO.File]::WriteAllText($listSettings, "{`"HorizontalLayout`":$("$script:row".ToLower())}") }
function Get-ScreenPrint { , [int[]](@($(if ($script:row) { 10 } else { 200 }) + $(if ($script:game) { 50 } else { 0 })) * 40) }
function Press([string]$Buttons, [int]$Times = 1) {
    foreach ($i in 1..$Times) { if ($Buttons -eq 'b') { if ($script:above) { $script:above = $false } else { $script:row = -not $script:row } } }
}
function Invoke-Stream { $script:above = $false; $script:game = $false; $script:streams++ }
function Invoke-Cleanup { Save-Playnite }
function Get-Process { }
function Invoke-Quit { Save-Playnite }
function Get-LogMark { 0 }
function Get-LogSince { "op 'session-start', ok True backdrop: shown curtain#1: left backdrop: taken down" }
function Wait-Until([scriptblock]$Condition) { [bool](& $Condition) }
function Get-Session { $true }
function Test-StreamShown { $true }
function Get-ForegroundName { 'Playnite.FullscreenApp' }
foreach ($name in 'Check', 'Note', 'Start-Sleep', 'Test-Applied', 'Test-Restored') { Set-Item "function:$name" { } }
$script:row = $VIEW; Save-Playnite; $personRow = $script:row
foreach ($state in STATES) {
    Start-Stream; $script:seen += $script:row
    $script:above = $state -eq 'above'; $script:game = $state -eq 'game'; Stop-Session 'here'; $script:seen += $script:row
}
$before = $script:streams; Restore-PersonView
ConvertTo-Json @{ seen = $script:seen; end = Test-RowView; extra = $script:streams - $before }
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class VistaDaLista(unittest.TestCase):
    """D-E2E-VISTA-GRADE: "direita N vezes" só vale na fileira; na grade, não passa do fim da linha."""

    def sessoes(self, fileira, *estados):
        with tempfile.TemporaryDirectory() as pasta:
            codigo = VISTA
            for de, para in (("TOOLS", str(TOOLS)), ("PASTA", pasta), ("VIEW", str(fileira).lower()),
                             ("STATES", "@('" + "', '".join(estados) + "')")):
                codigo = codigo.replace(de, para)
            d = json.loads(rodar(codigo))
        self.assertEqual(d["seen"][::2], [True] * len(estados), "ao procurar um jogo, sempre a fileira")
        self.assertEqual(d["end"], fileira, "no fim do teste, a vista da pessoa")
        return d["seen"][1::2], d["extra"]   # a vista ao encerrar cada uma; transmissões a mais para devolvê-la

    def test_sessao_sem_jogo_nao_troca_a_vista(self):
        self.assertEqual(self.sessoes(True, "list", "list", "list"), ([True] * 3, 0))

    def test_com_algo_aberto_por_cima_da_lista_tambem_nao(self):
        self.assertEqual(self.sessoes(True, "above", "list", "above"), ([True] * 3, 0))

    def test_quem_usa_a_grade_a_tem_de_volta(self):
        self.assertEqual(self.sessoes(False, "list", "above", "list"), ([False] * 3, 0))

    def test_depois_de_um_jogo_a_tela_nao_diz_a_vista_e_uma_transmissao_curta_a_devolve(self):
        for fileira in True, False:
            self.assertEqual(self.sessoes(fileira, "list", "game")[1], 1)


@unittest.skipUnless(SHELL, "sem PowerShell")
class FotoDaFalha(unittest.TestCase):
    def test_foto_tirada_durante_a_vigia_da_tela_vai_para_o_arquivo_dela(self):
        """Watch-Front e Watch-Screen têm a própria variável $out: a foto era gravada por cima do arquivo da vigia, e sumia."""
        codigo = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_adb.ps1", [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Get-ShotPath' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
function Watch-Probe { $out = 'screen.csv'; Get-ShotPath 'pc' }
$script:Out = 'fail.png'; Watch-Probe
"""
        self.assertEqual(rodar(codigo.replace("TOOLS", str(TOOLS))), "fail.png")


@unittest.skipUnless(SHELL, "sem PowerShell")
class LinhasDosAtalhos(unittest.TestCase):
    """D-E2E-ATALHO-LINHA: a linha apertada na aba Atalhos é a da ordem de fábrica do app."""

    def test_as_linhas_do_caso_10b_sao_as_do_app(self):
        app = (TOOLS.parent / "src/SunshineHelper.Domain/Settings/ShortcutsSettings.cs").read_text(encoding="utf-8-sig")
        ordem = re.findall(r'new KeyShortcut \{ Id = "(\w+)"', app)
        d = json.loads(rodar(ATALHOS.replace("TOOLS", str(TOOLS))))
        self.assertEqual(d, [ordem.index("desktop"), ordem.index("switchWindow")])


# Test-Shortcuts de verdade, com o RTSS aberto: quantos "para baixo" antes de cada A.
ATALHOS = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_e2e.ps1", [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -match 'Shortcut' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$script:down = 0; $script:rows = @()
function Get-Process { 'RTSS' }
function Open-Tab { $script:down = 0 }
function Press([string]$Buttons, [int]$Times = 1) { if ($Buttons -eq 'down') { $script:down += $Times } else { $script:rows += $script:down } }
function Wait-Until { $true }
function Check { }
function Get-LogMark { 0 }
function Get-ForegroundName { 'probe' }
function Start-Sleep { }
Test-Shortcuts
ConvertTo-Json $script:rows
"""


FLUIDEZ = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_e2e.ps1", [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'Get-SlideRates', 'Test-OverlayUncapped' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$rates = @(RATES); $script:at = 0; $script:log = ''; $script:fps = 'START'; $script:checks = @(); $script:back = $false
function Write-Slide([string]$Way) {
    if ($script:at -lt $rates.Count) {
        $script:log += "2026-01-02 10:00:00.000 [INFO] overlay#2006: slide ${Way}: 49 frames in 589 ms ($($rates[$script:at]) per second), longest gap 27 ms; asked for 180 per second`n"
        $script:at++
    }
}
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-Asked { @{ Fps = $script:fps } }
function Test-Change([hashtable]$Want) { $script:fps = $Want.Fps }
function Open-Tab([int]$Index) { }
function Close-Tab { }
function Open-Overlay { Write-Slide 'in' }
function Close-Overlay { Write-Slide 'out' }
function Press([string]$Buttons) { if ($Buttons -eq 'y') { $script:back = $true } }
function Start-Sleep { }
function Wait-Until([scriptblock]$Condition, [int]$Seconds) { & $Condition }
function Check([string]$Name, [bool]$Ok, [string]$Detail) { $script:checks += $Ok }
Test-OverlayUncapped
"$($script:checks -join ' ') back=$($script:back)"
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class OverlaySemFreio(unittest.TestCase):
    """FL1: com o limite do jogo em 60, o overlay anima acima de 100 quadros por segundo."""
    def julgar(self, quadros, comeco="90"):
        return rodar(FLUIDEZ.replace("TOOLS", str(TOOLS)).replace("RATES", ", ".join(map(str, quadros))).replace("START", comeco))

    def test_solto_passa_mesmo_com_um_tranco_do_playnite(self):
        self.assertEqual(self.julgar([158, 160, 40, 171, 150, 162, 139, 155, 160, 149]), "True True True back=True")

    def test_preso_pelo_rtss_reprova(self):
        self.assertEqual(self.julgar([60, 62, 61, 65, 60, 59, 62, 60, 61, 64], "60"), "True True False back=True")

    def test_sem_medida_no_log_reprova(self):
        self.assertEqual(self.julgar([]), "True False False back=True")
        self.assertEqual(self.julgar([160]), "True False True back=True")


@unittest.skipUnless(SHELL, "sem PowerShell")
class Roteiro(unittest.TestCase):
    def test_os_arquivos_do_teste_no_tablet_nao_tem_erro_de_sintaxe(self):
        for nome in ("tablet_e2e.ps1", "tablet_adb.ps1", "tablet_pc_state.ps1", "tablet_results.ps1", "tablet_front.ps1"):
            self.assertEqual(rodar(f"$e = $null; [void][Management.Automation.Language.Parser]::ParseFile('{TOOLS / nome}', "
                                   "[ref]$null, [ref]$e); $e | ForEach-Object Message"), "", nome)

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


# Tudo de tablet_e2e.ps1 entre "Report" e "Playnite", com o que fala com o aparelho trocado por falsos.
FALSO = r"""
foreach ($file in 'tablet_adb.ps1', 'tablet_e2e.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/$file", [ref]$null, [ref]$null)
    $wanted = 'Hide-Private', 'Get-HiddenNames', 'Write-Hidden', 'Check', 'Note', 'Keep-Shot', 'Test-Case', 'Complete-Case', 'Get-ScriptBuild', 'Save-Report', 'Test-LastStart'
    $functions = $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $wanted -contains $n.Name }, $true)
    $functions | ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
    $rules = $tree.Find({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$script:redactRules' }, $true)
    if ($rules) { . ([scriptblock]::Create($rules.Extent.Text)) }
}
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
