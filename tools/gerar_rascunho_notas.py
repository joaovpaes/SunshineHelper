#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Rascunho das notas de versão a partir do diário (ROADMAP E49, ADR 0055).

Uso (na raiz do repositório):
    python tools/gerar_rascunho_notas.py vX.Y.0-preview.N [--desde ETIQUETA] [--saida CAMINHO] [--stdout]

Lê as linhas novas de docs/progresso/diario.log desde a etiqueta anterior (por padrão a última etiqueta do git; o diário só
cresce, então vale o que passou do número de linhas que ele tinha naquela etiqueta). Entram os IDs com status feito,
mesclado ou testado no PC (a última linha de cada ID vale); a descrição vem do ROADMAP (ou da obs do diário).
Grava docs/releases/<etiqueta>.md com ## English e ## Português, a lista em "O que mudou" e o resto do modelo
(_modelo.md). Cada trecho que o Claude precisa reescrever para o usuário leva o marcador TODO(E49); a lista de publicação
(checar_publicacao.py) barra notas que ainda o tenham. Não sobrescreve notas existentes.
Código: 0 gerou, 1 erro de uso ou notas já existem.
"""
import argparse, os, re, subprocess, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DIARIO = "docs/progresso/diario.log"
ROADMAP = os.path.join(RAIZ, "docs", "plano", "ROADMAP.md")
HISTORICO = os.path.join(RAIZ, "docs", "historico")
MODELO = os.path.join(RAIZ, "docs", "releases", "_modelo.md")
MARCA = "TODO(E49)"
PRONTO = ("feito", "mesclado", "testado no pc")


def itens_do_ciclo(texto, desde_linha):
    """IDs prontos nas linhas depois de `desde_linha`, na ordem da primeira vez que aparecem; vale a última linha do ID."""
    ultimo, ordem = {}, []
    for i, linha in enumerate(texto.splitlines()):
        if i < desde_linha or not linha.strip() or linha.startswith("#"):
            continue
        c = [p.strip() for p in linha.split("|")]
        if len(c) < 7:
            continue
        id_, status, pr, obs = c[2], c[3].lower(), c[4], c[6]
        if id_.upper().startswith("PREVIEW") or id_ in ("A1-A10",):
            continue
        if id_ not in ultimo:
            ordem.append(id_)
        ultimo[id_] = {"id": id_, "status": status, "pr": pr, "obs": obs}
    return [ultimo[i] for i in ordem if ultimo[i]["status"] in PRONTO]


def descricoes(roadmap):
    """{ID: descrição} das linhas da tabela do ROADMAP."""
    d = {}
    for linha in roadmap.splitlines():
        c = [p.strip() for p in linha.strip().strip("|").split("|")]
        if len(c) >= 2 and re.match(r"^[A-Z][A-Za-z0-9-]*$", c[0]) and not c[0].startswith("ID"):
            d[c[0]] = c[1]
    return d


def descricoes_de_todos():
    """As do ROADMAP e as dos itens feitos, que saem dele para docs/historico/ROADMAP-*.md; vale a do ROADMAP."""
    d = {}
    antigos = sorted(n for n in os.listdir(HISTORICO) if n.startswith("ROADMAP-"))
    for caminho in [*(os.path.join(HISTORICO, n) for n in antigos), ROADMAP]:
        with open(caminho, encoding="utf-8-sig") as f:
            d.update(descricoes(f.read()))
    return d


def tipo(id_):
    return "Fixed" if re.match(r"^(F|D)-", id_) else "New"


def _limpa(t, n=220):
    t = " ".join(t.replace("**", "").split())
    return t if len(t) <= n else t[: n - 1].rstrip() + "…"


def _bullets(itens, desc, en):
    rot_en = {"New": "New", "Fixed": "Fixed"}
    rot_pt = {"New": "Novo", "Fixed": "Corrigido"}
    if not itens:
        return f"- {MARCA}: nenhum item pronto no diário desde a versão anterior.\n"
    out = []
    for it in itens:
        txt = _limpa(desc.get(it["id"]) or it["obs"] or "sem descrição")
        pr = f" ({it['pr']})" if it["pr"].startswith("#") else ""
        rot = rot_en[tipo(it["id"])] if en else rot_pt[tipo(it["id"])]
        aviso = "reescreva em inglês, do ponto de vista de quem usa" if en else "reescreva do ponto de vista de quem usa"
        out.append(f"- **{rot}:** [{it['id']}]{pr} {txt} {MARCA}: {aviso}.")
    return "\n".join(out) + "\n"


def rascunho(tag, itens, desc, modelo=None):
    """Notas completas: o modelo do repositório com a seção 'O que mudou' preenchida pelo diário."""
    if modelo is None:
        with open(MODELO, encoding="utf-8-sig") as f:
            modelo = f.read()
    partes = re.split(r"(?m)^(?=## Português)", modelo, maxsplit=1)
    en, pt = partes[0], partes[1]
    en = re.sub(r"(?s)### What changed\n.*?(?=\n### )", "### What changed\n" + _bullets(itens, desc, True), en, count=1)
    pt = re.sub(r"(?s)### O que mudou\n.*?(?=\n### )", "### O que mudou\n" + _bullets(itens, desc, False), pt, count=1)
    topo = f"<!-- {tag}: rascunho gerado por tools/gerar_rascunho_notas.py. Revise tudo e apague os marcadores {MARCA}. -->\n\n"
    en = en.replace("**Summary:**", f"**Summary:** {MARCA}", 1)
    pt = pt.replace("**Resumo:**", f"**Resumo:** {MARCA}", 1)
    return topo + en + pt


def _git(args):
    r = subprocess.run(["git", *args], cwd=RAIZ, capture_output=True, text=True, encoding="utf-8")
    return r.stdout if r.returncode == 0 else None


def linhas_na_etiqueta(etiqueta):
    antigo = _git(["show", f"{etiqueta}:{DIARIO}"])
    return len(antigo.splitlines()) if antigo is not None else 0


def main(argv):
    ap = argparse.ArgumentParser(description="Rascunho das notas de versão a partir do diário")
    ap.add_argument("etiqueta")
    ap.add_argument("--desde", help="etiqueta anterior (padrão: a última do git)")
    ap.add_argument("--saida")
    ap.add_argument("--stdout", action="store_true")
    a = ap.parse_args(argv)
    if not re.match(r"^v\d+\.\d+\.\d+(-(preview|rc)\.\d+)?$", a.etiqueta):
        print(f"etiqueta '{a.etiqueta}' fora do padrão (vX.Y.Z, vX.Y.Z-preview.N ou vX.Y.Z-rc.N)"); return 1
    base = a.desde or (_git(["describe", "--tags", "--abbrev=0"]) or "").strip()
    desde = linhas_na_etiqueta(base) if base else 0
    with open(os.path.join(RAIZ, DIARIO), encoding="utf-8-sig") as f:
        diario = f.read()
    mapa = descricoes_de_todos()
    itens = itens_do_ciclo(diario, desde)
    txt = rascunho(a.etiqueta, itens, mapa)
    if a.stdout:
        sys.stdout.reconfigure(encoding="utf-8"); print(txt); return 0
    saida = a.saida or os.path.join(RAIZ, "docs", "releases", a.etiqueta + ".md")
    if os.path.exists(saida):
        print(f"já existe: {saida} (não sobrescrevo)"); return 1
    with open(saida, "w", encoding="utf-8", newline="\n") as f:
        f.write(txt)
    print(f"{saida}: {len(itens)} item(ns) desde {base or 'o começo'}; reveja e apague os {MARCA}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
