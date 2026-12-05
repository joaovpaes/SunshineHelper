#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Testes do medir_desempenho.py: python -m unittest discover -s tools -p "test_medir_*.py"."""
import unittest

from medir_desempenho import medir, resumir


def linha(hora, texto):
    return f"2026-12-01 {hora} [INFO] {texto}\n"


class MedirTests(unittest.TestCase):
    def test_apply_time_goes_to_the_running_version(self):
        medidas = medir([
            "﻿" + linha("10:00:00.000", "app: started: version 0.1.0-preview.20+abc, OS 10, 1 profile(s)"),
            linha("10:00:01.000", "orchestrator: apply done in 461 ms"),
        ])
        self.assertEqual(medidas["aplicar o perfil"], [("0.1.0-preview.20", 461)])

    def test_overlay_time_is_from_the_combo_to_opened(self):
        medidas = medir([
            linha("10:00:00.000", "controller: combo 'overlay' fired on controller 0 (held 1000 ms)"),
            linha("10:00:00.087", "overlay: took the focus"),
            linha("10:00:00.088", "overlay: opened"),
        ])
        self.assertEqual(medidas["abrir o overlay"], [("?", 88)])

    def test_a_combo_with_no_answer_is_not_counted(self):
        medidas = medir([
            linha("10:00:00.000", "controller: combo 'overlay' fired on controller 0 (held 1000 ms)"),
            linha("10:05:00.000", "overlay: opened"),
            linha("10:06:00.000", "overlay: opened"),
        ])
        self.assertEqual(medidas["abrir o overlay"], [])

    def test_a_restart_forgets_the_pending_combo(self):
        medidas = medir([
            linha("10:00:00.000", "controller: combo 'overlay' fired on controller 0 (held 1000 ms)"),
            linha("10:00:00.500", "app: started: version 0.1.0, OS 10"),
            linha("10:00:00.600", "overlay: opened"),
        ])
        self.assertEqual(medidas["abrir o overlay"], [])

    def test_summary_has_count_median_p95_and_maximum(self):
        self.assertEqual(resumir(list(range(1, 101))), (100, 50, 95, 100))
        self.assertEqual(resumir([7]), (1, 7, 7, 7))


if __name__ == "__main__":
    unittest.main()
