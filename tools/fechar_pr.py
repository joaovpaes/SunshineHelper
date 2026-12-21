#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Passagem de bastão sem gastar tokens: atualiza o ROADMAP e os logs de progresso com um único comando.

Uso (na raiz do repositório):
    python tools/fechar_pr.py mesclado 123 [--obs "texto curto"]      (o fluxo normal, depois de cada merge)
    python tools/fechar_pr.py inicio ID --modelo sonnet|opus|haiku --esforco baixo|medio|alto --tipo TIPO --semana 60 --janela 6
    python tools/fechar_pr.py ID STATUS [--pr 123] [--semana 61] [--janela 14] [--reinicio sim] [--obs "texto curto"]
    python tools/fechar_pr.py ID STATUS [--pr 123] [--cota 40%] [--obs "texto curto"]      (forma antiga, ainda aceita)
    python tools/fechar_pr.py problema ID aberto|resolvido|descartado TENTATIVAS "resumo" [--evidencia "onde"]
    python tools/fechar_pr.py ideia "resumo" [--origem usuario|claude|teste|copilot] [--marco 0.3]
    python tools/fechar_pr.py ideias                      (lista as ideias sem triagem; no máximo 10 linhas)
    python tools/fechar_pr.py ideia-status I7 aceita|depois|descartada|fora-do-escopo [--destino E41] [--marco 0.3]

`mesclado` lê o campo `Fecha:` do corpo do PR já mesclado (IDs separados por vírgula, ou "nada") e escreve o resto:
ID do ROADMAP vira "feito"; parte de um item (I43c, de I43) entra só no diário; problema em aberto vira "resolvido" no
problemas.log. Cada ID ganha uma linha no diario.log. Campo ausente, PR aberto ou ID desconhecido: não escreve nada e
sai 1. Rodar de novo não repete linhas.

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
IDEIAS_FEITAS = os.path.join(RAIZ, "docs", "historico", "ideias-feitas.log")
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


def gh(args):
    """Saída do GitHub CLI (sempre UTF-8), ou None se ele faltar ou falhar."""
    try:
        r = subprocess.run(["gh"] + args, capture_output=True, text=True, encoding="utf-8", timeout=30, cwd=RAIZ)
        return r.stdout if r.returncode == 0 else None
    except (OSError, ValueError, subprocess.SubprocessError):
        return None


def le_pr(num):
    """{state, title, body} do PR, ou None."""
    try:
        return json.loads(gh(["pr", "view", num, "--json", "state,title,body"]) or "null")
    except ValueError:
        return None


def ids_fechados(corpo):
    """IDs do campo `Fecha:`; [] para "nada"; None sem resposta. Texto que não é ID: ValueError (nunca adivinha)."""
    ids, respondido = [], False
    for linha in re.sub(r"<!--.*?-->", "", corpo or "", flags=re.S).splitlines():
        m = re.fullmatch(r"\s*(?:\*\*)?Fecha:(?:\*\*)?(.*)", linha)
        valor = m.group(1).replace("`", "").strip().rstrip(".") if m else ""
        if valor in ("", "<ID>"):
            continue
        respondido = True
        if valor.lower() == "nada":
            continue
        for id_ in (p.strip() for p in valor.split(",")):
            if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9.-]*", id_):
                raise ValueError(f"'{id_}' não é um ID (use IDs separados por vírgula, ou \"nada\")")
            if id_ not in ids:
                ids.append(id_)
    return ids if respondido else None


def metricas(pr):
    """(linhas, falhas_ci, reversao) via GitHub CLI; '-' quando indisponível. Nunca falha."""
    num = pr.lstrip("#")
    if not num.isdigit():
        return "-", "-", "-"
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


def linhas_roadmap(linhas):
    """(índice, células, coluna do ID, coluna do Status) de cada linha das tabelas que têm as duas colunas."""
    col_id = col_st = None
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
        if len(cel) > max(col_id, col_st):
            yield i, cel, col_id, col_st


def ids_roadmap():
    try:
        with open(ROADMAP, encoding="utf-8-sig") as f:
            return {cel[c] for _, cel, c, _ in linhas_roadmap(f.read().split("\n"))}
    except OSError:
        return set()


def atualiza_roadmap(id_, status):
    """Troca a célula Status das linhas cujo ID é id_. Devolve quantas linhas mudaram."""
    try:
        with open(ROADMAP, encoding="utf-8-sig") as f:
            linhas = f.read().split("\n")
    except OSError:
        print("aviso: docs/plano/ROADMAP.md não encontrado; só o diário foi atualizado")
        return 0
    mud = 0
    for i, cel, col_id, col_st in linhas_roadmap(linhas):
        if cel[col_id] == id_ and cel[col_st] != status:
            cel[col_st] = status
            linhas[i] = "| " + " | ".join(cel) + " |"
            mud += 1
    if mud:
        with open(ROADMAP, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(linhas))
    return mud


