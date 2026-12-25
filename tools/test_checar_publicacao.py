import json, os, unittest

import checar_publicacao as cp


class ChecarPublicacao(unittest.TestCase):
    def test_etiqueta_nova(self):
        rel = json.dumps([{"tagName": "v0.1.0-preview.1"}])
        self.assertFalse(cp.etiqueta_usada("v0.1.0-preview.2", rel, "refs/tags/v0.1.0-preview.1\n"))

    def test_etiqueta_em_release(self):
        rel = json.dumps([{"tagName": "v0.1.0-preview.2"}])
        self.assertTrue(cp.etiqueta_usada("v0.1.0-preview.2", rel, ""))

    def test_etiqueta_so_no_git_conta_como_usada(self):
        # preview antiga: a release foi apagada pela retenção, a etiqueta ficou
        self.assertTrue(cp.etiqueta_usada("v0.1.0-preview.1", "[]", "refs/tags/v0.1.0-preview.1\n"))

    def test_prefixo_nao_confunde(self):
        self.assertFalse(cp.etiqueta_usada("v0.1.0-preview.1", "[]", "refs/tags/v0.1.0-preview.10\n"))

    def test_issue_da_candidata_pega_a_rc_mais_recente(self):
        iss = json.dumps([{"number": 5, "title": "Teste da v0.1.0-rc.1"}, {"number": 9, "title": "Teste da v0.1.0-rc.2"},
                          {"number": 7, "title": "Teste da v0.1.0-preview.3"}, {"number": 11, "title": "Teste da v0.1.1-rc.1"}])
        self.assertEqual(9, cp.issue_da_candidata("v0.1.0", iss))

    def test_issue_da_candidata_sem_rc(self):
        self.assertIsNone(cp.issue_da_candidata("v0.1.0", json.dumps([{"number": 1, "title": "Teste da v0.1.0-preview.3"}])))

    def test_rc_1_nao_pega_rc_10_por_prefixo(self):
        iss = json.dumps([{"number": 3, "title": "Teste da v0.1.0-rc.10"}])
        self.assertEqual(3, cp.issue_da_candidata("v0.1.0", iss))
        self.assertIsNone(cp.issue_da_candidata("v0.1", iss))

    def test_portao_completo(self):
        corpo = "### Matriz\n- [x] Matriz de compatibilidade atualizada\r\n- [X] AP4 · BT-A e BT-B (JR1 a JR4) sem bloqueante\r\n- [x] Regressão de 15 min no AP4 sem falha bloqueante\n"
        self.assertEqual([], cp.portao_ap4_faltando(corpo))

    def test_portao_com_caixa_vazia_ou_ausente(self):
        corpo = "- [x] AP4 · BT-A e BT-B sem bloqueante\n- [ ] Regressão de 15 min no AP4 sem falha bloqueante\n"
        self.assertEqual(["Regressão de 15 min no AP4"], cp.portao_ap4_faltando(corpo))
        self.assertEqual(list(cp.PORTAO_AP4), cp.portao_ap4_faltando(None))

    # ---- E6: o que cada versão repete (adendo do ADR 0047) ----
    LANCADAS = json.dumps([
        {"tagName": "v0.2.0-preview.8", "publishedAt": "2026-12-22T20:19:34Z", "isDraft": False},
        {"tagName": "v0.2.0-preview.7", "publishedAt": "2026-12-20T16:27:42Z", "isDraft": False},
        {"tagName": "v0.2.0-rc.1", "publishedAt": "2026-12-26T10:00:00Z", "isDraft": False},
        {"tagName": "v0.2.0-rc.2", "publishedAt": None, "isDraft": True},
        {"tagName": "v0.2.0-rc.3", "publishedAt": "2026-12-28T10:00:00Z", "isDraft": True},
        {"tagName": "outra-coisa", "publishedAt": "2026-12-27T10:00:00Z", "isDraft": False}])

    def test_versao_anterior_e_a_ultima_publicada_fora_a_propria(self):
        self.assertEqual(("v0.2.0-preview.8", "2026-12-22T20:19:34Z"), cp.versao_anterior("v0.2.0-rc.1", self.LANCADAS))
        self.assertEqual("v0.2.0-rc.1", cp.versao_anterior("v0.2.0", self.LANCADAS)[0])
        self.assertIsNone(cp.versao_anterior("v0.1.0-preview.1", "[]"))
        self.assertIsNone(cp.versao_anterior("v0.1.0-preview.1", None))

    def test_caixa_do_auxiliar(self):
        self.assertIsNone(cp.caixa_auxiliar("- [x] outra coisa"))
        self.assertIsNone(cp.caixa_auxiliar(None))
        self.assertIs(False, cp.caixa_auxiliar("- [ ] Auxiliar de administrador: Remover e Permitir\r\n"))
        self.assertIs(True, cp.caixa_auxiliar("- [x] Auxiliar de administrador: Remover e Permitir"))

    def test_auxiliar_igual_nao_pede_nada(self):
        for antes in (None, True):
            self.assertEqual("OK", cp.estado_do_auxiliar("rc", "v1", False, antes, None)[0])

    def test_auxiliar_mudou_pede_a_caixa_na_issue(self):
        self.assertEqual("FALTA", cp.estado_do_auxiliar("rc", "v1", True, None, None)[0])
        self.assertEqual("OK", cp.estado_do_auxiliar("rc", "v1", True, None, False)[0])   # publica-se antes da prova

    def test_prova_que_ficou_devendo_passa_para_a_versao_seguinte(self):
        estado, texto = cp.estado_do_auxiliar("rc", "v1", False, False, None)
        self.assertEqual("FALTA", estado)
        self.assertIn("ficou sem prova na v1", texto)

    def test_estavel_exige_a_caixa_da_candidata_marcada(self):
        self.assertEqual("FALTA", cp.estado_do_auxiliar("estável", None, None, None, False)[0])
        self.assertEqual("OK", cp.estado_do_auxiliar("estável", None, None, None, True)[0])
        self.assertEqual("OK", cp.estado_do_auxiliar("estável", None, None, None, None)[0])   # não mudou: a issue nem traz a caixa

    def test_sem_alerta_do_defender_as_notas_nao_falam_dele(self):
        self.assertEqual("OK", cp.estado_do_defender("v1", [], "")[0])
        self.assertEqual("NÃO VERIFICADO", cp.estado_do_defender("v1", None, "")[0])

    def test_alerta_do_defender_pede_o_aviso_nas_duas_linguas_com_o_sha256(self):
        sha = "a" * 64
        self.assertEqual("OK", cp.estado_do_defender("v1", ["2026-12-26"], f"Known warning {sha} Aviso conhecido {sha}")[0])
        for notas in ("", f"Known warning {sha}", f"Aviso conhecido {sha}", "Known warning, Aviso conhecido"):
            estado, texto = cp.estado_do_defender("v1", ["2026-12-26"], notas)
            self.assertEqual("FALTA", estado, notas)
            self.assertIn("WDSI", texto)

    def test_os_caminhos_do_auxiliar_existem(self):
        for caminho in cp.AUXILIAR:
            self.assertTrue(os.path.exists(os.path.join(cp.RAIZ, caminho)), caminho)

    def test_as_issues_de_teste_trazem_a_caixa_do_auxiliar(self):
        for modelo in ("teste-semana.yml", "teste-candidata.yml"):
            with open(os.path.join(cp.RAIZ, ".github", "ISSUE_TEMPLATE", modelo), encoding="utf-8") as f:
                self.assertIn(cp.CAIXA_AUXILIAR, f.read(), modelo)


if __name__ == "__main__":
    unittest.main()
