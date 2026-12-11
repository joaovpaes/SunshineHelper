import unittest

import checar_nomes_privados as c


class Palavras(unittest.TestCase):
    def test_separa_camel_case_e_numeros(self):
        self.assertEqual(c.words("SomeGameName2-Win64"), ["some", "game", "name", "2", "win", "64"])


class Ocorrencias(unittest.TestCase):
    def setUp(self):
        self.hashes = {c.digest(["acme", "quest"]), c.digest(["zorblax"])}

    def test_acha_nome_de_varias_palavras_em_qualquer_grafia(self):
        texto = "linha um\nabriu o Acme Quest\nprocesso AcmeQuest2.exe\n"
        self.assertEqual([n for n, _ in c.hits(texto, self.hashes)], [2, 3])

    def test_acha_nome_de_uma_palavra(self):
        self.assertEqual(len(list(c.hits('path = @"D:\\Games\\Zorblax"', self.hashes))), 1)

    def test_nao_acusa_palavra_parecida(self):
        self.assertEqual(list(c.hits("acme questions e zorblaxes", self.hashes)), [])

    def test_relatorio_nao_mostra_o_nome(self):
        (_, curto), = c.hits("Zorblax", self.hashes)
        self.assertNotIn("zorblax", curto.lower())
        self.assertEqual(len(curto), 8)


if __name__ == "__main__":
    unittest.main()
