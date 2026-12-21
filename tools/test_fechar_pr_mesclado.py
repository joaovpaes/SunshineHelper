#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Testes do `fechar_pr.py mesclado` (campo Fecha: do PR, ROADMAP DOC3)."""
import contextlib, io, os, tempfile, unittest

import fechar_pr as fp
import gerar_abertos as ga

ROADMAP = "| ID | Título | Status |\n|---|---|---|\n| X1 | teste | a fazer |\n| I43 | em partes | em andamento |\n"
PROBLEMAS = ("# data | ID | situacao | tentativas | resumo | evidencia\n"
             "2026-12-07 | D-ABERTO | aberto | 2 | algo falha | app.log\n"
             "2026-12-07 | D-FECHADO | aberto | 1 | outro | -\n"
             "2026-12-08 | D-FECHADO | resolvido | 1 | pronto | -\n")


class CampoFechaTests(unittest.TestCase):
    def test_reads_ids_separated_by_commas_and_repeated_lines(self):
        self.assertEqual(fp.ids_fechados("**Fecha:** X1, `D-A`\r\ntexto\r\nFecha: Y2, X1\r\n"), ["X1", "D-A", "Y2"])

    def test_nothing_is_an_explicit_empty_answer(self):
        for corpo in ("Fecha: nada", "**Fecha:** nada."):
            self.assertEqual(fp.ids_fechados(corpo), [])

    def test_missing_or_blank_field_is_none(self):
        for corpo in ("", "sem campo", "**Fecha:**\n**Pilares tocados:** P1", "Fecha: <ID>"):
            self.assertIsNone(fp.ids_fechados(corpo))

    def test_comments_and_text_in_the_middle_of_a_line_do_not_count(self):
        self.assertIsNone(fp.ids_fechados("<!-- exemplo:\nFecha: X1 -->\nEste PR Fecha: X1"))

    def test_extra_text_is_rejected_instead_of_guessed(self):
        with self.assertRaises(ValueError):
            fp.ids_fechados("Fecha: X1 (falta o teste)")

    def test_the_template_has_the_field_and_it_starts_unanswered(self):
        with open(os.path.join(fp.RAIZ, ".github", "PULL_REQUEST_TEMPLATE.md"), encoding="utf-8") as f:
            corpo = f.read()
        self.assertIsNone(fp.ids_fechados(corpo))
        self.assertEqual(fp.ids_fechados(corpo.replace("**Fecha:**", "**Fecha:** X1")), ["X1"])


class MescladoTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        for mod, nomes in ((fp, ("ROADMAP", "ESTADO", "DIARIO", "PROBLEMAS", "HOJE", "metricas", "le_pr")),
                           (ga, ("PROBLEMAS", "ABERTOS"))):
            for n in nomes:
                self.addCleanup(setattr, mod, n, getattr(mod, n))
        d = tmp.name
        fp.ROADMAP, fp.ESTADO, fp.DIARIO = (os.path.join(d, n) for n in ("ROADMAP.md", "ESTADO.md", "diario.log"))
        fp.PROBLEMAS = ga.PROBLEMAS = os.path.join(d, "problemas.log")
        ga.ABERTOS = os.path.join(d, "ABERTOS.md")
        fp.HOJE, fp.metricas = "2026-12-08", (lambda pr: ("12", "0", "nao"))
        self.grava(fp.ROADMAP, ROADMAP)
        self.grava(fp.PROBLEMAS, PROBLEMAS)

    def grava(self, caminho, texto):
        with open(caminho, "w", encoding="utf-8", newline="\n") as f:
            f.write(texto)

    def le(self, caminho):
        if not os.path.exists(caminho):
            return ""
        with open(caminho, encoding="utf-8") as f:
            return f.read()

    def roda(self, corpo, *args, estado="MERGED", rc=0):
        fp.le_pr = lambda num: None if corpo is None else {"state": estado, "title": "fix: a | b", "body": corpo}
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf):
            self.assertEqual(fp.main(["mesclado", "9", *args]), rc)
        return buf.getvalue()

    def test_plan_id_updates_the_roadmap_and_the_diary(self):
        self.roda("Fecha: X1", "--obs", "ok")
        self.assertIn("| X1 | teste | feito |", self.le(fp.ROADMAP))
        self.assertEqual(self.le(fp.DIARIO), "2026-12-08 | - | X1 | feito | #9 | - | ok | 12 | 0 | nao\n")
        self.assertEqual(self.le(fp.PROBLEMAS), PROBLEMAS)

    def test_open_problem_is_resolved_and_leaves_the_open_list(self):
        self.roda("Fecha: D-ABERTO")
        self.assertEqual(self.le(fp.PROBLEMAS).splitlines()[-1],
                         "2026-12-08 | D-ABERTO | resolvido | 2 | Mesclado (#9): fix: a / b | PR #9")
        self.assertIn("| D-ABERTO | feito | #9 | - | fix: a / b |", self.le(fp.DIARIO))
        self.assertIn("**Em aberto: 0**", self.le(ga.ABERTOS))

    def test_part_of_a_plan_item_goes_to_the_diary_only(self):
        saida = self.roda("Fecha: I43c")
        self.assertIn("| I43c | feito | #9 |", self.le(fp.DIARIO))
        self.assertEqual(self.le(fp.ROADMAP), ROADMAP)
        self.assertIn("parte de I43", saida)

    def test_running_twice_writes_once(self):
        self.roda("Fecha: X1, D-ABERTO")
        antes = [self.le(c) for c in (fp.ROADMAP, fp.DIARIO, fp.PROBLEMAS)]
        self.roda("Fecha: X1, D-ABERTO")
        self.assertEqual([self.le(c) for c in (fp.ROADMAP, fp.DIARIO, fp.PROBLEMAS)], antes)

    def test_running_again_does_not_undo_a_later_status(self):
        self.roda("Fecha: X1")
        with contextlib.redirect_stdout(io.StringIO()):
            fp.main(["X1", "testado no PC", "--pr", "9"])
        self.roda("Fecha: X1")
        self.assertIn("| X1 | teste | testado no PC |", self.le(fp.ROADMAP))

    def test_nothing_to_close_writes_nothing(self):
        self.assertIn("nada", self.roda("Fecha: nada"))
        self.assertEqual(self.le(fp.DIARIO), "")

    def test_refusals_write_nothing(self):
        casos = {"sem o campo": ("texto", "MERGED"), "ainda aberto": ("Fecha: X1", "OPEN"), "sem gh": (None, "MERGED"),
                 "ID desconhecido junto de um certo": ("Fecha: X1, X99", "MERGED"), "texto solto": ("Fecha: X1 ok", "MERGED"),
                 "problema já fechado": ("Fecha: D-FECHADO", "MERGED")}
        for nome, (corpo, estado) in casos.items():
            with self.subTest(nome):
                self.assertIn("nada foi escrito", self.roda(corpo, estado=estado, rc=1))
                self.assertEqual((self.le(fp.DIARIO), self.le(fp.ROADMAP), self.le(fp.PROBLEMAS)), ("", ROADMAP, PROBLEMAS))


if __name__ == "__main__":
    unittest.main()
