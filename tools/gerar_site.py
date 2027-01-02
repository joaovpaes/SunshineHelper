#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Gera os arquivos derivados da página do projeto (site/) e confere a página (ROADMAP SITE1, ADR 0072).

Uso (na raiz do repositório):
    python tools/gerar_site.py             grava os derivados e confere
    python tools/gerar_site.py --check     só confere (o test_gerar_site.py faz o mesmo na CI)

O HTML é escrito à mão, um arquivo por idioma. Derivados: as cores e medidas do Sunrise DS (o tema claro vira uma regra
"prefers-color-scheme", para não precisar de script), o ícone da marca, o sitemap.xml e o robots.txt.
Os links para a wiki são conferidos pelo tools/gerar_wiki.py. Aparência e acessibilidade: tools/ui/gallery/site.mjs.
Código: 0 certo; 1 algo errado.
"""
import json, os, re, sys, urllib.parse
from html.parser import HTMLParser

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
# O endereço público. Mudou o domínio: trocar aqui e nas páginas (o --check aponta cada lugar).
BASE = "https://joaovpaes.github.io/GameStreamingHelper/"
NO_REPOSITORIO = "https://github.com/joaovpaes/GameStreamingHelper/blob/main/"
TOKENS = ".claude/skills/sunrise-ds/tokens/tokens.css"
COPIAS = {"docs/marca/favicon.svg": "site/assets/favicon.svg", "docs/marca/favicon.ico": "site/assets/favicon.ico"}
# (arquivo, língua, endereço)
PAGINAS = (("site/index.html", "pt-BR", BASE), ("site/en/index.html", "en", BASE + "en/"))
IDIOMAS = {"pt-BR": BASE, "en": BASE + "en/", "x-default": BASE + "en/"}
# O que um visitante baixa: página, estilos e imagens (a capa, que só as redes sociais leem, fica de fora).
MAX_BYTES = 400 * 1024
MAX_TITULO, MAX_DESCRICAO = 60, 160
POLITICA = "default-src 'none'; img-src 'self'; style-src 'self'; base-uri 'none'; form-action 'none'"
VAZIAS = {"meta", "link", "img", "input", "br", "path", "circle", "rect"}
COR = re.compile(r"#[0-9a-fA-F]{3,8}\b|\b(?:rgba?|hsla?)\(")


def ler(raiz, arquivo, modo="r"):
    with open(os.path.join(raiz, arquivo), modo, **({} if "b" in modo else {"encoding": "utf-8"})) as f:
        return f.read()


def tokens_do_site(css):
    """O tokens.css com o tema do sistema no lugar do atributo data-theme="light"; o botão #tema da página inverte."""
    novo, n = re.subn(r'(?ms)^\[data-theme="light"\] (\{.*?^\})',
                      r"@media (prefers-color-scheme: light) { :root:not(:has(#tema:checked)) \1 }\n"
                      r"@media (prefers-color-scheme: dark) { :root:has(#tema:checked) \1 }", css)
    if n != 1:
        raise ValueError(f"{TOKENS}: esperado um bloco do tema claro, achei {n}")
    return novo.replace("(não editar à mão) */", "(não editar à mão) · adaptado por tools/gerar_site.py */", 1)


def derivados(raiz=RAIZ):
    """{arquivo: bytes}."""
    saida = {destino: ler(raiz, origem, "rb") for origem, destino in COPIAS.items()}
    saida["site/assets/tokens.css"] = tokens_do_site(ler(raiz, TOKENS)).encode("utf-8")
    alternativas = "".join(f'    <xhtml:link rel="alternate" hreflang="{i}" href="{e}"/>\n' for i, e in IDIOMAS.items())
    enderecos = "".join(f"  <url>\n    <loc>{endereco}</loc>\n{alternativas}  </url>\n" for _, _, endereco in PAGINAS)
    saida["site/sitemap.xml"] = ('<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"'
                                 f' xmlns:xhtml="http://www.w3.org/1999/xhtml">\n{enderecos}</urlset>\n').encode("utf-8")
    saida["site/robots.txt"] = f"User-agent: *\nAllow: /\n\nSitemap: {BASE}sitemap.xml\n".encode("utf-8")
    return saida