def ideias_ultimas(caminho=None):
    """{ID: campos} com a última linha de cada ideia (ordem de criação)."""
    ult = {}
    try:
        with open(caminho or IDEIAS, encoding="utf-8-sig") as f:
            for l in f:
                c = [x.strip() for x in l.rstrip("\n").split("|")]
                if l.startswith("#") or len(c) < 6 or not re.fullmatch(r"I\d+", c[1]):
                    continue
                ult[c[1]] = c + [""] * (7 - len(c))
    except OSError:
        pass
    return ult


def problemas_abertos():
    """{ID: tentativas do último registro} dos problemas em aberto."""
    try:
        with open(PROBLEMAS, encoding="utf-8-sig") as f:
            log = f.read()
    except OSError:
        return {}
    vivos, tent = {a[0] for a in gerar_abertos.abertos(log)}, {}
    for l in log.splitlines():
        c = re.split(r"\s\|\s", l)
        if len(c) > 4 and c[1].strip() in vivos:
            tent[c[1].strip()] = c[3].strip()
    return tent


def ja_no_diario(pr):
    """IDs que já têm a linha "feito" deste PR."""
    try:
        with open(DIARIO, encoding="utf-8-sig") as f:
            campos = [[x.strip() for x in l.split("|")] for l in f]
    except OSError:
        return set()
    return {c[2] for c in campos if len(c) > 4 and c[3] == "feito" and c[4] == pr}


def mesclado(num, obs):
    def recusa(motivo):
        print(f"erro: {motivo}; nada foi escrito")
        return 1
    num = num.lstrip("#")
    pr, d = "#" + num, le_pr(num)
    if not d:
        return recusa(f"não consegui ler o PR {pr} pelo GitHub CLI")
    if d.get("state") != "MERGED":
        return recusa(f"o PR {pr} ainda não foi mesclado")
    try:
        ids = ids_fechados(d.get("body"))
    except ValueError as e:
        return recusa(f"campo Fecha do PR {pr}: {e}")
    if ids is None:
        return recusa(f"o PR {pr} não tem o campo Fecha preenchido")
    if not ids:
        print(f"PR {pr}: Fecha: nada; nenhuma linha escrita")
        return 0
    feitos = ja_no_diario(pr)
    plano, abertos = ids_roadmap(), problemas_abertos()
    novos, efeito, estranhos = [i for i in ids if i not in feitos], {}, []
    for i in novos:
        parte = re.fullmatch(r"(.*\d)[a-z]", i)
        partes = (["ROADMAP feito"] if i in plano else []) + (["problema resolvido"] if i in abertos else [])
        if not partes and parte and parte.group(1) in plano:
            partes = [f"parte de {parte.group(1)}, só no diário"]
        efeito[i] = " e ".join(partes)
        if not partes:
            estranhos.append(i)
    if estranhos:
        return recusa(f"{', '.join(estranhos)}: não está no ROADMAP nem entre os problemas em aberto")
    if novos:
        titulo = limpa(d.get("title", ""))
        medidas = metricas(pr)
        for i in novos:
            if i in plano:
                atualiza_roadmap(i, "feito")
            if i in abertos:
                anexa(PROBLEMAS, " | ".join([HOJE, i, "resolvido", abertos[i], f"Mesclado ({pr}): {titulo}", f"PR {pr}"]))
            anexa(DIARIO, " | ".join([HOJE, ciclo_atual(), i, "feito", pr, "-", limpa(obs or titulo), *medidas]))
        if any(i in abertos for i in novos):
            gerar_abertos.gravar()
    print(f"PR {pr}: " + " · ".join(f"{i} ({efeito.get(i, 'já registrado')})" for i in ids))
    return 0


def main(argv):
    if argv and argv[0] == "mesclado":
        ap = argparse.ArgumentParser(prog="fechar_pr.py mesclado")
        ap.add_argument("pr"); ap.add_argument("--obs", default=None)
        a = ap.parse_args(argv[1:])
        return mesclado(a.pr, a.obs)
    if argv and argv[0] == "ideia":
        ap = argparse.ArgumentParser(prog="fechar_pr.py ideia")
        ap.add_argument("resumo"); ap.add_argument("--origem", default="usuario", choices=["usuario", "claude", "teste", "copilot"])
        ap.add_argument("--marco", default="-")
        a = ap.parse_args(argv[1:])
        # As ideias implantadas saem para o histórico; o número delas não volta a ser usado.
        n = max([int(k[1:]) for k in [*ideias_ultimas(), *ideias_ultimas(IDEIAS_FEITAS)]] + [0]) + 1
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
