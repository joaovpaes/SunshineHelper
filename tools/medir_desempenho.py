#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Tempos de aplicar o perfil e de abrir o overlay, lidos do app.log (ROADMAP PF0, ADR 0043).

Uso (na raiz do repositório):
    python tools/medir_desempenho.py [caminho-do-app.log] [--versao 0.1.0-preview.20]
Sem caminho, lê %LOCALAPPDATA%/SunshineHelper/logs/app.log. Só lê, e só imprime números e a versão (P11).
Abrir o overlay = da linha "combo 'overlay' fired" até "overlay: opened" (aproxima "janela visível").
Código: 0 mediu; 1 sem dados; 2 log não encontrado.
"""
import argparse, datetime, math, os, re, statistics, sys

LINHA = re.compile(r"^\ufeff?(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) \[\w+\] (.*)")
VERSAO = re.compile(r"app: started: version ([^,+\s]+)")
APLICAR = re.compile(r"orchestrator: apply done in (\d+) ms")
COMBO = "controller: combo 'overlay' fired"
ABERTO = "overlay: opened"
# Acima disto a linha "opened" não é a resposta daquele combo.
LIMITE_OVERLAY_MS = 5000

ORCAMENTO_MS = {"aplicar o perfil": 10000, "abrir o overlay": 150}


def medir(linhas):
    """Devolve {medida: [(versão, ms), ...]} a partir das linhas do log."""
    medidas = {nome: [] for nome in ORCAMENTO_MS}
    versao, combo = "?", None
    for linha in linhas:
        m = LINHA.match(linha)
        if not m:
            continue
        quando = datetime.datetime.strptime(m[1], "%Y-%m-%d %H:%M:%S.%f")
        texto = m[2]
        inicio = VERSAO.search(texto)
        if inicio:
            versao, combo = inicio[1], None
        aplicar = APLICAR.search(texto)
        if aplicar:
            medidas["aplicar o perfil"].append((versao, int(aplicar[1])))
        if texto.startswith(COMBO):
            combo = quando
        elif texto.startswith(ABERTO) and combo:
            ms = round((quando - combo).total_seconds() * 1000)
            if 0 <= ms < LIMITE_OVERLAY_MS:
                medidas["abrir o overlay"].append((versao, ms))
            combo = None
    return medidas


def resumir(valores):
    """Quantidade, mediana, p95 (posição mais próxima) e máximo."""
    ordem = sorted(valores)
    p95 = ordem[math.ceil(0.95 * len(ordem)) - 1]
    return len(ordem), round(statistics.median(ordem)), p95, ordem[-1]


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    padrao = os.path.join(os.environ.get("LOCALAPPDATA", ""), "SunshineHelper", "logs", "app.log")
    ap.add_argument("log", nargs="?", default=padrao)
    ap.add_argument("--versao", help="só as medidas desta versão do app")
    args = ap.parse_args(argv)
    try:
        with open(args.log, encoding="utf-8", errors="replace") as f:
            medidas = medir(f)
    except OSError:
        print("medir_desempenho: app.log não encontrado.")
        return 2

    achou = False
    print("| Medida | Vezes | Mediana | p95 | Máximo | Orçamento (p95) |")
    print("|---|---|---|---|---|---|")
    for nome, pares in medidas.items():
        valores = [ms for v, ms in pares if args.versao in (None, v)]
        if not valores:
            continue
        achou = True
        n, mediana, p95, maximo = resumir(valores)
        limite = ORCAMENTO_MS[nome]
        situacao = "dentro" if p95 < limite else "FORA"
        print(f"| {nome.capitalize()} | {n} | {mediana} ms | {p95} ms | {maximo} ms | < {limite} ms: {situacao} |")
    if not achou:
        print("medir_desempenho: nenhuma medida no log.")
        return 1
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
