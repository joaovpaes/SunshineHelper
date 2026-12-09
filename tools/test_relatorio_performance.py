import datetime, json, os, tempfile, unittest

import relatorio_performance as rp
from test_comparar_benchmarks import escrever

HOJE = datetime.date(2026, 12, 11)


class RelatorioPerformance(unittest.TestCase):
    def test_dentro_do_orcamento(self):
        v, texto = rp.montar({"A": {"ns": 105, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}}, {}, HOJE)
        self.assertEqual("dentro", v["status"])
        self.assertIn("dentro do orçamento", texto)

    def test_piora_deixa_fora(self):
        v, texto = rp.montar({"A": {"ns": 120, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}}, {}, HOJE)
        self.assertEqual("fora", v["status"])
        self.assertEqual(1, len(v["avisos"]))
        self.assertIn("FORA do orçamento", texto)

    def test_tendencia_contra_a_semana_anterior(self):
        _, texto = rp.montar({"A": {"ns": 110, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}}, HOJE)
        self.assertIn("+10%", texto)

    def test_sem_base_nem_anterior_nao_reprova(self):
        v, texto = rp.montar({"A": {"ns": 5, "bytes": 0}}, {}, {}, HOJE)
        self.assertEqual("dentro", v["status"])
        self.assertIn("Sem linha de base", texto)
        self.assertIn("Sem semana anterior", texto)

    def test_principal_grava_o_json_e_ler_devolve_1_se_fora(self):
        with tempfile.TemporaryDirectory() as d:
            escrever(d, {"A": (200.0, 0)})
            base, saida = os.path.join(d, "base.json"), os.path.join(d, "perf.json")
            json.dump({"A": {"ns": 100.0, "bytes": 0}}, open(base, "w", encoding="utf-8"))
            self.assertEqual(0, rp.main([d, "--base", base, "--saida", saida]))
            self.assertEqual("fora", json.load(open(saida, encoding="utf-8"))["status"])
            self.assertEqual(1, rp.main(["--ler", saida]))

    def test_ler_arquivo_ilegivel_devolve_2(self):
        self.assertEqual(2, rp.main(["--ler", os.path.join(tempfile.gettempdir(), "nao-existe-pf5.json")]))

    def test_pasta_vazia_devolve_2(self):
        with tempfile.TemporaryDirectory() as d:
            self.assertEqual(2, rp.main([d, "--saida", os.path.join(d, "p.json")]))


if __name__ == "__main__":
    unittest.main()
