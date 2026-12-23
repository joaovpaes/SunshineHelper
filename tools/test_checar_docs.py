# -*- coding: utf-8 -*-
"""Testes da conferência do ESTADO.md, do CLAUDE.md e das regras por pasta (ROADMAP DOC6 e DOC5)."""
import unittest

import checar_docs as cd

PLANO = """# Roadmap
| ID | Título | Status |
|---|---|---|
| DOC6 | conferir | a fazer |
| I43 | encerrar, em partes | em andamento |
| E8 | spike S9 | a fazer |
| CT2, CT3 | dois na mesma linha | a fazer |
| T8 | plano que também teve problema | a fazer |

| # | Dependência |
|---|---|
| D1 | Playnite |
"""
LOG = """# data | ID | aberto/resolvido/descartado | tentativas | resumo | evidência
2026-01-01 | D-ABERTO | aberto | 1 | segue | -
2026-01-01 | D-FECHADO | aberto | 1 | abriu | -
2026-01-02 | D-FECHADO | resolvido | 1 | fechou | -
2026-01-02 | T8 | resolvido | 1 | fechou | -
"""
IDEIAS = "# data | ID | status\n2026-01-01 | I7 | nova | usuario | - | uma ideia | -\n"


def conferir(estado):
    return cd.conferir_estado(estado, PLANO, LOG, IDEIAS, {"0023", "0068"})


class Tamanho(unittest.TestCase):
    def test_no_limite_passa_e_um_byte_a_mais_falha(self):
        self.assertEqual(conferir("a" * cd.MAX_ESTADO), [])
        self.assertEqual(len(conferir("a" * (cd.MAX_ESTADO + 1))), 1)

    def test_conta_bytes_e_nao_letras(self):
        self.assertEqual(len(conferir("é" * (cd.MAX_ESTADO // 2 + 1))), 1)


class Ids(unittest.TestCase):
    def test_ids_conhecidos_passam(self):
        self.assertEqual(conferir("DOC6, I43c (parte), S9 (citado no plano), CT3, I7 e D-ABERTO; ADR 0023"), [])

    def test_id_inexistente_falha(self):
        for id_ in ("DOC99", "I99", "D-NAO-EXISTE", "CT9"):
            with self.subTest(id_):
                erros = conferir(f"- **Próximo:** {id_}")
                self.assertEqual(len(erros), 1)
                self.assertIn(id_, erros[0])

    def test_o_que_nao_e_id_do_plano_nao_conta(self):
        self.assertEqual(conferir("AP4, JR1, HDR10, C12, E2E, P13, 4K, #535, `v0.2.0-rc.1`, FPS e ISSUE-4432"), [])

    def test_id_repetido_e_um_erro_so(self):
        self.assertEqual(len(conferir("DOC99 e DOC99")), 1)

    def test_adr_inexistente_falha(self):
        erros = conferir("adendos aos ADRs 0068 e 0999")
        self.assertEqual(len(erros), 1)
        self.assertIn("0999", erros[0])


class Problemas(unittest.TestCase):
    def test_problema_fechado_falha(self):
        erros = conferir("- falta corrigir o D-FECHADO")
        self.assertEqual(len(erros), 1)
        self.assertIn("ABERTOS.md", erros[0])

    def test_id_que_tambem_e_do_plano_nao_conta_como_problema(self):
        self.assertEqual(conferir("T8"), [])


class Proximo(unittest.TestCase):
    """A abertura da sessão mostra só as primeiras linhas de "Agora": o próximo passo tem de estar nelas."""

    def test_proximo_no_topo_passa(self):
        self.assertEqual(conferir("## Agora\n- **Próximo: DOC6**: fazer\n- outra coisa\n"), [])

    def test_proximo_fora_do_topo_falha(self):
        for agora in ("- Marco: 0.2\n- **Próximo:** DOC6\n", "\n- Marco: 0.2\n", ""):
            with self.subTest(agora):
                erros = conferir("# Estado\n\n## Agora\n" + agora + "\n## Histórico\n- **Próximo:** aqui não vale\n")
                self.assertEqual(len(erros), 1)
                self.assertIn("Próximo", erros[0])


class Claude(unittest.TestCase):
    def test_no_limite_passa_e_um_byte_a_mais_falha(self):
        self.assertEqual(cd.conferir_claude("a" * cd.MAX_CLAUDE), [])
        self.assertEqual(len(cd.conferir_claude("a" * (cd.MAX_CLAUDE + 1))), 1)


class RegrasPorPasta(unittest.TestCase):
    REGRA = '---\npaths:\n  - "src/**"\n  - "nada/**"\n---\n\n# Regra\n'

    def test_todo_padrao_precisa_achar_arquivo(self):
        self.assertEqual(cd.conferir_regra(self.REGRA, lambda p: True), [])
        erros = cd.conferir_regra(self.REGRA, lambda p: p == "src/**")
        self.assertEqual(erros, ["nenhum arquivo em nada/**"])

    def test_regra_sem_paths_falha(self):
        for texto in ("# Regra\n", "---\nnome: x\n---\n# Regra\n"):
            with self.subTest(texto):
                self.assertEqual(len(cd.conferir_regra(texto, lambda p: True)), 1)


if __name__ == "__main__":
    unittest.main()
