#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Passagem de bastão sem gastar tokens: atualiza o ROADMAP e os logs de progresso com um único comando.

Uso (na raiz do repositório):
    python tools/fechar_pr.py inicio ID --modelo sonnet|opus|haiku --esforco baixo|medio|alto --tipo TIPO --semana 60 --janela 6
    python tools/fechar_pr.py ID STATUS [--pr 123] [--semana 61] [--janela 14] [--reinicio sim] [--obs "texto curto"]
    python tools/fechar_pr.py ID STATUS [--pr 123] [--cota 40%] [--obs "texto curto"]      (forma antiga, ainda aceita)
    python tools/fechar_pr.py problema ID aberto|resolvido|descartado TENTATIVAS "resumo" [--evidencia "onde"]
    python tools/fechar_pr.py ideia "resumo" [--origem usuario|claude|teste|copilot] [--marco 0.3]
    python tools/fechar_pr.py ideias                      (lista as ideias sem triagem; no máximo 10 linhas)
    python tools/fechar_pr.py ideia-status I7 aceita|depois|descartada|fora-do-escopo [--destino E41] [--marco 0.3]

Métricas (automáticas quando o GitHub CLI está disponível e --pr foi informado): linhas alteradas fora de testes,
execuções da CI que falharam no PR e se o PR é uma reversão. Sem gh, grava "-" e segue.

Medição de cota por PR (ADR 0055, adendo 2): `inicio` grava a medição pendente em docs/progresso/.cota-pendente.json
(fora do git). Ao fechar com --semana e --janela, a linha completa vai para docs/progresso/cota.log (só acréscimo) e o
pendente é apagado. TIPO: codigo | correcao | investigacao | testes | docs | release. Sem início pendente, os campos de
início ficam "?". Janela que reiniciou no meio: --reinicio sim (custo = (100 - janela_ini) + janela_fim).

Exemplos:
    python tools/fechar_pr.py inicio A9 --modelo sonnet --esforco medio --tipo codigo --semana 60 --janela 6
    python tools/fechar_pr.py A9 feito --pr 336 --semana 61 --janela 14
    python tools/fechar_pr.py Q0 feito --pr 171 --cota 35% --obs "log por abertura do overlay"
    python tools/fechar_pr.py problema Q2 aberto 2 "jogo admin não congela" --evidencia "app.log pause:"
    python tools/fechar_pr.py ideia "atalho para trocar de perfil no overlay" --origem usuario --marco 0.3
    python tools/fechar_pr.py ideia-status I1 aceita --destino E41 --marco 0.3

Ideias (docs/progresso/ideias.log, só acréscimo): cada mudança de status é uma linha nova; vale a última linha de cada ID.
Status: nova | aceita | depois | descartada | fora-do-escopo. Ideia aceita ganha um ID no ROADMAP (destino).

