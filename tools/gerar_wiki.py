#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Gera as páginas da wiki do GitHub a partir de docs/wiki/ (ROADMAP E36, adendo do ADR 0036).

Uso (na raiz do repositório):
    python tools/gerar_wiki.py --check     só confere (o test_gerar_wiki.py faz o mesmo na CI)
    python tools/gerar_wiki.py PASTA       confere e grava as páginas prontas em PASTA (o fluxo wiki-sync publica)

A fonte é uma só: a wiki nunca é editada à mão. Em docs/wiki/ os links são os do repositório ("Install.md#parte",
"../ajuste-por-jogo.md"), que também funcionam ao ler o arquivo no GitHub; aqui eles viram os da wiki.
Toda página existe em inglês e em português (P9), com as mesmas seções. Os guias bilíngues de docs/ (GUIAS) viram duas
páginas, sem cópia do texto. O menu, o rodapé e a troca de língua são gerados.
Código: 0 certo; 1 página, link, seção ou tradução errada.
"""
import glob, os, posixpath, re, shutil, sys, urllib.parse

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
REPOSITORIO = "https://github.com/joaovpaes/GameStreamingHelper"
PASTA = "docs/wiki"
# (inglês, português), na ordem do menu. O nome do arquivo é o título e o endereço da página: em português, um que não
# precise de acento.
PARES = (
    ("Home", "Comece-aqui"),
    ("Install-and-first-steps", "Instalar-e-primeiros-passos"),
    ("Profiles-and-overlay", "Perfis-e-overlay"),
    ("Download-update-and-test", "Baixar-atualizar-e-testar"),
    ("If-the-PC-shuts-down", "Se-o-PC-desligar"),
    ("Troubleshooting-and-FAQ", "Problemas-e-perguntas"),
    ("10-minute-test", "Teste-de-10-minutos"),
)
# (arquivo, inglês, português): o português vem primeiro no arquivo e o inglês começa no segundo título "# ".
GUIAS = (
    ("docs/ajuste-por-jogo.md", "Per-game-tuning", "Ajuste-por-jogo"),
    ("docs/guia-playnite.md", "Playnite-guide", "Guia-do-Playnite"),
)
# Onde o repositório aponta para a wiki: mudar o nome de uma página reprova o PR que esquecer um destes.
DE_FORA = ("README.md", "site/*.html", "site/en/*.html", "docs/preview-como-usar.md", ".github/ISSUE_TEMPLATE/*.yml", "src/GameStreamingHelper.App/Localization/*.xaml")
PARA_A_WIKI = re.compile(re.escape(REPOSITORIO) + r"/wiki/([\w-]+)(?:#([\w%-]+))?")
# O app guarda só o nome da página, um por idioma (chaves "Guide.<guia>.Page" dos textos).
NO_APP = re.compile(r'x:Key="Guide\.\w+\.Page">([^<]*)<()')
LINK = re.compile(r"(\]\(\s*)([^)\s]+)((?:\s+\"[^\"]*\")?\s*\))")
TITULO = re.compile(r"^(#{1,6})\s+(.+?)\s*#*\s*$")
EXTERNO = re.compile(r"^[a-z][a-z0-9+.-]*:", re.I)


def linhas_de_texto(texto):
    """(linha, é texto?): False dentro de um bloco de código."""
    cerca = False
    for linha in texto.split("\n"):
        marca = linha.lstrip().startswith(("```", "~~~"))
        yield linha, not (cerca or marca)
        cerca ^= marca


def titulos(texto):
    return [m.groups() for linha, vale in linhas_de_texto(texto) if vale and (m := TITULO.match(linha))]


def ancora(titulo):
    """O endereço de uma seção, como o GitHub monta: minúsculas, sem pontuação, hífen no lugar do espaço."""
    titulo = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", titulo)
    return re.sub(r"[^\w\- ]", "", titulo.strip().lower()).replace(" ", "-")


def ancoras(texto):
    vistas, saida = {}, set()
    for _, titulo in titulos(texto):
        a = ancora(titulo)
        n = vistas.get(a, 0)
        vistas[a] = n + 1
        saida.add(f"{a}-{n}" if n else a)
    return saida


def trocar_links(texto, trocar):
    """Aplica `trocar` ao alvo de cada link, menos em código (bloco ou entre crases)."""
    saida = []
    for linha, vale in linhas_de_texto(texto):
        if vale:
            partes = re.split(r"(`[^`]*`)", linha)
            # Um link pode ter código no texto: a parte entre crases não muda, e o "](alvo)" fica na parte seguinte.
            linha = "".join(p if i % 2 else LINK.sub(lambda m: m[1] + trocar(m[2]) + m[3], p) for i, p in enumerate(partes))
        saida.append(linha)
    return "\n".join(saida)


def nome(pagina):
    return pagina.replace("-", " ")


class Wiki:
    def __init__(self, raiz=RAIZ, pares=PARES, guias=GUIAS):
        self.raiz, self.pares, self.guias = raiz, pares, guias
        self.problemas = []
        # página -> (texto, arquivo de onde veio, língua)
        self.fontes = {}
        for par in pares:
            for lingua, pagina in enumerate(par):
                self.carregar(pagina, lingua)
        for arquivo, ingles, portugues in guias:
            partes = re.split(r"(?m)^(?=# )", self.ler(arquivo) or "")[1:]
            if len(partes) != 2:
                self.problemas.append(f"{arquivo}: esperados dois títulos '# ' (português e inglês), achei {len(partes)}")
                continue
            self.fontes[portugues] = (re.sub(r"\n---\s*\Z", "\n", partes[0]), arquivo, 1)
            self.fontes[ingles] = (partes[1], arquivo, 0)
        self.traducao = {a: b for par in [*pares, *(g[1:] for g in guias)] for a, b in (par, par[::-1])}

    def ler(self, arquivo):
        try:
            with open(os.path.join(self.raiz, arquivo), encoding="utf-8-sig") as f:
                return f.read()
        except OSError:
            return None

    def carregar(self, pagina, lingua):
        arquivo = f"{PASTA}/{pagina}.md"
        texto = self.ler(arquivo)
        if texto is None:
            self.problemas.append(f"{arquivo}: a página está na lista e não existe")
        else:
            self.fontes[pagina] = (texto, arquivo, lingua)

    def alvo(self, pagina, link):
        """O link da página pronta e o problema dele (ou None)."""
        texto, arquivo, lingua = self.fontes[pagina]
        erro = lambda motivo: f"{arquivo}: {motivo}: {link}"
        inicio = REPOSITORIO + "/blob/main/"
        if link.startswith(inicio):
            caminho = link[len(inicio):]
        elif EXTERNO.match(link):
            return link, None
        elif link.startswith("#"):
            return link, None if urllib.parse.unquote(link[1:]) in ancoras(texto) else erro("seção que não existe")
        else:
            caminho = posixpath.normpath(posixpath.join(posixpath.dirname(arquivo), link))
        caminho, _, secao = caminho.partition("#")
        caminho, secao = urllib.parse.unquote(caminho), urllib.parse.unquote(secao)
        destino = next((p for p, (_, a, l) in self.fontes.items()
                        if a == caminho and (l == lingua or a.startswith(PASTA + "/"))), None)
        if destino:
            conteudo, novo = self.fontes[destino][0], destino
        else:
            if not os.path.exists(os.path.join(self.raiz, caminho)):
                return link, erro("arquivo que não existe")
            conteudo = self.ler(caminho) if caminho.endswith(".md") else ""
            novo = inicio + urllib.parse.quote(caminho)
        if secao and secao not in ancoras(conteudo or ""):
            return link, erro("seção que não existe")
        return novo + (f"#{secao}" if secao else ""), None

    def erros(self):
        saida = list(self.problemas)
        conhecidas = {f"{p}.md" for par in self.pares for p in par}
        pasta = os.path.join(self.raiz, PASTA)
        soltas = set(os.listdir(pasta)) - conhecidas if os.path.isdir(pasta) else set()
        saida += [f"{PASTA}/{s}: fora da lista PARES do tools/gerar_wiki.py" for s in sorted(soltas)]
        for a, b in self.pares:
            if a in self.fontes and b in self.fontes:
                niveis = [[len(n) for n, _ in titulos(self.fontes[p][0])] for p in (a, b)]
                if niveis[0] != niveis[1]:
                    saida.append(f"{PASTA}: {a}.md e {b}.md não têm as mesmas seções")
        for pagina, (texto, _, _) in self.fontes.items():
            def conferir(link):
                erro = self.alvo(pagina, link)[1]
                if erro:
                    saida.append(erro)
                return link
            trocar_links(texto, conferir)
        return saida + self.erros_de_fora()

    def erros_de_fora(self):
        saida = []
        for padrao in DE_FORA:
            for arquivo in sorted(glob.glob(padrao, root_dir=self.raiz)):
                arquivo = arquivo.replace(os.sep, "/")
                texto = self.ler(arquivo) or ""
                for pagina, secao in PARA_A_WIKI.findall(texto) + NO_APP.findall(texto):
                    secao = urllib.parse.unquote(secao)
                    if pagina not in self.fontes:
                        saida.append(f"{arquivo}: página da wiki que não existe: {pagina}")
                    elif secao and secao not in ancoras(self.fontes[pagina][0]):
                        saida.append(f"{arquivo}: seção da wiki que não existe: {pagina}#{secao}")
        return saida

    def menu(self):
        partes = []
        for lingua, titulo in enumerate(("English", "Português")):
            paginas = [par[lingua] for par in self.pares] + [g[1 + lingua] for g in self.guias]
            partes.append(f"**{titulo}**\n\n" + "\n".join(f"- [{nome(p)}]({p})" for p in paginas))
        return "\n\n".join(partes) + "\n"

    def paginas(self):
        """{arquivo da wiki: texto pronto}."""
        saida = {}
        for pagina, (texto, _, lingua) in self.fontes.items():
            corpo = re.sub(r"\A\s*# .*\n+", "", texto)  # a wiki já mostra o nome da página como título
            outra = self.traducao[pagina]
            troca = f"🇧🇷 [Leia em português]({outra})" if lingua == 0 else f"🇺🇸 [Read in English]({outra})"
            corpo = trocar_links(corpo, lambda link: self.alvo(pagina, link)[0])
            saida[f"{pagina}.md"] = f"{troca}\n\n{corpo.strip()}\n"
        saida["_Sidebar.md"] = self.menu()
        saida["_Footer.md"] = (
            f"Generated from [docs/wiki]({REPOSITORIO}/tree/main/{PASTA}): edits made here are replaced. Found a mistake? "
            f"[Open an issue]({REPOSITORIO}/issues/new/choose).\n\n"
            f"Gerada de [docs/wiki]({REPOSITORIO}/tree/main/{PASTA}): o que for editado aqui é substituído. Achou um erro? "
            f"[Abra uma issue]({REPOSITORIO}/issues/new/choose).\n")
        return saida

    def gravar(self, destino):
        shutil.rmtree(destino, ignore_errors=True)
        os.makedirs(destino)
        for arquivo, texto in self.paginas().items():
            with open(os.path.join(destino, arquivo), "w", encoding="utf-8", newline="\n") as f:
                f.write(texto)


def main(args):
    if len(args) != 1 or args[0] in ("-h", "--help"):
        print(__doc__)
        return 1
    wiki = Wiki()
    erros = wiki.erros()
    for e in erros:
        print(e)
    if erros:
        return 1
    if args[0] != "--check":
        wiki.gravar(args[0])
    print(f"wiki: {len(wiki.fontes)} páginas certas")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main(sys.argv[1:]))
