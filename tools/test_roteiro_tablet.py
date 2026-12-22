"""Testes do roteiro manual na tela do tablet (tools/roteiro_tablet.py). Sem tablet: o adb nunca roda aqui."""
import datetime
import json
import os
import sys
import tempfile
import threading
import unittest
import urllib.error
import urllib.request

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import roteiro_tablet as rt  # noqa: E402

COM_VOLTAS = """# Prova <de> teste

- ID ou PR: E0
- Situação: pendente
- Voltas: JR1, JR2 x 2 (passos 1 a 2)
- O que pode falhar: a barra | outra janela

Introdução.

**Antes:** app aberto,
controle ligado.

1. [ ] **Dado** o app, **quando** abrir,
   **então** abre. No log: `curtain#6301: shown (Connect)`.
2. [ ] Fechar o jogo.
3. [ ] **Uma vez só:** pausar.

**Falhou:** anote.
"""
SEM_VOLTAS = "# Curto\n\n- ID ou PR: X\n\n1. [ ] Um.\n2. [x] Dois.\n"


class Leitura(unittest.TestCase):
    def test_le_titulo_passos_e_voltas(self):
        r = rt.ler_roteiro(COM_VOLTAS)
        self.assertEqual(r["titulo"], "Prova <de> teste")
        self.assertEqual([p["n"] for p in r["passos"]], [1, 2, 3])
        self.assertEqual(r["passos"][0]["html"], "<b>Dado</b> o app, <b>quando</b> abrir, <b>então</b> abre.")
        self.assertEqual(r["motivos"], ["a barra", "outra janela"])
        self.assertEqual([(i["bloco"], i["volta"], i["passos"]) for i in r["itens"]],
                         [("JR1", 1, [1, 2]), ("JR1", 2, [1, 2]), ("JR2", 1, [1, 2]), ("JR2", 2, [1, 2]), ("Uma vez só", 1, [3])])

    def test_antes_e_notas_sem_o_cabecalho(self):
        r = rt.ler_roteiro(COM_VOLTAS)
        self.assertEqual(r["antes"], ["Introdução.", "<b>Antes:</b> app aberto, controle ligado."])
        self.assertEqual(r["depois"], ["<b>Falhou:</b> anote."])

    def test_sem_voltas_cada_passo_e_um_item(self):
        r = rt.ler_roteiro(SEM_VOLTAS)
        self.assertEqual([(i["bloco"], i["passos"]) for i in r["itens"]], [("Passo 1", [1]), ("Passo 2", [2])])
        self.assertTrue(r["motivos"])

    def test_html_do_roteiro_nao_passa(self):
        self.assertEqual(rt.html_de("a <script> & `x<y` **b**"), "a &lt;script&gt; &amp; <code>x&lt;y</code> <b>b</b>")

    def test_roteiro_sem_passo_e_recusado(self):
        with self.assertRaises(ValueError):
            rt.ler_roteiro("# Nada\n\ntexto\n")

    def test_voltas_mal_escritas_sao_recusadas(self):
        with self.assertRaises(ValueError):
            rt.ler_roteiro(COM_VOLTAS.replace("x 2 (passos 1 a 2)", "duas vezes"))


class Andamento(unittest.TestCase):
    def setUp(self):
        self.r = rt.ler_roteiro(COM_VOLTAS)
        self.e = rt.estado_novo(self.r)

    def aplicar(self, segundos=120, **acao):
        self.agora = getattr(self, "agora", datetime.datetime(2026, 12, 22, 18)) + datetime.timedelta(seconds=segundos)
        return rt.aplicar(self.r, self.e, acao, str(self.agora))

    def test_deu_certo_vai_para_a_proxima_volta(self):
        self.assertTrue(self.aplicar(acao="ok", item=0))
        self.assertEqual(rt.atual(self.r, self.e), 1)

    def test_toque_dobrado_conta_uma_vez(self):
        self.aplicar(acao="ok", item=0)
        self.assertFalse(self.aplicar(acao="ok", item=0))
        self.assertEqual(len(self.e["eventos"]), 1)

    def test_escolher_outro_jogo_e_voltar_sozinho_ao_que_falta(self):
        self.aplicar(acao="bloco", bloco="JR2")
        self.assertEqual(rt.atual(self.r, self.e), 2)
        self.aplicar(acao="ok", item=2)
        self.aplicar(acao="ok", item=3)
        self.assertEqual(rt.atual(self.r, self.e), 0)

    def test_desfazer_devolve_a_volta(self):
        self.aplicar(acao="falha", item=0, passo=2, motivo="a barra")
        self.aplicar(acao="desfazer")
        self.assertEqual((rt.atual(self.r, self.e), self.e["eventos"]), (0, []))

    def test_falha_sem_passo_ou_com_motivo_estranho_e_recusada(self):
        self.assertFalse(self.aplicar(acao="falha", item=0, passo=3, motivo="a barra"))
        self.assertFalse(self.aplicar(acao="falha", item=0, passo=1, motivo="inventado"))
        self.assertFalse(self.aplicar(acao="qualquer"))

    def test_tudo_feito_nao_tem_atual(self):
        for i in range(5):
            self.aplicar(acao="ok", item=i)
        self.assertIsNone(rt.atual(self.r, self.e))

    def test_resultado_em_uma_linha(self):
        self.aplicar(acao="ok", item=0)
        self.aplicar(acao="falha", item=1, passo=2, motivo="a barra")
        self.assertEqual(rt.resultado(self.r, self.e),
                         "JR1: 1 ok, 1 falhou (volta 2, passo 2: a barra); JR2: não feito; Uma vez só: não feito")

    def test_voltas_marcadas_em_sequencia_sao_avisadas(self):
        """O João pode tocar só para avançar: 41 marcas em 27 s (2026-12-22) não são 40 voltas."""
        for i in range(5):
            self.aplicar(acao="ok", item=i, segundos=1)
        self.assertIn("ATENÇÃO: 3 voltas marcadas em menos de 20 s", rt.relato(self.r, self.e))
        self.assertNotIn("ATENÇÃO", rt.resultado(self.r, self.e), "a página do tablet não mostra o aviso")

    def test_voltas_no_tempo_certo_nao_geram_aviso(self):
        for i in range(5):
            self.aplicar(acao="ok", item=i)
        self.assertEqual(rt.relato(self.r, self.e), rt.resultado(self.r, self.e))


