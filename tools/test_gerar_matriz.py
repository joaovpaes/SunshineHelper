import unittest

import gerar_matriz as g

LOCAL = {"perfis": {"Tablet": "AP4"}, "jogos": {"jogo-a": "JR1"}}


def abertura(hora, antes="jogo-a", pausa="Paused", frente="yes"):
    return (f"2026-12-09 {hora} [INFO] overlay: open report: focus=after-input; before='{antes}'; 100ms=overlay; "
            f"300ms=overlay; got-front={frente}; pause={pausa}; open-ms=86")


VERSAO = "2026-12-09 10:00:00.000 [INFO] app: started: version 0.1.0-preview.27, OS 10.0, 3 profile(s), log path set: True"
INICIO = "2026-12-09 10:01:00.000 [INFO] channel: request answered: op 'session-start', ok True, state 'applied', profile 'Tablet', elapsed 272 ms"
FIM = "2026-12-09 11:00:00.000 [INFO] channel: request answered: op 'session-end', ok True, state 'reverted', profile '-', elapsed -"


class Colher(unittest.TestCase):
    def test_conta_pausa_e_frente_por_versao_aparelho_e_jogo(self):
        linhas = [VERSAO, INICIO, abertura("10:02:00.000"),
                  abertura("10:03:00.000", pausa="Protected (x)", frente="no"),
                  abertura("10:04:00.000", frente="unknown"), FIM]
        medidas, _ = g.colher(linhas, LOCAL)
        self.assertEqual(len(medidas), 1)
        m = medidas[0]
        self.assertEqual((m["versao"], m["aparelho"], m["jogo"], m["data"]), ("v0.1.0-preview.27", "AP4", "JR1", "2026-12-09"))
        self.assertEqual((m["aberturas"], m["pausas"], m["frente"], m["frente_medida"]), ("3", "2", "1", "2"))

    def test_le_linhas_com_codigo_de_evento(self):
        linhas = [l.replace("app:", "app#9002:").replace("channel:", "channel#1001:").replace("overlay: open", "overlay#2001: open")
                  for l in (VERSAO, INICIO, abertura("10:02:00.000"))]
        self.assertEqual(len(g.colher(linhas, LOCAL)[0]), 1)

    def test_fora_de_sessao_ou_de_versao_publicada_nao_conta(self):
        self.assertEqual(g.colher([VERSAO, INICIO, FIM, abertura("11:02:00.000")], LOCAL)[0], [])
        teste = VERSAO.replace("preview.27", "f12test")
        self.assertEqual(g.colher([teste, INICIO, abertura("10:02:00.000")], LOCAL)[0], [])

    def test_inicio_que_falhou_nao_abre_sessao(self):
        self.assertEqual(g.colher([VERSAO, INICIO.replace("ok True", "ok False"), abertura("10:02:00.000")], LOCAL)[0], [])

    def test_app_reaberto_no_meio_mantem_a_sessao_na_versao_nova(self):
        nova = VERSAO.replace("preview.27", "preview.28").replace("10:00", "10:30")
        m = g.colher([VERSAO, INICIO, nova, abertura("10:31:00.000")], LOCAL)[0]
        self.assertEqual(m[0]["versao"], "v0.1.0-preview.28")

    def test_jogo_ou_perfil_sem_id_e_avisado_e_nao_entra(self):
        medidas, sem_id = g.colher([VERSAO, INICIO, abertura("10:02:00.000", antes="secreto")], LOCAL)
        self.assertEqual(medidas, [])
        self.assertEqual(sem_id, {"programa 'secreto'"})


class Juntar(unittest.TestCase):
    def medida(self, n):
        return g.linha(versao="v0.1.0-preview.27", aparelho="AP4", jogo="JR1", data="2026-12-09", origem="medido", aberturas=n)

    def test_repetir_a_colheita_nao_duplica_e_fica_a_mais_completa(self):
        junto = g.juntar([self.medida("3")], [self.medida("3")])
        self.assertEqual(len(junto), 1)
        self.assertEqual(g.juntar(junto, [self.medida("1")])[0]["aberturas"], "3")
        self.assertEqual(g.juntar(junto, [self.medida("10")])[0]["aberturas"], "10")


class Gerar(unittest.TestCase):
    def test_sem_registro_tudo_a_confirmar_para_o_ap4(self):
        texto = g.matriz([])
        for jogo in ("JR1", "JR2", "JR3", "JR4"):
            self.assertIn(f"| AP4 | {jogo} |", texto)
        self.assertNotIn("| AP1 | JR", texto)

    def test_vale_so_a_versao_mais_nova_em_ordem_numerica(self):
        base = dict(aparelho="AP4", jogo="JR1", data="2026-12-09", origem="medido", frente="2", frente_medida="2")
        texto = g.matriz([g.linha(versao="v0.1.0-preview.9", aberturas="9", pausas="9", **base),
                          g.linha(versao="v0.1.0-preview.27", aberturas="2", pausas="1", **base)])
        self.assertIn("| AP4 | JR1 | normal | 1 de 2 | 2 de 2 | a confirmar | a confirmar | v0.1.0-preview.27 | 2026-12-09 |", texto)
        self.assertGreater(g.ordem("v0.1.0-rc.1"), g.ordem("v0.1.0-preview.99"))

    def test_pior_problema_e_relato_mais_novo(self):
        base = dict(versao="v0.1.0-preview.27", aparelho="AP4", jogo="JR2", origem="relato")
        texto = g.matriz([g.linha(data="2026-12-09", som="falhou", problema="bloqueante", **base),
                          g.linha(data="2026-12-10", som="ok", problema="menor", **base)])
        self.assertIn("| AP4 | JR2 | administrador | a confirmar | a confirmar | ok | bloqueante |", texto)

    def test_corrigir_o_relato_do_mesmo_dia_substitui(self):
        base = dict(versao="v0.1.0-preview.27", aparelho="AP4", jogo="JR2", origem="relato", data="2026-12-09")
        junto = g.juntar([g.linha(problema="bloqueante", **base)], [g.linha(problema="nenhum", **base)])
        self.assertEqual([x["problema"] for x in junto], ["nenhum"])

    def test_outro_aparelho_aparece_como_uso_do_dia_a_dia(self):
        texto = g.matriz([g.linha(versao="v0.1.0-preview.21", aparelho="AP2", jogo="JR1", data="2026-12-05", origem="relato", som="falhou")])
        self.assertIn("| AP2 (uso do dia a dia) | JR1 |", texto)


class Validar(unittest.TestCase):
    def test_recusa_id_desconhecido_para_nao_vazar_nome_de_jogo(self):
        boa = dict(versao="v0.1.0-preview.27", aparelho="AP4", jogo="JR1", data="2026-12-09", origem="relato")
        self.assertEqual(g.erros([g.linha(**boa)]), [])
        for campo, valor in (("jogo", "Nome do Jogo"), ("aparelho", "Tablet"), ("som", "bom"), ("problema", "grave"),
                             ("versao", "dev"), ("data", "ontem"), ("origem", "x"), ("pausas", "muitas")):
            self.assertTrue(g.erros([g.linha(**{**boa, campo: valor})]), campo)


if __name__ == "__main__":
    unittest.main()
