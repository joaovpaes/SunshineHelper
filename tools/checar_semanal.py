#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Conferências do fluxo semanal (ADR 0036): interruptores vencidos e links relativos da documentação.

Uso (na raiz do repositório):
    python tools/checar_semanal.py
Interruptor vencido: linha de docs/interruptores.md que não está "removida" e cuja versão em "remover até" já saiu como
estável (etiqueta git vX.Y.Z). Links: só os relativos dos arquivos .md versionados (os externos não são visitados).
Só avisa: código de saída sempre 0.
"""
import os, re, subprocess, sys, urllib.parse

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
VERSAO = re.compile(r"v?(\d+)\.(\d+)(?:\.(\d+))?")
LINK = re.compile(r"\]\(\s*<?([^)>\s]+)>?(?:\s+\"[^\"]*\")?\s*\)")
MAXIMO = 30


def git(args):
    try:
        r = subprocess.run(["git", "-c", "core.quotepath=off"] + args, capture_output=True, text=True,
                           encoding="utf-8", timeout=60, cwd=RAIZ)
        return r.stdout.splitlines() if r.returncode == 0 else []
    except (OSError, subprocess.SubprocessError):
        return []


def versao(txt):
    m = VERSAO.search(txt)
    return tuple(int(g or 0) for g in m.groups()) if m else None


def vencidos():
    estaveis = [versao(t) for t in git(["tag", "--list", "v*"]) if re.fullmatch(r"v\d+\.\d+\.\d+", t)]
    ultima = max(estaveis, default=None)
    out = []
    with open(os.path.join(RAIZ, "docs", "interruptores.md"), encoding="utf-8-sig") as f:
        for linha in f:
            c = [x.strip() for x in linha.strip().strip("|").split("|")]
            if not linha.startswith("|") or len(c) < 6 or c[0].lower() == "chave" or set(c[0]) <= set("-: "):
                continue
            limite = versao(c[4])
            if ultima and limite and limite <= ultima and "removid" not in c[5].lower():
                out.append(f"{c[0]}: remover até {c[4]} (estável atual {'.'.join(map(str, ultima))})")
    return out


def links_quebrados():
    out = []
    for rel in git(["ls-files", "*.md"]):
        # Os blocos das skills são cópias fixas; os caminhos de exemplo neles não são links do repositório.
        if rel.startswith(".claude/"):
            continue
        cerca = False
        with open(os.path.join(RAIZ, rel), encoding="utf-8-sig") as f:
            for n, linha in enumerate(f, 1):
                if linha.lstrip().startswith(("```", "~~~")):
                    cerca = not cerca
                if cerca:
                    continue
                for alvo in LINK.findall(re.sub(r"`[^`]*`", "", linha)):
                    if re.match(r"^(#|[a-z][a-z0-9+.-]*:)", alvo, re.I):
                        continue
                    caminho = urllib.parse.unquote(alvo.split("#")[0].split("?")[0])
                    # "../../issues" e afins apontam para páginas do GitHub, não para arquivos.
                    if re.match(r"^\.\./\.\./(issues|releases|pull|actions|wiki|security|compare)", caminho):
                        continue
                    base = RAIZ if caminho.startswith("/") else os.path.join(RAIZ, os.path.dirname(rel))
                    if caminho and not os.path.exists(os.path.normpath(os.path.join(base, caminho.lstrip("/")))):
                        out.append(f"{rel}:{n} → {alvo}")
    return out


def bloco(titulo, itens):
    print(f"## {titulo}: {len(itens) or 'nenhum'}")
    for i in itens[:MAXIMO]:
        print(f"- {i}")
    if len(itens) > MAXIMO:
        print(f"- ... e mais {len(itens) - MAXIMO}")


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    bloco("Interruptores vencidos", vencidos())
    bloco("Links quebrados na documentação", links_quebrados())
