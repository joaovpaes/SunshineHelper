import json, os, tempfile, unittest

import comparar_benchmarks as cb


def escrever(pasta, medidas):
    benchmarks = [{"Method": n, "Statistics": {"Mean": ns}, "Memory": {"BytesAllocatedPerOperation": b}}
                  for n, (ns, b) in medidas.items()]
    with open(os.path.join(pasta, "x-report-full-compressed.json"), "w", encoding="utf-8") as f:
        json.dump({"Benchmarks": benchmarks}, f)


class CompararBenchmarks(unittest.TestCase):
    def test_piora_acima_de_10_por_cento_avisa(self):
        _, avisos = cb.comparar({"A": {"ns": 111, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}})
        self.assertEqual(1, len(avisos))

    def test_piora_de_ate_10_por_cento_nao_avisa(self):
        _, avisos = cb.comparar({"A": {"ns": 110, "bytes": 0}}, {"A": {"ns": 100, "bytes": 0}})
        self.assertEqual([], avisos)

    def test_alocacao_nova_avisa(self):
        _, avisos = cb.comparar({"A": {"ns": 100, "bytes": 24}}, {"A": {"ns": 100, "bytes": 0}})
        self.assertEqual(1, len(avisos))

    def test_medida_sem_base_nao_avisa(self):
        linhas, avisos = cb.comparar({"A": {"ns": 5, "bytes": 0}}, {})
        self.assertEqual([], avisos)
        self.assertIn("sem base", linhas[0])

    def test_gravar_e_comparar_pelo_arquivo(self):
        with tempfile.TemporaryDirectory() as d:
            escrever(d, {"A": (100.0, 0)})
            base = os.path.join(d, "base.json")
            self.assertEqual(0, cb.main([d, "--base", base, "--gravar"]))
            self.assertEqual({"A": {"ns": 100.0, "bytes": 0}}, json.load(open(base, encoding="utf-8")))
            self.assertEqual(0, cb.main([d, "--base", base]))

    def test_pasta_vazia_devolve_2(self):
        with tempfile.TemporaryDirectory() as d:
            self.assertEqual(2, cb.main([d]))


if __name__ == "__main__":
    unittest.main()
