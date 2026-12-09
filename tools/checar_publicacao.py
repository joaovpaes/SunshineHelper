#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Lista de publicação de uma versão (ADR 0040), sem gastar tokens.

Uso (na raiz do repositório):
    python tools/checar_publicacao.py v0.1.0-preview.21
    python tools/checar_publicacao.py v0.1.0-rc.1
    python tools/checar_publicacao.py v0.1.0

Confere: etiqueta válida e nova; notas em docs/releases/<etiqueta>.md no formato do repositório (## English antes de
## Português, 800+ caracteres, Requirements, Known limits, Devices tested, Games tested e Launchers tested; Windows 11 com a versão e a build deste PC,
ADR 0051); último run da CI na main
verde; nenhum PR aberto; performance do último fluxo semanal dentro do orçamento (rc e estável, PF5); estável: a issue da última rc com o AP4 (BT-A, BT-B) e a regressão de 15 min marcados (Q7c); issue "Teste da <etiqueta>" criada (preview e rc); nenhum problema "bloqueante" aberto.
Sem o GitHub CLI, os itens que dependem dele saem como "não verificado". Saída: até 14 linhas; código 0 se tudo OK.
"""
import json, os, re, subprocess, sys, tempfile

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PADRAO = re.compile(r"^v(\d+)\.(\d+)\.(\d+)(?:-(preview|rc)\.(\d+))?$")


def gh(args):
    try:
        r = subprocess.run(["gh"] + args, capture_output=True, text=True, timeout=30, cwd=RAIZ)
        return r.stdout if r.returncode == 0 else None
    except (OSError, subprocess.SubprocessError):
        return None


def aviso_do_tipo(tipo):
    """Aviso de quem publica cada tipo de etiqueta (E41): preview e rc saem pelo preview-release.yml; só a estável não."""
    if tipo == "estável":
        return "a estável sai pelo fluxo promover (A11), não pelo preview-release.yml"
    return None


def etiqueta_usada(tag, releases_json, tags_git):
    """True se a etiqueta já existe como release OU como etiqueta do git (E41/I2: o preview-release apaga releases
    antigas e mantém as etiquetas, então só olhar as releases deixaria reusar um número)."""
    em_release = any(x.get("tagName") == tag for x in json.loads(releases_json or "[]"))
    return em_release or ("refs/tags/" + tag) in (tags_git or "").split()


def performance_da_semana():
    """Veredito de performance do último fluxo semanal (PF5, ADR 0043): ('OK'|'FALTA'|'NÃO VERIFICADO', texto)."""
    rotulo = "performance dentro do orçamento (último fluxo semanal)"
    run = gh(["run", "list", "--workflow", "semanal.yml", "--branch", "main", "--status", "success", "-L", "1", "--json", "databaseId"])
    if run is None or not json.loads(run or "[]"):
        return "NÃO VERIFICADO", rotulo + ": sem execução semanal encontrada"
    with tempfile.TemporaryDirectory() as pasta:
        if gh(["run", "download", str(json.loads(run)[0]["databaseId"]), "-n", "performance", "-D", pasta]) is None:
            return "NÃO VERIFICADO", rotulo + ": artefato 'performance' ausente ou expirado"
        try:
            with open(os.path.join(pasta, "performance.json"), encoding="utf-8") as f:
                v = json.load(f)
        except (OSError, ValueError):
            return "NÃO VERIFICADO", rotulo + ": veredito ilegível"
    if v.get("status") == "dentro":
        return "OK", rotulo
    return "FALTA", rotulo + ": " + "; ".join(v.get("avisos") or ["fora do orçamento"])


CAIXA = re.compile(r"^\s*[-*]\s*\[([ xX])\]\s*(.*\S)\s*$")
PORTAO_AP4 = ("AP4 · BT-A e BT-B", "Regressão de 15 min no AP4")  # caixas do teste-candidata.yml (Q7c, adendo 2 do ADR 0053)


def issue_da_candidata(tag, issues_json):
    """Número da issue "Teste da vX.Y.Z-rc.N" mais recente (maior N) da estável `tag`, ou None."""
    rc = re.compile(r"^Teste da " + re.escape(tag) + r"-rc\.(\d+)\s*$")
    achadas = [(int(m.group(1)), i["number"]) for i in json.loads(issues_json or "[]") if (m := rc.match(i.get("title", "")))]
    return max(achadas)[1] if achadas else None


def portao_ap4_faltando(corpo):
    """Itens do portão da candidata (só o AP4) que não estão marcados na issue de teste da rc (Q7c)."""
    marcadas = {}
    for linha in (corpo or "").replace("\r\n", "\n").split("\n"):
        if m := CAIXA.match(linha):
            marcadas[m.group(2)] = m.group(1) != " "
    return [item for item in PORTAO_AP4 if not any(t.startswith(item) and ok for t, ok in marcadas.items())]


def portao_da_candidata(tag):
    """Portão da estável (Q7c): a issue de teste da rc aprovada traz o AP4 (BT-A, BT-B) e a regressão de 15 min marcados."""
    rotulo = "candidata aprovada no AP4 (BT-A, BT-B e regressão de 15 min)"
    achadas = gh(["issue", "list", "--state", "all", "--limit", "200", "--json", "number,title"])
    if achadas is None:
        return "NÃO VERIFICADO", rotulo + ": sem GitHub CLI"
    num = issue_da_candidata(tag, achadas)
    if num is None:
        return "FALTA", rotulo + f': nenhuma issue "Teste da {tag}-rc.N"'
    bruto = gh(["issue", "view", str(num), "--json", "body"])
    if bruto is None:
        return "NÃO VERIFICADO", rotulo + f": issue #{num} ilegível"
    faltam = portao_ap4_faltando(json.loads(bruto).get("body"))
    return ("OK", rotulo + f" (issue #{num})") if not faltam else ("FALTA", rotulo + f" (issue #{num}; falta marcar: {'; '.join(faltam)})")


def windows_deste_pc():
    """Versão e build do Windows deste PC (ex.: '25H2 (build 26200.7171)') ou None fora do Windows."""
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Microsoft\Windows NT\CurrentVersion") as k:
            ver = winreg.QueryValueEx(k, "DisplayVersion")[0]
            build = winreg.QueryValueEx(k, "CurrentBuild")[0]
            ubr = winreg.QueryValueEx(k, "UBR")[0]
        return f"{ver} (build {build}.{ubr})"
    except (ImportError, OSError):
        return None


def main(argv):
    if len(argv) != 1:
        print(__doc__.strip().splitlines()[2]); return 2
    tag = argv[0]
    m = PADRAO.match(tag)
    res = []  # (estado, texto)
    if not m:
        print(f"FALTA  etiqueta '{tag}' fora do padrão (vX.Y.Z, vX.Y.Z-preview.N ou vX.Y.Z-rc.N)"); return 1
    tipo = m.group(4) or "estável"
    aviso = aviso_do_tipo(tipo)
    if aviso:
        res.append(("NÃO VERIFICADO", aviso))

    etiquetas = gh(["release", "list", "--limit", "200", "--json", "tagName"])
    if etiquetas is None:
        res.append(("NÃO VERIFICADO", "etiqueta nova (sem GitHub CLI)"))
    else:
        tags_git = gh(["api", "--paginate", "repos/{owner}/{repo}/git/matching-refs/tags/" + tag, "--jq", ".[].ref"])
        usada = etiqueta_usada(tag, etiquetas, tags_git)
        res.append(("FALTA" if usada else "OK", "etiqueta nova" if not usada else "etiqueta já usada: use o número seguinte"))

    notas = os.path.join(RAIZ, "docs", "releases", tag + ".md")
    if not os.path.isfile(notas):
        res.append(("FALTA", f"notas em docs/releases/{tag}.md"))
    else:
        txt = open(notas, encoding="utf-8-sig").read()
        ie, ip = txt.find("## English"), txt.find("## Português")
        res.append(("OK" if (ie >= 0 and ip >= 0 and ie < ip) else "FALTA", "notas com ## English primeiro e ## Português depois (o workflow recusa se não)"))
        res.append(("OK" if len(txt) >= 800 else "FALTA", f"notas com pelo menos 800 caracteres (têm {len(txt)})"))
        res.append(("FALTA" if "TODO(E49)" in txt else "OK", "notas sem marcador TODO(E49) do rascunho gerado (E49)"))
        faltam = [w for w in ("Known limits", "Limites conhecidos", "Devices tested", "Aparelhos testados", "Games tested", "Jogos testados", "Launchers tested", "Launchers testados") if w not in txt]
        res.append(("OK" if not faltam else "FALTA", "notas com Known limits, Devices tested, Games tested e Launchers tested (e os equivalentes em português)" + ("" if not faltam else f" (faltam: {', '.join(faltam)})")))
        tem_secao = "Pré-requisitos" in txt and "Requirements" in txt and "Sunshine" in txt
        win = windows_deste_pc()
        if not tem_secao:
            res.append(("FALTA", "notas com Pré-requisitos / Requirements (hardware do Sunshine e Windows 11)"))
        elif win is None:
            res.append(("NÃO VERIFICADO", "Windows testado nas notas (rode no PC Windows do autor)"))
        else:
            res.append(("OK" if win in txt else "FALTA", f"notas com o Windows testado: Windows 11 {win}"))

    runs = gh(["run", "list", "--branch", "main", "--workflow", "ci.yml", "-L", "1", "--json", "conclusion,status"])
    if runs is None:
        res.append(("NÃO VERIFICADO", "CI verde na main"))
    else:
        r = (json.loads(runs) or [{}])[0]
        ok = r.get("status") == "completed" and r.get("conclusion") == "success"
        res.append(("OK" if ok else "FALTA", "CI verde na main" + ("" if ok else f" (último: {r.get('conclusion') or r.get('status') or 'nenhum'})")))

    prs = gh(["pr", "list", "--state", "open", "--json", "number,isDraft"])
    if prs is None:
        res.append(("NÃO VERIFICADO", "nenhum PR aberto"))
    else:
        abertos = [p["number"] for p in json.loads(prs) if not p.get("isDraft")]
        res.append(("OK" if not abertos else "FALTA", "nenhum PR aberto" if not abertos else f"PRs abertos: {abertos}"))

    if tipo in ("preview", "rc"):
        iss = gh(["issue", "list", "--state", "open", "--search", f"\"Teste da {tag}\" in:title", "--json", "number"])
        if iss is None:
            res.append(("NÃO VERIFICADO", f"issue \"Teste da {tag}\""))
        else:
            res.append(("OK" if json.loads(iss) else "FALTA", f"issue \"Teste da {tag}\" criada"))

    if tipo != "preview":  # a candidata (rc) e a estável só saem com a performance dentro do orçamento
        res.append(performance_da_semana())

    if tipo == "estável":  # só o AP4 conta (adendo 2 do ADR 0053); a rc em si publica antes de ser testada
        res.append(portao_da_candidata(tag))

    blq = gh(["issue", "list", "--state", "open", "--label", "bloqueante", "--json", "number"])
    if blq is None:
        res.append(("NÃO VERIFICADO", "nenhum problema bloqueante aberto"))
    else:
        n = [i["number"] for i in json.loads(blq)]
        res.append(("OK" if not n else "FALTA", "nenhum problema bloqueante aberto" if not n else f"bloqueantes abertos: {n}"))

    print(f"Lista de publicação · {tag} ({tipo})")
    for est, t in res:
        print(f"  {est:<15}{t}")
    falta = any(e == "FALTA" for e, _ in res)
    nv = any(e == "NÃO VERIFICADO" for e, _ in res)
    pedido = "pode publicar" if tipo == "preview" else "pode promover"
    if falta:
        print("  => NÃO publicar ainda")
    elif nv:
        print(f"  => incompleto: confira à mão os itens NÃO VERIFICADO antes de pedir \"{pedido}\"")
    else:
        print(f"  => PRONTO para pedir \"{pedido}\"")
    return 1 if falta else (3 if nv else 0)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