STATUS aceitos: a fazer | em andamento | feito | testado no PC
O ciclo é lido de docs/ESTADO.md (linha "Ciclo: C1 ..."). Nada é lido além disso; saída de 1 a 3 linhas.
"""
import argparse, datetime, json, os, re, subprocess, sys

import gerar_abertos

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
ROADMAP = os.path.join(RAIZ, "docs", "plano", "ROADMAP.md")
ESTADO = os.path.join(RAIZ, "docs", "ESTADO.md")
DIARIO = os.path.join(RAIZ, "docs", "progresso", "diario.log")
PROBLEMAS = os.path.join(RAIZ, "docs", "progresso", "problemas.log")
IDEIAS = os.path.join(RAIZ, "docs", "progresso", "ideias.log")
COTA = os.path.join(RAIZ, "docs", "progresso", "cota.log")
PENDENTE = os.path.join(RAIZ, "docs", "progresso", ".cota-pendente.json")
COTA_CAB = ("# data | hora | ciclo | ID | PR | modelo | esforço | tipo | semana_ini | semana_fim | janela_ini | janela_fim"
            " | reinicio_janela | custo_janela | obs")
MODELOS = ["sonnet", "opus", "haiku"]
ESFORCOS = ["baixo", "medio", "alto"]
TIPOS = ["codigo", "correcao", "investigacao", "testes", "docs", "release"]
IDEIA_STATUS = ["nova", "aceita", "depois", "descartada", "fora-do-escopo"]
IDEIA_CAB = "# data | ID | status | origem | marco | resumo | destino"
STATUS = ["a fazer", "em andamento", "feito", "testado no PC"]
HOJE = datetime.date.today().isoformat()


def limpa(t):
    return " ".join(str(t).replace("|", "/").split())


def hora():
    return datetime.datetime.now().strftime("%H:%M")


def pct(v):
    """Aceita 61, 61% ou ? e devolve '61' ou '?'. Qualquer outra coisa é erro de uso."""
    t = str(v).strip().rstrip("%").strip()
    if t in ("?", "-", ""):
        return "?"
    if t.isdigit() and 0 <= int(t) <= 100:
        return str(int(t))
    raise argparse.ArgumentTypeError(f"valor de cota inválido: {v!r} (use 0 a 100, com ou sem %)")


def custo_janela(ini, fim, reinicio):
    """(custo, aviso). Falta dado ou valor sem sentido: '?' (nunca inventa)."""
    if "?" in (ini, fim):
        return "?", None
    i, f = int(ini), int(fim)
    if reinicio == "sim":
        return str((100 - i) + f), None
    if f < i:
        return "?", "janela_fim menor que janela_ini: se a janela reiniciou, use --reinicio sim"
    return str(f - i), None


def le_pendentes():
    try:
        with open(PENDENTE, encoding="utf-8-sig") as f:
            d = json.load(f)
        return d if isinstance(d, dict) else {}
    except (OSError, ValueError):
        return {}


def grava_pendentes(d):
    if not d:
        try:
            os.remove(PENDENTE)
        except OSError:
            pass
        return
    os.makedirs(os.path.dirname(PENDENTE), exist_ok=True)
    with open(PENDENTE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(d, f, ensure_ascii=False, indent=1)
        f.write("\n")


def ciclo_atual():
    try:
        with open(ESTADO, encoding="utf-8-sig") as f:
            for l in f:
                m = re.search(r"Ciclo:\s*(C\d+)", l)
                if m:
                    return m.group(1)
    except OSError:
        pass
    return "-"


def metricas(pr):
    """(linhas, falhas_ci, reversao) via GitHub CLI; '-' quando indisponível. Nunca falha."""
    num = pr.lstrip("#")
    if not num.isdigit():
        return "-", "-", "-"
    def gh(args):
        try:
            r = subprocess.run(["gh"] + args, capture_output=True, text=True, timeout=30, cwd=RAIZ)
            return r.stdout if r.returncode == 0 else None
        except (OSError, subprocess.SubprocessError):
            return None
    linhas, falhas, rev = "-", "-", "-"
    out = gh(["pr", "view", num, "--json", "files,title,headRefName"])
    if out:
        try:
            d = json.loads(out)
            n = sum(f.get("additions", 0) + f.get("deletions", 0) for f in d.get("files", [])
                    if not re.match(r"(?i)^tests?/", f.get("path", "")))
            linhas = str(n)
            rev = "sim" if re.match(r"(?i)^revert", d.get("title", "")) else "nao"
            out2 = gh(["run", "list", "--branch", d.get("headRefName", ""), "--json", "conclusion", "-L", "50"])
            if out2:
                falhas = str(sum(1 for r in json.loads(out2) if r.get("conclusion") == "failure"))
        except (ValueError, TypeError):
            pass
    return linhas, falhas, rev


def anexa(caminho, linha):
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    precisa_nl = False
    if os.path.exists(caminho) and os.path.getsize(caminho) > 0:
        with open(caminho, "rb") as f:
            precisa_nl = not f.read().endswith(b"\n")
    with open(caminho, "a", encoding="utf-8", newline="\n") as f:
        f.write(("\n" if precisa_nl else "") + linha + "\n")


def atualiza_roadmap(id_, status):
    """Troca a célula Status das linhas cujo ID é id_. Devolve quantas linhas mudaram."""
    try:
        with open(ROADMAP, encoding="utf-8-sig") as f:
            linhas = f.read().split("\n")
    except OSError:
        print("aviso: docs/plano/ROADMAP.md não encontrado; só o diário foi atualizado")
        return 0
    mud, col_id, col_st = 0, None, None
    for i, l in enumerate(linhas):
        s = l.strip()
        if not s.startswith("|"):
            col_id = col_st = None
            continue
        cel = [c.strip() for c in re.split(r"(?<!\\)\|", s.strip().strip("|"))]
        low = [c.lower() for c in cel]
        if col_id is None:
            if "id" in low and "status" in low:
                col_id, col_st = low.index("id"), low.index("status")
            continue
        if all(re.fullmatch(r":?-{2,}:?", c) for c in cel if c):
            continue
        if len(cel) > max(col_id, col_st) and cel[col_id] == id_:
            if cel[col_st] != status:
                cel[col_st] = status
                linhas[i] = "| " + " | ".join(cel) + " |"
                mud += 1
    if mud:
        with open(ROADMAP, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(linhas))
    return mud


def ideias_ultimas():
    """{ID: campos} com a última linha de cada ideia (ordem de criação)."""
    ult = {}
    try:
        with open(IDEIAS, encoding="utf-8-sig") as f:
            for l in f:
                c = [x.strip() for x in l.rstrip("\n").split("|")]
                if l.startswith("#") or len(c) < 6 or not re.fullmatch(r"I\d+", c[1]):
                    continue
                ult[c[1]] = c + [""] * (7 - len(c))
    except OSError:
        pass
    return ult


def main(argv):
    if argv and argv[0] == "ideia":
        ap = argparse.ArgumentParser(prog="fechar_pr.py ideia")
        ap.add_argument("resumo"); ap.add_argument("--origem", default="usuario", choices=["usuario", "claude", "teste", "copilot"])
        ap.add_argument("--marco", default="-")
        a = ap.parse_args(argv[1:])
        n = max([int(k[1:]) for k in ideias_ultimas()] + [0]) + 1
        if not os.path.exists(IDEIAS):
            anexa(IDEIAS, IDEIA_CAB)
        anexa(IDEIAS, " | ".join([HOJE, f"I{n}", "nova", a.origem, limpa(a.marco), limpa(a.resumo), "-"]))
        print(f"ideias.log: I{n} nova")
        return 0
    if argv and argv[0] == "ideias":
        novas = [c for c in ideias_ultimas().values() if c[2] == "nova"]
        print(f"ideias sem triagem: {len(novas)}")
        for c in novas[:10]:
            print(f"  {c[1]} ({c[0]}, {c[3]}, marco {c[4]}): {c[5][:110]}")
        if len(novas) > 10:
            print(f"  ... e mais {len(novas) - 10} (veja docs/progresso/ideias.log)")
        return 0
    if argv and argv[0] == "ideia-status":
        ap = argparse.ArgumentParser(prog="fechar_pr.py ideia-status")
        ap.add_argument("id"); ap.add_argument("status", choices=IDEIA_STATUS[1:])
        ap.add_argument("--destino", default="-"); ap.add_argument("--marco", default=None)
        a = ap.parse_args(argv[1:])
        u = ideias_ultimas().get(a.id)
        if not u:
            print(f"aviso: ideia {a.id} não encontrada em docs/progresso/ideias.log")
            return 1
        anexa(IDEIAS, " | ".join([HOJE, a.id, a.status, u[3], limpa(a.marco if a.marco is not None else u[4]), u[5], limpa(a.destino)]))
        print(f"ideias.log: {a.id} {a.status}" + (f" -> {a.destino}" if a.destino != "-" else ""))
        return 0
    if argv and argv[0] == "problema":
        ap = argparse.ArgumentParser(prog="fechar_pr.py problema")
        ap.add_argument("id"); ap.add_argument("situacao", choices=["aberto", "resolvido", "descartado"])
        ap.add_argument("tentativas", type=int); ap.add_argument("resumo"); ap.add_argument("--evidencia", default="-")
        a = ap.parse_args(argv[1:])
        anexa(PROBLEMAS, " | ".join([HOJE, limpa(a.id), a.situacao, str(a.tentativas), limpa(a.resumo), limpa(a.evidencia)]))
        gerar_abertos.gravar()
        print(f"problemas.log: {a.id} {a.situacao} · ABERTOS.md gerado")
        return 0
    if argv and argv[0] == "inicio":
        ap = argparse.ArgumentParser(prog="fechar_pr.py inicio")
        ap.add_argument("id")
        ap.add_argument("--modelo", required=True, choices=MODELOS)
        ap.add_argument("--esforco", required=True, choices=ESFORCOS)
        ap.add_argument("--tipo", required=True, choices=TIPOS)
        ap.add_argument("--semana", type=pct, default="?"); ap.add_argument("--janela", type=pct, default="?")
        a = ap.parse_args(argv[1:])
        pend = le_pendentes()
        sobre = " (substituiu um início pendente)" if a.id in pend else ""
        pend[a.id] = {"data": HOJE, "hora": hora(), "modelo": a.modelo, "esforco": a.esforco, "tipo": a.tipo,
                      "semana": a.semana, "janela": a.janela}
        grava_pendentes(pend)
        print(f".cota-pendente.json: {a.id} {a.modelo}/{a.esforco}/{a.tipo}, semana {a.semana}%, janela {a.janela}%{sobre}")
        return 0
    ap = argparse.ArgumentParser(prog="fechar_pr.py")
    ap.add_argument("id"); ap.add_argument("status", choices=STATUS)
    ap.add_argument("--pr", default="-"); ap.add_argument("--cota", default="-"); ap.add_argument("--obs", default="-")
    ap.add_argument("--semana", type=pct, default=None); ap.add_argument("--janela", type=pct, default=None)
    ap.add_argument("--reinicio", choices=["sim", "nao"], default=None)
    a = ap.parse_args(argv)
    medido = a.semana is not None or a.janela is not None
    if medido:
        partes = ([f"semana {a.semana}%"] if a.semana is not None else []) + ([f"janela {a.janela}%"] if a.janela is not None else [])
        a.cota = ", ".join(partes)
    pr = a.pr if a.pr.startswith("#") or a.pr == "-" else "#" + a.pr
    n = atualiza_roadmap(a.id, a.status)
    linhas, falhas, rev = metricas(pr)
    anexa(DIARIO, " | ".join([HOJE, ciclo_atual(), limpa(a.id), a.status, pr, limpa(a.cota), limpa(a.obs), linhas, falhas, rev]))
    print(f"ROADMAP: {n} linha(s) de {a.id} -> {a.status} · diario.log: +1 linha (linhas {linhas} · falhas CI {falhas} · reversão {rev})")
    if medido and a.status in ("feito", "testado no PC"):
        grava_cota(a, pr)
    return 0


def grava_cota(a, pr):
    """Fecha a medição de cota: junta o início pendente (se houver) com o fim e acrescenta ao cota.log."""
    pend = le_pendentes()
    ini = pend.pop(a.id, None)
    d = ini or {"data": HOJE, "hora": "?", "modelo": "?", "esforco": "?", "tipo": "?", "semana": "?", "janela": "?"}
    sem_fim = a.semana if a.semana is not None else "?"
    jan_fim = a.janela if a.janela is not None else "?"
    reinicio = a.reinicio or "nao"
    custo, aviso = custo_janela(d["janela"], jan_fim, reinicio)
    if not os.path.exists(COTA):
        anexa(COTA, COTA_CAB)
    anexa(COTA, " | ".join([HOJE, hora(), ciclo_atual(), limpa(a.id), pr, d["modelo"], d["esforco"], d["tipo"],
                            d["semana"], sem_fim, d["janela"], jan_fim, reinicio, custo, limpa(a.obs)]))
    grava_pendentes(pend)
    print(f"cota.log: +1 linha · custo da janela {custo}" + ("" if ini else " · aviso: sem início pendente (campos de início = ?)"))
    if aviso:
        print("aviso: " + aviso)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
