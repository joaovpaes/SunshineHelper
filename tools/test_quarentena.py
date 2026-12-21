# -*- coding: utf-8 -*-
"""Testes da quarentena de teste instável (ROADMAP CI1)."""
import contextlib, io, os, tempfile, unittest
from unittest import mock

import quarentena as q

MARCA = '    [Trait("Category", "Quarantine")]\n'
ID = '    [Trait("Problem", "CI-X-INSTAVEL")]\n'


def codigo(atributos, linha="    public void Falha_as_vezes()"):
    return f"namespace A.B;\n\npublic sealed class CTests : Base\n{{\n    [Fact]\n{atributos}{linha}\n    {{\n    }}\n}}\n"


def trx(*casos):
    itens = "".join(f'<UnitTestResult testName="{nome}" outcome="{saida}" />' for nome, saida in casos)
    return ('<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
            f"<Results>{itens}</Results></TestRun>")


TESTE = q.Teste("A.B.CTests.Falha_as_vezes", "CI-X-INSTAVEL", "tests/P.Tests")


class Marcacao(unittest.TestCase):
    def test_acha_o_teste_marcado(self):
        self.assertEqual(q.ler_testes(codigo(MARCA + ID), "tests/P.Tests"), ([TESTE], []))

    def test_metodo_assincrono_tambem(self):
        testes, _ = q.ler_testes(codigo(MARCA + ID, "    public async Task Falha_as_vezes()"), "tests/P.Tests")
        self.assertEqual(testes, [TESTE])

    def test_sem_marca_nao_conta(self):
        self.assertEqual(q.ler_testes(codigo(""), "p"), ([], []))

    def test_marca_sem_problema_falha(self):
        testes, erros = q.ler_testes(codigo(MARCA), "p")
        self.assertEqual((testes, len(erros)), ([], 1))

    def test_marca_na_classe_falha(self):
        testes, erros = q.ler_testes(f"namespace A;\n{MARCA}{ID}public sealed class CTests(Fixture f)\n{{\n}}\n", "p")
        self.assertEqual((testes, len(erros)), ([], 1))


class Conferencia(unittest.TestCase):
    def test_problema_em_aberto_passa_e_fechado_falha(self):
        self.assertEqual(q.conferir([TESTE], {"CI-X-INSTAVEL"}), [])
        self.assertEqual(len(q.conferir([TESTE], set())), 1)

    def test_teste_de_tela_do_flaui_nao_tem_suporte(self):
        teste = TESTE._replace(projeto="tests/SunshineHelper.UiTests")
        self.assertEqual(len(q.conferir([teste], {"CI-X-INSTAVEL"})), 1)


class Resultados(unittest.TestCase):
    def test_um_caso_vermelho_reprova_o_teste(self):
        self.assertEqual(q.ler_trx(trx(("A.T(x: 1)", "Failed"), ("A.T(x: 2)", "Passed"))), {"A.T": False})

    def test_pulado_nao_conta(self):
        self.assertEqual(q.ler_trx(trx(("A.T", "NotExecuted"))), {})

    def resumo(self, *casos):
        with tempfile.TemporaryDirectory() as pasta, mock.patch.dict(os.environ, {"GITHUB_STEP_SUMMARY": ""}):
            if casos:
                with open(os.path.join(pasta, "a.trx"), "w", encoding="utf-8") as f:
                    f.write(trx(*casos))
            saida = io.StringIO()
            with contextlib.redirect_stdout(saida):
                return q.resumo([TESTE], pasta), saida.getvalue()

    def test_falha_avisa_sem_bloquear(self):
        codigo_, saida = self.resumo((TESTE.nome, "Failed"))
        self.assertEqual(codigo_, 0)
        self.assertIn("::warning::", saida)

    def test_verde_nao_avisa(self):
        codigo_, saida = self.resumo((TESTE.nome, "Passed"))
        self.assertEqual(codigo_, 0)
        self.assertNotIn("::", saida)

    def test_sem_resultado_reprova(self):
        self.assertEqual(self.resumo()[0], 1)


class Contagem(unittest.TestCase):
    def test_para_na_primeira_falha_e_ignora_execucao_sem_o_teste(self):
        execucoes = [{"T": True}, {}, {"T": True}, {"T": False}, {"T": True}]
        self.assertEqual(q.verdes_seguidos("T", execucoes), 2)

    def test_falha_recente_zera(self):
        self.assertEqual(q.verdes_seguidos("T", [{"T": False}, {"T": True}]), 0)

    def test_so_a_main_deste_repositorio_da_mais_nova_a_mais_velha(self):
        def artefato(id_, ramo="main", repo=1, vencido=False):
            return {"id": id_, "created_at": f"2026-01-0{id_}", "expired": vencido,
                    "workflow_run": {"head_branch": ramo, "head_repository_id": repo, "repository_id": 1}}
        lista = [artefato(1), artefato(2, ramo="feat/x"), artefato(3, repo=9), artefato(4, vencido=True), artefato(5)]
        self.assertEqual([a["id"] for a in q.da_main(lista)], [5, 1])

    def contar(self, execucoes):
        saida = io.StringIO()
        with mock.patch.object(q, "baixar_execucoes", lambda: iter(execucoes)), contextlib.redirect_stdout(saida):
            q.contar([TESTE])
        return saida.getvalue()

    def test_sai_com_20_e_nao_com_19(self):
        self.assertNotIn("pode sair", self.contar([{TESTE.nome: True}] * 19))
        self.assertIn("pode sair", self.contar([{TESTE.nome: True}] * 20))


if __name__ == "__main__":
    unittest.main()
