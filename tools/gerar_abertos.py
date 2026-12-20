#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Gera docs/progresso/ABERTOS.md: os problemas em aberto do problemas.log (ROADMAP DOC2, zero tokens).

Uso: `python tools/gerar_indices.py` reescreve este arquivo junto com os outros índices (com --check, só confere);
`python tools/fechar_pr.py problema ...` também o reescreve. Vale a última linha de cada ID.
"""
import os, re

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PROBLEMAS = os.path.join(RAIZ, "docs", "progresso", "problemas.log")
ABERTOS = os.path.join(RAIZ, "docs", "progresso", "ABERTOS.md")
FECHADO = ("resolvido", "descartado")
MAX_RESUMO, MAX_EVIDENCIA = 200, 100


def curto(texto, maximo):
    texto = " ".join(texto.split())
    return texto if len(texto) <= maximo else texto[: maximo - 1].rstrip() + "…"


def abertos(log):
    """[(ID, aberto desde, última linha, nº de registros, resumo, evidência)], do mais antigo ao mais novo.

    "Aberto desde" é a primeira linha depois do último fechamento: um problema reaberto conta de novo.
    """
    vivos = {}
    for linha in log.splitlines():
        if not linha.strip() or linha.startswith("#"):
            continue
        c = [x.strip() for x in re.split(r"\s\|\s", linha)]
        if len(c) < 5:
            continue
        data, id_, situacao, resumo = c[0], c[1], c[2].lower(), c[4]
        if situacao in FECHADO:
            vivos.pop(id_, None)
            continue
        antes = vivos.get(id_)
        desde, registros = (antes[1], antes[3] + 1) if antes else (data, 1)
        vivos[id_] = (id_, desde, data, registros, resumo, c[5] if len(c) > 5 else "-")
    return sorted(vivos.values(), key=lambda v: (v[1], v[0]))


def texto(log):
    itens = abertos(log)
    linhas = [f"| {i} | {desde} | {ultima} | {n} | {curto(r, MAX_RESUMO).replace('|', '/')} | "
              f"{curto(e, MAX_EVIDENCIA).replace('|', '/')} |" for i, desde, ultima, n, r, e in itens]
    return "\n".join([
        "# Problemas em aberto",
        "",
        "Gerado do `problemas.log` por `python tools/gerar_indices.py`: não edite à mão. Aqui vai só o último registro de",
        "cada ID; a história inteira está no log.",
        "",
        f"**Em aberto: {len(itens)}**",
        "",
        "| ID | Aberto desde | Último registro | Registros | Resumo | Evidência |",
        "|---|---|---|---|---|---|",
        *linhas,
    ]) + "\n"


def ler_log():
    with open(PROBLEMAS, encoding="utf-8-sig") as f:
        return f.read()


def gravar():
    with open(ABERTOS, "w", encoding="utf-8", newline="\n") as f:
        f.write(texto(ler_log()))