class Nomes(unittest.TestCase):
    def test_nome_do_jogo_e_na_falta_dele_o_do_programa(self):
        mapa = {"jogos": {"um.exe": "JR1", "dois.EXE": "JR2", "outro": "JR2"}, "nomes": {"JR1": "Jogo Um"}}
        self.assertEqual(rt.nomes_de(mapa), {"JR1": "Jogo Um", "JR2": "dois"})
        self.assertEqual(rt.nomes_de({}), {})


class Guardado(unittest.TestCase):
    def test_continua_de_onde_parou_e_recomeca_se_o_roteiro_mudou(self):
        with tempfile.TemporaryDirectory() as pasta:
            arquivo = os.path.join(pasta, "x.json")
            r = rt.ler_roteiro(COM_VOLTAS)
            e = rt.carregar(arquivo, r)
            rt.aplicar(r, e, {"acao": "ok", "item": 0}, "agora")
            rt.guardar(arquivo, e)
            self.assertEqual(len(rt.carregar(arquivo, r)["eventos"]), 1)
            outro = rt.ler_roteiro(COM_VOLTAS.replace("Fechar o jogo", "Sair do jogo"))
            self.assertEqual(rt.carregar(arquivo, outro)["eventos"], [])
            self.assertTrue(os.path.exists(arquivo + ".anterior"))


class Vigia(unittest.TestCase):
    """O que fazer para o roteiro continuar em tela cheia no tablet."""

    def test_decisoes(self):
        casos = [
            ("na tela e cheia", dict(sem_sinal=2, visivel=True, cheia=True, desde_abrir=99), None),
            ("saiu da tela cheia", dict(sem_sinal=2, visivel=True, cheia=False, desde_abrir=99), "tocar"),
            ("outro app na frente", dict(sem_sinal=2, visivel=False, cheia=False, desde_abrir=99), "abrir"),
            ("a página sumiu", dict(sem_sinal=30, visivel=True, cheia=True, desde_abrir=99), "abrir"),
            ("acabou de abrir: espera carregar", dict(sem_sinal=30, visivel=False, cheia=False, desde_abrir=3), None),
        ]
        for nome, dados, esperado in casos:
            with self.subTest(nome):
                self.assertEqual(rt.o_que_fazer(**dados), esperado)


class Servidor(unittest.TestCase):
    def setUp(self):
        self.pasta = tempfile.TemporaryDirectory()
        self.addCleanup(self.pasta.cleanup)
        self.s = rt.Sessao(rt.ler_roteiro(COM_VOLTAS), os.path.join(self.pasta.name, "x.json"), {"JR1": "jogo"})
        self.http = rt.criar_servidor(self.s)
        threading.Thread(target=self.http.serve_forever, daemon=True).start()
        self.addCleanup(self.http.server_close)
        self.addCleanup(self.http.shutdown)
        self.base = f"http://127.0.0.1:{self.http.server_address[1]}/{self.s.segredo}/"

    def pedir(self, caminho, corpo=None):
        dados = None if corpo is None else json.dumps(corpo).encode()
        with urllib.request.urlopen(self.base + caminho, dados, timeout=5) as r:
            return r.read().decode()

    def test_pagina_com_os_estilos_do_design_system(self):
        self.assertIn("tokens.css", self.pedir(""))
        self.assertIn("--color-accent", self.pedir("tokens.css"))

    def test_acao_guarda_no_pc_e_devolve_o_andamento(self):
        d = json.loads(self.pedir("acao", {"acao": "ok", "item": 0}))
        self.assertEqual((d["atual"], d["nomes"]["JR1"]), (1, "jogo"))
        with open(self.s.arquivo, encoding="utf-8") as f:
            self.assertEqual(len(json.load(f)["eventos"]), 1)

    def test_terminar_encerra_a_sessao(self):
        self.pedir("acao", {"acao": "terminar"})
        self.assertTrue(self.s.fim.is_set())

    def test_sem_o_segredo_nao_responde(self):
        with self.assertRaises(urllib.error.HTTPError) as e:
            urllib.request.urlopen(self.base.replace(self.s.segredo, "outro"), timeout=5)
        self.assertEqual(e.exception.code, 404)
        e.exception.close()

    def test_so_escuta_no_proprio_pc(self):
        self.assertEqual(self.http.server_address[0], "127.0.0.1")


class RoteirosDoRepositorio(unittest.TestCase):
    def test_todo_roteiro_pendente_abre_no_tablet(self):
        pasta = os.path.join(rt.RAIZ, "docs", "testes")
        for nome in sorted(os.listdir(pasta)):
            with open(os.path.join(pasta, nome), encoding="utf-8") as f:
                texto = f.read()
            if "- Situação: pendente" in texto:
                with self.subTest(nome):
                    self.assertTrue(rt.ler_roteiro(texto)["itens"])


if __name__ == "__main__":
    unittest.main()
