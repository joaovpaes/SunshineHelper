import os, shutil, tempfile, unittest

import gerar_site as g


class Pasta(unittest.TestCase):
    """Uma cópia do site, para estragar uma coisa por vez."""

    def setUp(self):
        self.raiz = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.raiz, True)
        shutil.copytree(os.path.join(g.RAIZ, "site"), os.path.join(self.raiz, "site"))
        for origem in (g.TOKENS, *g.COPIAS, "LICENSE", "docs/matriz-dispositivos.md"):
            destino = os.path.join(self.raiz, origem)
            os.makedirs(os.path.dirname(destino), exist_ok=True)
            shutil.copy(os.path.join(g.RAIZ, origem), destino)

    def trocar(self, arquivo, antes, depois):
        caminho = os.path.join(self.raiz, arquivo)
        with open(caminho, encoding="utf-8") as f:
            texto = f.read()
        self.assertIn(antes, texto)
        with open(caminho, "w", encoding="utf-8", newline="\n") as f:
            f.write(texto.replace(antes, depois, 1))

    def reprova(self, trecho):
        erros = g.erros(self.raiz)
        self.assertTrue(any(trecho in e for e in erros), f"esperava '{trecho}' em {erros}")


class Conferir(Pasta):
    def test_o_site_do_repositorio_esta_certo(self):
        self.assertEqual(g.erros(), [])

    def test_a_copia_esta_certa(self):
        self.assertEqual(g.erros(self.raiz), [])

    def test_tokens_mudaram_e_o_site_nao(self):
        self.trocar(g.TOKENS, "--color-bg: #0F0F10", "--color-bg: #0F0F11")
        self.reprova("site/assets/tokens.css: desatualizado")
        g.gravar(self.raiz)
        self.assertEqual(g.erros(self.raiz), [])

    def test_script(self):
        self.trocar("site/index.html", "</body>", "<script>1</script></body>")
        self.reprova("script")

    def test_evento_no_html(self):
        self.trocar("site/index.html", '<main id="conteudo">', '<main id="conteudo" onclick="x()">')
        self.reprova("onclick")

    def test_sem_a_politica_de_seguranca(self):
        self.trocar("site/index.html", "default-src 'none'", "default-src *")
        self.reprova("Content-Security-Policy")

    def test_recurso_de_fora(self):
        self.trocar("site/en/index.html", 'src="../assets/overlay-en.webp"', 'src="https://exemplo.com/a.webp"')
        self.reprova("recurso de fora")

    def test_link_de_fora_na_mesma_aba(self):
        self.trocar("site/index.html", ' target="_blank" rel="noopener"', "")
        self.reprova("aba errada")

    def test_link_do_site_em_outra_aba(self):
        self.trocar("site/index.html", 'href="#perguntas"', 'href="#perguntas" target="_blank" rel="noopener"')
        self.reprova("aba errada")

    def test_arquivo_que_nao_existe(self):
        self.trocar("site/index.html", "assets/overlay-pt.webp", "assets/nao-existe.webp")
        self.reprova("assets/nao-existe.webp")

    def test_secao_que_nao_existe(self):
        self.trocar("site/index.html", 'href="#perguntas"', 'href="#duvidas"')
        self.reprova("#duvidas")

    def test_arquivo_do_repositorio_que_nao_existe(self):
        self.trocar("site/index.html", "blob/main/docs/matriz-dispositivos.md", "blob/main/docs/sumiu.md")
        self.reprova("docs/sumiu.md")

    def test_endereco_de_outra_pagina_no_canonical(self):
        self.trocar("site/en/index.html", f'rel="canonical" href="{g.BASE}en/"', f'rel="canonical" href="{g.BASE}"')
        self.reprova("canonical")

    def test_falta_um_idioma(self):
        self.trocar("site/index.html", 'hreflang="x-default"', 'hreflang="fr"')
        self.reprova("hreflang")

    def test_capa_em_outro_endereco(self):
        self.trocar("site/index.html", f'og:image" content="{g.BASE}', 'og:image" content="https://outro.com/')
        self.reprova("og:image")

    def test_descricao_longa(self):
        self.trocar("site/index.html", 'name="description" content="', 'name="description" content="' + "a" * 160)
        self.reprova("descrição")

    def test_dados_estruturados_quebrados(self):
        self.trocar("site/index.html", '"@context"', '@context')
        self.reprova("JSON")

    def test_imagem_sem_texto(self):
        self.trocar("site/index.html", 'decoding="async" alt="', 'decoding="async" title="')
        self.reprova("alt")

    def test_idiomas_com_estruturas_diferentes(self):
        self.trocar("site/en/index.html", "<h3>You play</h3>", "<h4>You play</h4>")
        self.reprova("mesma estrutura")

    def test_cor_solta(self):
        self.trocar("site/assets/site.css", "color:var(--color-text)", "color:#FFF")
        self.reprova("cor solta")

    def test_token_que_nao_existe(self):
        self.trocar("site/assets/site.css", "var(--color-text)", "var(--color-texto)")
        self.reprova("--color-texto")

    def test_pagina_pesada(self):
        with open(os.path.join(self.raiz, "site/assets/overlay-pt.webp"), "ab") as f:
            f.write(b"0" * g.MAX_BYTES)
        self.reprova("pesa")


if __name__ == "__main__":
    unittest.main()