def gravar(raiz=RAIZ):
    for arquivo, conteudo in derivados(raiz).items():
        with open(os.path.join(raiz, arquivo), "wb") as f:
            f.write(conteudo)


class Pagina(HTMLParser):
    """O que a conferência precisa de uma página."""

    def __init__(self, texto):
        super().__init__()
        self.tags, self.estrutura, self.ids, self.textos = [], [], set(), {}
        self._abertas = []
        self.feed(texto)

    def handle_starttag(self, tag, atributos):
        a = dict(atributos)
        self.tags.append((tag, a))
        self.estrutura.append((len(self._abertas), tag, a.get("class"), a.get("id")))
        if a.get("id"):
            self.ids.add(a["id"])
        if tag not in VAZIAS:
            self._abertas.append(tag)

    def handle_startendtag(self, tag, atributos):
        self.handle_starttag(tag, atributos)
        if tag not in VAZIAS:
            self._abertas.pop()

    def handle_endtag(self, tag):
        if tag not in VAZIAS and self._abertas:
            self._abertas.pop()

    def handle_data(self, dados):
        if self._abertas:
            self.textos[self._abertas[-1]] = self.textos.get(self._abertas[-1], "") + dados

    def todas(self, tag, **filtro):
        return [a for t, a in self.tags if t == tag and all(a.get(k) == v for k, v in filtro.items())]

    def meta(self, chave):
        achadas = self.todas("meta", name=chave) + self.todas("meta", property=chave) + self.todas("meta", **{"http-equiv": chave})
        return achadas[0].get("content", "") if len(achadas) == 1 else ""


def conferir_pagina(raiz, arquivo, lingua, endereco):
    """(página, problemas, arquivos do site que ela carrega)."""
    pagina = Pagina(ler(raiz, arquivo))
    problemas, usados = [], {arquivo}
    pasta = os.path.dirname(arquivo)

    def local(alvo, onde):
        caminho = os.path.normpath(os.path.join(pasta, urllib.parse.unquote(alvo))).replace(os.sep, "/")
        completo = os.path.join(raiz, caminho)
        if not (os.path.isfile(completo) or os.path.isfile(os.path.join(completo, "index.html"))):
            problemas.append(f"{onde} aponta para um arquivo que não existe: {alvo}")
        return caminho

    # Sem script, sem cookie e sem nada de fora (P11): o navegador também recusa, pela política de segurança.
    if pagina.meta("Content-Security-Policy") != POLITICA:
        problemas.append("a Content-Security-Policy não é a do tools/gerar_site.py")
    for tag, a in pagina.tags:
        if tag == "script" and a.get("type") != "application/ld+json":
            problemas.append("script: a página não usa nenhum")
        for nome in a:
            if nome == "style" or nome.startswith("on"):
                problemas.append(f"<{tag} {nome}>: estilo e evento não ficam no HTML")
        recurso = a.get("src") or (a.get("href") if tag == "link" and a.get("rel") in ("stylesheet", "icon") else None)
        if recurso:
            if re.match(r"(?:[a-z]+:|//)", recurso):
                problemas.append(f"recurso de fora: {recurso}")
            else:
                usados.add(local(recurso, f"<{tag}>"))
        if tag == "a":
            href = a.get("href", "")
            # Sai do site: outra aba. Navegação do próprio site: a mesma (pedido do João, 2027-01-02).
            if (a.get("target"), a.get("rel")) != (("_blank", "noopener") if href.startswith("https://") else (None, None)):
                problemas.append(f"aba errada no link (de fora abre em outra aba; do site, na mesma): {href}")
            if href.startswith("#"):
                if href[1:] not in pagina.ids:
                    problemas.append(f"seção que não existe: {href}")
            elif href.startswith(NO_REPOSITORIO):
                caminho = urllib.parse.unquote(href[len(NO_REPOSITORIO):]).partition("#")[0]
                if not os.path.exists(os.path.join(raiz, caminho)):
                    problemas.append(f"arquivo do repositório que não existe: {caminho}")
            elif not href.startswith("https://"):
                local(href, "<a>")
        if tag == "img" and ("alt" not in a or not a.get("width") or not a.get("height")):
            problemas.append(f"imagem sem alt, width ou height: {a.get('src')}")

    # Buscadores e redes sociais
    if [a.get("lang") for a in pagina.todas("html")] != [lingua]:
        problemas.append(f'esperado lang="{lingua}"')
    titulo, descricao = pagina.textos.get("title", ""), pagina.meta("description")
    if not 10 <= len(titulo) <= MAX_TITULO:
        problemas.append(f"título com {len(titulo)} letras (até {MAX_TITULO})")
    if not 70 <= len(descricao) <= MAX_DESCRICAO:
        problemas.append(f"descrição com {len(descricao)} letras (70 a {MAX_DESCRICAO})")
    if len(pagina.todas("h1")) != 1:
        problemas.append("esperado um h1")
    if [a.get("href") for a in pagina.todas("link", rel="canonical")] != [endereco] or pagina.meta("og:url") != endereco:
        problemas.append(f"canonical e og:url devem ser {endereco}")
    if {a.get("hreflang"): a.get("href") for a in pagina.todas("link", rel="alternate")} != IDIOMAS:
        problemas.append("os hreflang devem ser pt-BR, en e x-default, com os endereços certos")
    capa = pagina.meta("og:image")
    if not capa.startswith(BASE) or not os.path.isfile(os.path.join(raiz, "site", capa[len(BASE):])):
        problemas.append(f"og:image não existe no site: {capa}")
    try:
        dados = json.loads(pagina.textos.get("script", ""))
        if dados["@type"] != "SoftwareApplication" or dados["url"] != endereco or dados["image"] != capa:
            problemas.append("os dados estruturados não batem com a página (tipo, url ou imagem)")
    except (ValueError, KeyError) as erro:
        problemas.append(f"JSON dos dados estruturados: {erro}")
    return pagina, [f"{arquivo}: {p}" for p in problemas], usados


