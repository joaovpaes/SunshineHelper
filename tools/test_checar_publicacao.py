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


if __name__ == "__main__":
    unittest.main()
