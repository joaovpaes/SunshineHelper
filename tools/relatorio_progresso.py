#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Relatório de progresso do SunshineHelper (zero tokens: roda só na sua máquina).

Uso, na pasta do repositório (main baixado do GitHub, com ou sem .git):
    python tools/relatorio_progresso.py
Gera relatorio-progresso.log na raiz. É esse arquivo que você envia para análise.

Lê apenas arquivos que o projeto já mantém:
    docs/ESTADO.md                 seção "Agora"
    docs/plano/ROADMAP.md          coluna Status de cada ID
    docs/progresso/diario.log      1 linha por PR/sessão (o Claude acrescenta)
    docs/progresso/cota.log        (opcional) 1 linha por PR com modelo, esforço, tipo e cota antes/depois (fechar_pr.py)
    docs/progresso/problemas.log   1 linha por problema/tentativa (o Claude acrescenta)
    docs/progresso/ideias.log      1 linha por ideia ou mudança de status (o Claude acrescenta)
    docs/testes/INDICE.md          roteiros pendentes de teste no PC
    docs/adr/README.md             ADRs propostos
    git log (se houver .git)
Arquivo ausente vira aviso no relatório; o script nunca falha por isso.
"""
import datetime, os, re, subprocess, sys
from collections import Counter, OrderedDict

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SAIDA = os.path.join(RAIZ, "relatorio-progresso.log")
MAX_DIARIO, MAX_LINHA = 15, 220


def ler(rel):
    caminho = os.path.join(RAIZ, *rel.split("/"))
    try:
        with open(caminho, encoding="utf-8-sig") as f:
            return f.read().splitlines()
    except OSError:
        return None


def curto(txt):
    txt = " ".join(str(txt).split())
    return txt if len(txt) <= MAX_LINHA else txt[: MAX_LINHA - 3] + "..."


def campos(linha):
    return [c.strip() for c in linha.split("|")]


def secao(linhas, titulo):
    out, dentro = [], False
    for l in linhas:
        if l.startswith("## "):
            dentro = l[3:].strip().lower().startswith(titulo.lower())
            continue
        if dentro and l.strip():
            out.append(l.strip())
    return out


def tabelas(linhas):
    """Devolve dicionários de todas as tabelas markdown (cabeçalho -> valor)."""
    regs, cab = [], None
    for l in linhas:
        s = l.strip()
        if not s.startswith("|"):
            cab = None
            continue
        cel = [c.strip() for c in s.strip("|").split("|")]
        if cab is None:
            cab = [c.lower() for c in cel]
        elif not all(re.fullmatch(r":?-{2,}:?", c) for c in cel if c):
            regs.append(dict(zip(cab, cel)))
    return regs


def custo_por_pr(regs):
    """Linhas de texto: total, média, nº de PRs e nº com '?' por modelo+esforço e por tipo (colunas do cota.log)."""
    out = []
    for titulo, chave in (("modelo+esforço", lambda c: f"{c[5]}/{c[6]}"), ("tipo", lambda c: c[7])):
        grupos = OrderedDict()
        for c in regs:
            grupos.setdefault(chave(c), []).append(c[13])
        out.append(f"  por {titulo}:  PRs | total | média | com ?")
        for k, v in sorted(grupos.items()):
            ok = [int(x) for x in v if x.isdigit()]
            media = f"{sum(ok) / len(ok):.1f}" if ok else "?"
            out.append(f"    {k}: {len(v)} | {sum(ok)} | {media} | {len(v) - len(ok)}")
    return out


def git_log():
    if not os.path.isdir(os.path.join(RAIZ, ".git")):
        return None
    try:
        r = subprocess.run(["git", "-C", RAIZ, "log", "-10", "--date=short", "--pretty=%ad %h %s"],
                           capture_output=True, text=True, timeout=10)
        return r.stdout.splitlines() if r.returncode == 0 else None
    except (OSError, subprocess.SubprocessError):
        return None


def main():
    L, avisos = [], []
    agora = datetime.datetime.now().strftime("%Y-%m-%d %H:%M")
    L.append(f"RELATORIO DE PROGRESSO SUNSHINEHELPER | gerado {agora} | formato 1")
    L.append("=" * 78)

    estado = ler("docs/ESTADO.md")
    L.append("[ESTADO - AGORA]")
    if estado is None:
        avisos.append("docs/ESTADO.md ausente")
    else:
        for l in (secao(estado, "Agora") or estado[:8]):
            L.append("  " + curto(l.lstrip("-* ")))

    road = ler("docs/plano/ROADMAP.md")
    L.append("[ROADMAP]")
    if road is None:
        avisos.append("docs/plano/ROADMAP.md ausente")
    else:
        regs = [r for r in tabelas(road) if r.get("id") and r.get("status")]
        cont = Counter(r["status"].lower() for r in regs)
        L.append("  total " + str(len(regs)) + " | " + " | ".join(f"{k}: {v}" for k, v in sorted(cont.items())))
        for r in regs:
            if "andamento" in r["status"].lower():
                L.append(f"  em andamento: {r['id']} {curto(r.get('título', r.get('titulo', '')))}")

    diario = ler("docs/progresso/diario.log")
    L.append(f"[DIARIO - ultimas {MAX_DIARIO}]  data | ciclo | ID | status | PR | cota | obs | linhas | falhas CI | reversão")
    if diario is None:
        avisos.append("docs/progresso/diario.log ausente")
    else:
        ult = [l for l in diario if l.strip() and not l.startswith("#")][-MAX_DIARIO:]
        L += ["  " + curto(l) for l in ult] or ["  (vazio)"]
        ciclos = Counter(campos(l)[1] for l in diario if l.strip() and not l.startswith("#") and len(campos(l)) > 2)
        if ciclos:
            L.append("  PRs/sessões por ciclo: " + ", ".join(f"{c}={n}" for c, n in ciclos.items()))
        # Métricas de maturidade por ciclo (colunas 8 a 10, quando existirem)
        met = {}
        for l in diario:
            c = campos(l)
            if l.startswith("#") or len(c) < 10:
                continue
            m = met.setdefault(c[1], [0, 0, 0, 0, 0])  # PRs, soma linhas, soma falhas, grandes(>400), reversões
            if c[7].isdigit():
                m[0] += 1; m[1] += int(c[7]); m[3] += int(c[7]) > 400
                m[2] += int(c[8]) if c[8].isdigit() else 0
                m[4] += c[9] == "sim"
        if met:
            L.append("[MATURIDADE POR CICLO]  PRs | linhas/PR | falhas CI/PR | PRs >400 linhas | reversões")
            for ci, (n, li, fa, gr, rv) in met.items():
                if n:
                    L.append(f"  {ci}: {n} | {li // n} | {fa / n:.1f} | {gr} | {rv}")

    cota = ler("docs/progresso/cota.log")
    if cota is not None:  # opcional: o estudo de cota acabou (ADR 0055, adendo 3) e o arquivo só volta se alguém medir
        L.append("[CUSTO POR PR]  custo = pontos da janela de 5 h (1 ponto da semana ~ 8 da janela)")
        regs = [campos(l) for l in cota if l.strip() and not l.startswith("#")]
        regs = [c for c in regs if len(c) >= 14]
        if not regs:
            L.append("  (sem medições)")
        else:
            L += custo_por_pr(regs)

    prob = ler("docs/progresso/problemas.log")
    L.append("[PROBLEMAS EM ABERTO]  data | ID | status | tentativas | resumo | evidência")
    if prob is None:
        avisos.append("docs/progresso/problemas.log ausente")
    else:
        ultimo = OrderedDict()
        for l in prob:
            c = campos(l)
            if len(c) >= 5 and not l.startswith("#"):
                ultimo[(c[1], c[4][:40])] = l
        abertos = [l for l in ultimo.values() if campos(l)[2].lower() not in ("resolvido", "descartado")]
        L += ["  " + curto(l) for l in abertos] or ["  nenhum"]
        resolvidos = len(ultimo) - len(abertos)
        L.append(f"  resolvidos/descartados: {resolvidos}")

    ide = ler("docs/progresso/ideias.log")
    if ide is None:
        avisos.append("docs/progresso/ideias.log ausente")
    else:
        ult = OrderedDict()
        for l in ide:
            c = campos(l)
            if not l.startswith("#") and len(c) >= 6 and re.fullmatch(r"I\d+", c[1]):
                ult[c[1]] = c + [""] * (7 - len(c))
        cont = Counter(c[2] for c in ult.values())
        novas = [c for c in ult.values() if c[2] == "nova"]
        L.append(f"[IDEIAS - sem triagem: {len(novas)}]  " + " | ".join(f"{k}: {v}" for k, v in sorted(cont.items())))
        L += [f"  {c[1]} ({c[0]}, {c[3]}, marco {c[4]}): {curto(c[5])}" for c in novas[:10]] or ["  nenhuma"]
        if len(novas) > 10:
            L.append(f"  ... e mais {len(novas) - 10}")

    testes = ler("docs/testes/INDICE.md")
    L.append("[TESTES PENDENTES NO PC]")
    if testes is None:
        avisos.append("docs/testes/INDICE.md ausente")
    else:
        pend = [l for l in testes if l.startswith("| [") and ("| pendente |" in l or "| a confirmar |" in l)]
        L += ["  " + curto(l.strip("| ")) for l in pend] or ["  nenhum"]

    adr = ler("docs/adr/README.md")
    L.append("[ADRs PROPOSTOS]")
    if adr is None:
        avisos.append("docs/adr/README.md ausente")
    else:
        prop = [l for l in adr if "proposta" in l.lower() or "planejada" in l.lower()]
        L += ["  " + curto(l.strip("| ")) for l in prop] or ["  nenhum"]

    g = git_log()
    L.append("[GIT - ultimos commits]")
    L += ["  " + curto(l) for l in g] if g else ["  sem .git (zip do GitHub): ver diário"]

    L.append("[AVISOS]")
    L += ["  " + a for a in avisos] or ["  nenhum"]
    L.append("=" * 78)

    with open(SAIDA, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(L) + "\n")
    print("Relatório gerado:", SAIDA)
    return 0


if __name__ == "__main__":
    sys.exit(main())
