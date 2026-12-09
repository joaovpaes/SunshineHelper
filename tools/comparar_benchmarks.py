#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Compara os microbenchmarks com a linha de base e avisa se piorou mais de 10% (ROADMAP PF4, ADR 0043).

Uso (na raiz do repositório):
    python tools/comparar_benchmarks.py PASTA-DE-RESULTADOS [--base benchmarks/baseline.json] [--gravar]
PASTA-DE-RESULTADOS tem os *-report-full*.json do BenchmarkDotNet. Com --gravar, grava a linha de base nova.
Só avisa (a CI do fluxo semanal não falha por isso: o corredor compartilhado oscila). Código: 0 sempre, 2 sem resultado.
"""
import argparse, glob, json, os, sys

LIMITE = 0.10  # piora aceita antes do aviso


def ler(pasta):
    """Devolve {método: {"ns": média em ns, "bytes": alocação por operação}}."""
    medidas = {}
    for caminho in sorted(glob.glob(os.path.join(pasta, "*-report-full*.json"))):
        with open(caminho, encoding="utf-8") as f:
            for b in json.load(f).get("Benchmarks", []):
                medidas[b["Method"]] = {
                    "ns": round(b["Statistics"]["Mean"], 2),
                    "bytes": (b.get("Memory") or {}).get("BytesAllocatedPerOperation", 0),
                }
    return medidas


def comparar(atual, base):
    """Devolve (linhas da tabela, avisos)."""
    linhas, avisos = [], []
    for nome, m in atual.items():
        antes = base.get(nome)
        if not antes:
            linhas.append(f"| {nome} | {m['ns']:.1f} ns | — | sem base | {m['bytes']} B |")
            continue
        razao = round(m["ns"] / antes["ns"] - 1, 4) if antes["ns"] else 0.0
        pior = razao > LIMITE or m["bytes"] > antes["bytes"]
        linhas.append(f"| {nome} | {m['ns']:.1f} ns | {antes['ns']:.1f} ns | {razao:+.0%}{' PIOROU' if pior else ''} | {m['bytes']} B |")
        if razao > LIMITE:
            avisos.append(f"{nome}: {razao:+.0%} mais lento que a linha de base")
        if m["bytes"] > antes["bytes"]:
            avisos.append(f"{nome}: aloca {m['bytes']} B por chamada (base {antes['bytes']} B)")
    return linhas, avisos


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("resultados")
    ap.add_argument("--base", default=os.path.join("benchmarks", "baseline.json"))
    ap.add_argument("--gravar", action="store_true", help="grava a linha de base com este resultado")
    args = ap.parse_args(argv)

    atual = ler(args.resultados)
    if not atual:
        print("comparar_benchmarks: nenhum resultado encontrado.")
        return 2
    if args.gravar:
        with open(args.base, "w", encoding="utf-8") as f:
            json.dump(atual, f, indent=2, sort_keys=True)
            f.write("\n")
        print(f"Linha de base gravada em {args.base} ({len(atual)} medidas).")
        return 0

    try:
        with open(args.base, encoding="utf-8") as f:
            base = json.load(f)
    except (OSError, ValueError):
        base = {}
        print("Sem linha de base: rode com --gravar para criá-la.")
    linhas, avisos = comparar(atual, base)
    print("| Medida | Agora | Base | Diferença | Alocação |")
    print("|---|---|---|---|---|")
    print("\n".join(linhas))
    for aviso in avisos:
        print(f"::warning::{aviso}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
