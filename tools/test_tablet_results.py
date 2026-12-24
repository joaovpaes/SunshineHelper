# -*- coding: utf-8 -*-
"""Testes do pacote por execução do teste no tablet (ROADMAP EV1, EV2): tools/tablet_results.ps1, o logcat por caso e o
summary.md com a diferença contra a execução anterior."""
import json, pathlib, tempfile, unittest

from tablet_ps import SHELL, rodar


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


if __name__ == "__main__":
    unittest.main()
