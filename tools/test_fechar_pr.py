#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Testes do fechar_pr.py (medição de cota por PR): python -m unittest discover -s tools -p "test_fechar_*.py"."""
import contextlib, io, os, tempfile, unittest

import fechar_pr as fp

ROADMAP = "| ID | Título | Status |\n|---|---|---|\n| X1 | teste | a fazer |\n"


class FecharPrTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        d = self.tmp.name
        self.antigo = {k: getattr(fp, k) for k in ("IDEIAS", "IDEIAS_FEITAS", "ROADMAP", "ESTADO", "DIARIO", "COTA", "PENDENTE", "HOJE", "metricas", "hora")}
        fp.ROADMAP, fp.ESTADO = os.path.join(d, "ROADMAP.md"), os.path.join(d, "ESTADO.md")
        fp.DIARIO, fp.COTA, fp.PENDENTE = (os.path.join(d, "diario.log"), os.path.join(d, "cota.log"),
                                           os.path.join(d, ".cota-pendente.json"))
        fp.IDEIAS, fp.IDEIAS_FEITAS = os.path.join(d, "ideias.log"), os.path.join(d, "ideias-feitas.log")
        fp.HOJE, fp.hora, fp.metricas = "2026-12-08", (lambda: "10:30"), (lambda pr: ("12", "0", "nao"))
        with open(fp.ROADMAP, "w", encoding="utf-8") as f:
            f.write(ROADMAP)
        with open(fp.ESTADO, "w", encoding="utf-8") as f:
            f.write("- Ciclo: C1 em fase de teste\n")

    def tearDown(self):
        for k, v in self.antigo.items():
            setattr(fp, k, v)
        self.tmp.cleanup()

    def roda(self, *args):
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf):
            rc = fp.main(list(args))
        self.assertEqual(rc, 0)
        saida = buf.getvalue().strip().splitlines()
        self.assertLessEqual(len(saida), 3)
        return saida

    def linhas(self, caminho):
        with open(caminho, encoding="utf-8") as f:
            return f.read().splitlines()

    def inicio(self, semana="60", janela="6", id_="X1"):
        self.roda("inicio", id_, "--modelo", "sonnet", "--esforco", "medio", "--tipo", "codigo", "--semana", semana, "--janela", janela)

    def test_start_plus_end_writes_the_full_line_and_clears_the_pending(self):
        self.inicio()
        self.assertTrue(os.path.exists(fp.PENDENTE))
        self.roda("X1", "feito", "--pr", "336", "--semana", "61", "--janela", "14", "--obs", "ok")
        cab, linha = self.linhas(fp.COTA)
        self.assertTrue(cab.startswith("# data | hora | ciclo | ID | PR | modelo"))
        self.assertEqual(linha, "2026-12-08 | 10:30 | C1 | X1 | #336 | sonnet | medio | codigo | 60 | 61 | 6 | 14 | nao | 8 | ok")
        self.assertFalse(os.path.exists(fp.PENDENTE))

    def test_window_reset_uses_the_wrapped_cost(self):
        self.inicio(janela="90")
        self.roda("X1", "feito", "--pr", "7", "--semana", "62", "--janela", "15", "--reinicio", "sim")
        c = self.linhas(fp.COTA)[1].split(" | ")
        self.assertEqual((c[12], c[13]), ("sim", "25"))

    def test_lower_window_without_the_reset_flag_is_not_invented(self):
        self.inicio(janela="90")
        saida = self.roda("X1", "feito", "--semana", "62", "--janela", "15")
        self.assertEqual(self.linhas(fp.COTA)[1].split(" | ")[13], "?")
        self.assertIn("--reinicio sim", saida[-1])

    def test_end_without_start_writes_question_marks_and_warns(self):
        saida = self.roda("X1", "feito", "--pr", "9", "--semana", "61", "--janela", "14")
        c = self.linhas(fp.COTA)[1].split(" | ")
        self.assertEqual(c[5:14], ["?", "?", "?", "?", "61", "?", "14", "nao", "?"])
        self.assertIn("sem início pendente", saida[-1])

    def test_old_cota_flag_still_works_and_skips_cota_log(self):
        self.roda("X1", "feito", "--pr", "5", "--cota", "40%", "--obs", "texto")
        self.assertFalse(os.path.exists(fp.COTA))
        self.assertEqual(self.linhas(fp.DIARIO), ["2026-12-08 | C1 | X1 | feito | #5 | 40% | texto | 12 | 0 | nao"])

    def test_diary_keeps_the_same_columns_with_the_new_flags(self):
        self.roda("X1", "feito", "--pr", "5", "--semana", "61", "--janela", "14", "--obs", "texto")
        self.assertEqual(self.linhas(fp.DIARIO), ["2026-12-08 | C1 | X1 | feito | #5 | semana 61%, janela 14% | texto | 12 | 0 | nao"])

    def test_in_progress_status_keeps_the_pending_start(self):
        self.inicio()
        self.roda("X1", "em andamento", "--semana", "61", "--janela", "10")
        self.assertTrue(os.path.exists(fp.PENDENTE))
        self.assertFalse(os.path.exists(fp.COTA))

    def test_pending_of_another_id_is_kept(self):
        self.inicio(id_="OUTRO")
        self.roda("X1", "feito", "--semana", "61", "--janela", "14")
        self.assertTrue(os.path.exists(fp.PENDENTE))
        self.assertIn("OUTRO", fp.le_pendentes())

    def test_percent_sign_and_invalid_values(self):
        self.assertEqual(fp.pct("61%"), "61")
        self.assertEqual(fp.pct("?"), "?")
        with self.assertRaises(Exception):
            fp.pct("abc")

    def test_new_idea_never_reuses_the_number_of_a_finished_one(self):
        with open(fp.IDEIAS, "w", encoding="utf-8") as f:
            f.write("2026-12-01 | I2 | nova | usuario | - | aberta | -\n")
        with open(fp.IDEIAS_FEITAS, "w", encoding="utf-8") as f:
            f.write("2026-12-01 | I7 | aceita | usuario | - | pronta | E1\n")
        self.roda("ideia", "outra")
        self.assertIn(" | I8 | nova | ", self.linhas(fp.IDEIAS)[-1])


if __name__ == "__main__":
    unittest.main()
