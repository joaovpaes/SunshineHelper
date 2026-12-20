# -*- coding: utf-8 -*-
"""Testes do ABERTOS.md gerado do problemas.log (ROADMAP DOC2)."""
import unittest

import gerar_abertos as ga

LOG = """# data | ID | aberto/resolvido/descartado | tentativas | resumo | evidência
2026-01-01 | D-A | aberto | 1 | primeiro resumo | run 1
2026-01-02 | D-B | aberto | 1 | some depois | run 2
2026-01-03 | D-A | aberto | 2 | resumo novo | run 3
2026-01-04 | D-B | resolvido | 1 | corrigido | PR 4
2026-01-05 | D-C | descartado | 1 | nao repetiu | -
2026-01-06 | D-D | aberto | 1 | abriu | -
2026-01-07 | D-D | resolvido | 1 | fechou | -
2026-01-08 | D-D | aberto | 2 | voltou | app.log
"""


class Abertos(unittest.TestCase):
    def test_vale_a_ultima_linha_de_cada_id(self):
        self.assertEqual([i[0] for i in ga.abertos(LOG)], ["D-A", "D-D"])
        self.assertEqual(ga.abertos(LOG)[0], ("D-A", "2026-01-01", "2026-01-03", 2, "resumo novo", "run 3"))

    def test_reaberto_conta_desde_a_reabertura(self):
        self.assertEqual(ga.abertos(LOG)[1][1:4], ("2026-01-08", "2026-01-08", 1))

    def test_linha_sem_evidencia(self):
        self.assertEqual(ga.abertos("2026-01-01 | D-X | aberto | 1 | so resumo")[0][5], "-")

    def test_texto_traz_o_total_e_corta_o_resumo_longo(self):
        t = ga.texto("2026-01-01 | D-X | aberto | 1 | " + "a" * 500 + " | run 1\n")
        self.assertIn("**Em aberto: 1**", t)
        self.assertIn("…", t)
        self.assertNotIn("a" * 300, t)

    def test_sem_aberto(self):
        self.assertIn("**Em aberto: 0**", ga.texto("# cabecalho\n"))


if __name__ == "__main__":
    unittest.main()
