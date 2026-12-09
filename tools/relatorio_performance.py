#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Seção PERFORMANCE do relatório semanal e portão da candidata (ROADMAP PF5, ADR 0043).

Uso (na raiz do repositório):
    python tools/relatorio_performance.py PASTA-DE-RESULTADOS [--base benchmarks/baseline.json]
        [--anterior performance-anterior.json] [--saida performance.json]
    python tools/relatorio_performance.py --ler performance.json     (só imprime o veredito; código 1 se FORA)

Junta os microbenchmarks do fluxo semanal (PF4): contra a linha de base (aviso acima de 10% ou alocação nova) e contra
a semana anterior (tendência). Grava o veredito em JSON, que a lista de publicação (checar_publicacao.py) lê para
barrar a candidata fora do orçamento. Só avisa: o corredor compartilhado oscila, então a CI semanal não falha.
Código: 0 mediu, 1 (--ler) fora do orçamento, 2 sem resultado.
"""
import argparse, datetime, json, os, sys

import comparar_benchmarks as cb


def tendencia(atual, anterior):
    """Variação de cada medida contra a semana anterior: {método: fração} (só as que existem nas duas)."""
    out = {}
    for nome, m in atual.items():
        antes = anterior.get(nome)
        if antes and antes["ns"]:
            out[nome] = round(m["ns"] / antes["ns"] - 1, 4)
    return out


def montar(atual, base, anterior, hoje=None):
    """Devolve (veredito, texto em markdown). Veredito: dicionário que vai para o JSON."""
    _, avisos = cb.comparar(atual, base)
    variacao = tendencia(atual, anterior)
    veredito = {
        "data": (hoje or datetime.date.today()).isoformat(),
        "status": "fora" if avisos else "dentro",
        "avisos": avisos,
        "medidas": atual,
    }
    linhas = ["## PERFORMANCE", "",
              f"Veredito: **{'FORA do orçamento' if avisos else 'dentro do orçamento'}** "
              f"({len(atual)} microbenchmarks; limite: +{cb.LIMITE:.0%} contra a linha de base, nenhuma alocação nova).", "",
              "| Medida | Agora | Base | Contra a base | Semana anterior | Alocação |", "|---|---|---|---|---|---|"]
    for nome, m in sorted(atual.items()):
        antes = base.get(nome)
        contra_base = f"{m['ns'] / antes['ns'] - 1:+.0%}" if antes and antes["ns"] else "sem base"
        semana = f"{variacao[nome]:+.0%}" if nome in variacao else "—"
        linhas.append(f"| {nome} | {m['ns']:.1f} ns | {antes['ns']:.1f} ns | {contra_base} | {semana} | {m['bytes']} B |"
                      if antes else f"| {nome} | {m['ns']:.1f} ns | — | {contra_base} | {semana} | {m['bytes']} B |")
    if not anterior:
        linhas += ["", "Sem semana anterior para comparar (primeira medição ou o artefato expirou)."]
    if not base:
        linhas += ["", "Sem linha de base: rode `tools/comparar_benchmarks.py --gravar` com o artefato desta semana."]
    linhas += [""] + [f"- ⚠️ {a}" for a in avisos]
    return veredito, "\n".join(linhas)


def carregar(caminho):
    try:
        with open(caminho, encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return None


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("resultados", nargs="?")
    ap.add_argument("--base", default=os.path.join("benchmarks", "baseline.json"))
    ap.add_argument("--anterior", help="performance.json da semana anterior (opcional)")
    ap.add_argument("--saida", default="performance.json")
    ap.add_argument("--ler", help="lê um performance.json e imprime o veredito")
    args = ap.parse_args(argv)

    if args.ler:
        v = carregar(args.ler)
        if not v or "status" not in v:
            print("relatorio_performance: veredito ilegível.")
            return 2
        print(f"PERFORMANCE {v['data']}: {v['status']} do orçamento" + "".join(f"\n  - {a}" for a in v.get("avisos", [])))
        return 1 if v["status"] == "fora" else 0

    if not args.resultados:
        ap.error("informe a pasta de resultados ou --ler")
    atual = cb.ler(args.resultados)
    if not atual:
        print("relatorio_performance: nenhum resultado encontrado.")
        return 2
    base = carregar(args.base) or {}
    anterior = ((carregar(args.anterior) or {}).get("medidas") or {}) if args.anterior else {}
    veredito, texto = montar(atual, base, anterior)
    with open(args.saida, "w", encoding="utf-8") as f:
        json.dump(veredito, f, indent=2, sort_keys=True)
        f.write("\n")
    print(texto)
    for aviso in veredito["avisos"]:
        print(f"::warning::{aviso}")
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
