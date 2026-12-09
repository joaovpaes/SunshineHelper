import json, unittest

import checar_publicacao as cp


class ChecarPublicacao(unittest.TestCase):
    def test_rc_e_preview_nao_tem_aviso(self):
        self.assertIsNone(cp.aviso_do_tipo("rc"))
        self.assertIsNone(cp.aviso_do_tipo("preview"))

    def test_estavel_avisa_do_fluxo_promover(self):
        self.assertIn("promover", cp.aviso_do_tipo("estável"))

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


if __name__ == "__main__":
    unittest.main()
