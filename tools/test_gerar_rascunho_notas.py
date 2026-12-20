import unittest

import gerar_rascunho_notas as g

DIARIO = """# data | ciclo | ID | status | PR | cota | obs | linhas | falhas CI | reversão
2026-12-08 | C1 | OLD-1 | feito | #1 | - | antigo | 1 | 0 | nao
2026-12-09 | C1 | M19c | em andamento | #365 | - | PR aberto | 1 | 0 | nao
2026-12-09 | C1 | M19c | feito | #365 | - | mesclado | 1 | 0 | nao
2026-12-09 | C1 | F-11 | feito | #360 | - | mesclado | 1 | 0 | nao
2026-12-09 | C1 | PREVIEW-27 | feito | #369 | - | publicada | 1 | 0 | nao
2026-12-09 | C1 | E43 | em andamento | #366 | - | aberto | 1 | 0 | nao
"""

ROADMAP = """| M19c | Linha de resumo no fim da sessão (código 1008) | M | 0.1 | C6 | feito | — | — | — |
| F-11 | Sair do Jogo depois do Voltar fecha o jogo | F | 0.1 | — | feito | — | — | — |
"""


class GerarRascunho(unittest.TestCase):
    def test_so_linhas_novas_e_feitas_sem_duplicar(self):
        itens = g.itens_do_ciclo(DIARIO, desde_linha=2)
        self.assertEqual([i["id"] for i in itens], ["M19c", "F-11"])

    def test_em_andamento_nao_entra(self):
        itens = g.itens_do_ciclo(DIARIO, desde_linha=2)
        self.assertNotIn("E43", [i["id"] for i in itens])

    def test_marcador_de_preview_nao_entra(self):
        itens = g.itens_do_ciclo(DIARIO, desde_linha=0)
        self.assertFalse([i for i in itens if i["id"].startswith("PREVIEW")])

    def test_descricao_vem_do_roadmap(self):
        d = g.descricoes(ROADMAP)
        self.assertEqual(d["F-11"], "Sair do Jogo depois do Voltar fecha o jogo")

    def test_item_feito_que_saiu_do_roadmap_ainda_tem_descricao(self):
        self.assertIn("F-11", g.descricoes_de_todos())

    def test_tipo_pelo_id(self):
        self.assertEqual(g.tipo("F-11"), "Fixed")
        self.assertEqual(g.tipo("D-MUDO"), "Fixed")
        self.assertEqual(g.tipo("M19c"), "New")

    def test_rascunho_tem_as_duas_linguas_na_ordem_e_marca_o_que_revisar(self):
        itens = g.itens_do_ciclo(DIARIO, desde_linha=2)
        txt = g.rascunho("v0.1.0-preview.28", itens, g.descricoes(ROADMAP))
        self.assertLess(txt.index("## English"), txt.index("## Português"))
        self.assertIn("TODO(E49)", txt)
        self.assertIn("M19c", txt)
        self.assertIn("Fixed", txt)

    def test_roadmap_sem_descricao_usa_a_observacao_do_diario(self):
        itens = g.itens_do_ciclo(DIARIO, desde_linha=2)
        txt = g.rascunho("v0.1.0-preview.28", itens, {})
        self.assertIn("mesclado", txt)


if __name__ == "__main__":
    unittest.main()