def conferir_css(raiz):
    css = re.sub(r"(?s)/\*.*?\*/", "", ler(raiz, "site/assets/site.css"))
    declaradas = set(re.findall(r"(--[\w-]+)\s*:", css + ler(raiz, "site/assets/tokens.css")))
    saida = [f"cor solta: {c}" for c in sorted(set(COR.findall(css)))]
    saida += [f"token que não existe: {v}" for v in sorted(set(re.findall(r"var\((--[\w-]+)", css)) - declaradas)]
    imagens = {f"site/assets/{i}" for i in re.findall(r"url\(([^)]+)\)", css)}
    saida += [f"imagem que não existe: {i}" for i in sorted(imagens) if not os.path.isfile(os.path.join(raiz, i))]
    return [f"site/assets/site.css: {p}" for p in saida], imagens


def erros(raiz=RAIZ):
    saida = []
    for arquivo, conteudo in derivados(raiz).items():
        caminho = os.path.join(raiz, arquivo)
        atual = ler(raiz, arquivo, "rb").replace(b"\r\n", b"\n") if os.path.isfile(caminho) else None
        if atual != conteudo.replace(b"\r\n", b"\n"):
            saida.append(f"{arquivo}: desatualizado; rode python tools/gerar_site.py")
    do_css, imagens = conferir_css(raiz)
    saida += do_css
    estruturas = []
    for arquivo, lingua, endereco in PAGINAS:
        pagina, problemas, usados = conferir_pagina(raiz, arquivo, lingua, endereco)
        saida += problemas
        estruturas.append(pagina.estrutura)
        peso = sum(os.path.getsize(p) for u in usados | imagens if os.path.isfile(p := os.path.join(raiz, u)))
        if peso > MAX_BYTES:
            saida.append(f"{arquivo}: a página pesa {peso // 1024} KB (até {MAX_BYTES // 1024})")
    if estruturas[0] != estruturas[1]:
        onde = next((i for i, (a, b) in enumerate(zip(*estruturas)) if a != b), min(map(len, estruturas)))
        saida.append(f"site: os dois idiomas não têm a mesma estrutura, a partir do elemento {onde + 1}: "
                     f"{estruturas[0][onde:onde + 1]} e {estruturas[1][onde:onde + 1]}")
    return saida


def main(argumentos):
    sys.stdout.reconfigure(encoding="utf-8")
    if argumentos not in ([], ["--check"]):
        print(__doc__)
        return 1
    if not argumentos:
        gravar()
    problemas = erros()
    print("\n".join(problemas) if problemas else "site: certo")
    return 1 if problemas else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
