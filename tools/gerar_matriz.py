#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Matriz de compatibilidade por jogo e por aparelho (ROADMAP Q7a, adendo ao ADR 0037).

Uso (na raiz do repositório):
    python tools/gerar_matriz.py colher [app.log ...]      mede no log deste PC (padrão: os logs do app) e gera
    python tools/gerar_matriz.py anotar vX.Y.Z-preview.N AP4 JR1 [--som ok|falhou]
           [--problema nenhum|menor|importante|bloqueante] [--data AAAA-MM-DD]      o que o João disse, e gera
    python tools/gerar_matriz.py [--check]                 só gera (ou só confere, na CI)

Os resultados ficam em docs/testes/matriz-resultados.csv (o log do app é apagado com o tempo) e a tabela em
docs/testes/matriz-compatibilidade.md. Célula sem registro é "a confirmar": nada é deduzido.
Privacidade: o nome dos jogos e dos perfis nunca vai para o repositório. A correspondência fica só neste PC, em
%LOCALAPPDATA%\\SunshineHelper\\matriz-local.json: {"perfis": {"<perfil>": "AP4"}, "jogos": {"<programa>": "JR1"}}
Só contam aberturas do overlay dentro de uma transmissão e em versão publicada (preview ou rc).
Código: 0 certo; 1 erro ou tabela desatualizada.
"""
import argparse, csv, datetime, glob, io, json, os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DADOS = os.path.join(RAIZ, "docs", "testes", "matriz-resultados.csv")
TABELA = os.path.join(RAIZ, "docs", "testes", "matriz-compatibilidade.md")
CAMPOS = ("versao", "aparelho", "jogo", "data", "origem", "aberturas", "pausas", "frente", "frente_medida", "som", "problema")
CHAVE = CAMPOS[:5]
CONTAGENS = ("aberturas", "pausas", "frente", "frente_medida")
PRIVILEGIO = {"JR1": "normal", "JR2": "administrador", "JR3": "normal", "JR4": "normal"}
APARELHOS = ("AP1", "AP2", "AP3", "AP4", "AP5", "AP6")
PADRAO = "AP4"  # o único aparelho de teste (ADR 0053, adendo 2)
SOM = ("", "ok", "falhou")
PROBLEMA = ("", "nenhum", "menor", "importante", "bloqueante")  # do menos ao mais grave
VERSAO = re.compile(r"^v(\d+)\.(\d+)\.(\d+)(?:-(preview|rc)\.(\d+))?$")
FALTA = "a confirmar"

LINHA = re.compile(r"^(\d{4}-\d\d-\d\d) \S+ \[\w+\] (\w+)(?:#\d+)?: (.*)$")
PUBLICADA = re.compile(r"^started: version (\d+\.\d+\.\d+-(?:preview|rc)\.[1-9]\d*)(?=[,+])")
INICIO = re.compile(r"^request answered: op 'session-start', ok True, .*?profile '([^']*)'")
FIM = re.compile(r"^request answered: op 'session-end'")


def linha(**valores):
    return {c: valores.get(c, "") for c in CAMPOS}


def ordem(versao):
    """Chave de ordenação: preview < rc < estável, com números como números."""
    a, b, c, tipo, n = VERSAO.match(versao).groups()
    return int(a), int(b), int(c), {"preview": 0, "rc": 1, None: 2}[tipo], int(n or 0)


def colher(linhas, local):
    """Devolve (linhas medidas, o que apareceu no log sem ID no arquivo local)."""
    versao, perfil, soma, sem_id = None, None, {}, set()
    for bruta in linhas:
        m = LINHA.match(bruta)
        if not m:
            continue
        data, area, msg = m.groups()
        if area == "app" and msg.startswith("started: version"):
            p = PUBLICADA.match(msg)
            versao = "v" + p.group(1) if p else None
        elif area == "channel" and INICIO.match(msg):
            perfil = INICIO.match(msg).group(1)
        elif area == "channel" and FIM.match(msg):
            perfil = None
        elif area == "overlay" and msg.startswith("open report:") and versao and perfil:
            campo = lambda nome: (re.search(rf"\b{nome}=([^;]*)", msg) or [None, ""])[1].strip()
            programa = campo("before").strip("'")
            jogo, aparelho = local["jogos"].get(programa), local["perfis"].get(perfil)
            if not jogo:
                sem_id.add(f"programa '{programa}'")
            if not aparelho:
                sem_id.add(f"perfil '{perfil}'")
            if not (jogo and aparelho):
                continue
            c = soma.setdefault((versao, aparelho, jogo, data, "medido"), dict.fromkeys(CONTAGENS, 0))
            c["aberturas"] += 1
            c["pausas"] += campo("pause").split(" ")[0] == "Paused"
            c["frente"] += campo("got-front") == "yes"
            c["frente_medida"] += campo("got-front") in ("yes", "no")
    medidas = [linha(**dict(zip(CHAVE, k)), **{n: str(v) for n, v in c.items()}) for k, c in soma.items()]
    return medidas, sem_id


def juntar(antigas, novas):
    """Uma linha por chave: a medida nova só troca a antiga se viu pelo menos tantas aberturas (o log pode ter sido
    cortado); no relato vale o último."""
    por_chave = {tuple(x[c] for c in CHAVE): x for x in antigas}
    for nova in novas:
        k = tuple(nova[c] for c in CHAVE)
        velha = por_chave.get(k)
        if not velha or nova["origem"] == "relato" or int(nova["aberturas"] or 0) >= int(velha["aberturas"] or 0):
            por_chave[k] = nova
    return [por_chave[k] for k in sorted(por_chave)]


def erros(linhas):
    """Só IDs e valores conhecidos: é o que impede o nome de um jogo de entrar no repositório."""
    out = []
    for n, x in enumerate(linhas, 2):
        ruins = [c for c, ok in (
            ("versao", VERSAO.match(x["versao"])), ("aparelho", x["aparelho"] in APARELHOS), ("jogo", x["jogo"] in PRIVILEGIO),
            ("data", re.match(r"^\d{4}-\d\d-\d\d$", x["data"])), ("origem", x["origem"] in ("medido", "relato")),
            ("som", x["som"] in SOM), ("problema", x["problema"] in PROBLEMA),
            *((c, re.match(r"^\d*$", x[c])) for c in CONTAGENS)) if not ok]
        if ruins:
            out.append(f"matriz-resultados.csv, linha {n}: valor inválido em {', '.join(ruins)}")
    return out


def resumo(linhas):
    """As células de uma combinação aparelho e jogo: só a versão mais nova com registro."""
    if not linhas:
        return [FALTA] * 6
    versao = max((x["versao"] for x in linhas), key=ordem)
    certas = sorted((x for x in linhas if x["versao"] == versao), key=lambda x: x["data"])
    total = {c: sum(int(x[c] or 0) for x in certas) for c in CONTAGENS}
    sons = [x["som"] for x in certas if x["som"]]
    return [
        f"{total['pausas']} de {total['aberturas']}" if total["aberturas"] else FALTA,
        f"{total['frente']} de {total['frente_medida']}" if total["frente_medida"] else FALTA,
        sons[-1] if sons else FALTA,
        max((x["problema"] for x in certas), key=PROBLEMA.index) or FALTA,
        versao,
        certas[-1]["data"],
    ]


def matriz(linhas):
    texto = [
        "# Matriz de compatibilidade (por jogo e por aparelho)",
        "",
        "Gerada por `python tools/gerar_matriz.py` a partir de [matriz-resultados.csv](matriz-resultados.csv): não edite à mão.",
        "Vale a versão mais nova com registro; sem registro, \"a confirmar\". Jogos só por ID (JR1 a JR4) e aparelhos por AP1 a",
        "AP6 ([matriz-dispositivos.md](../matriz-dispositivos.md)). O teste é no AP4; os outros são uso do dia a dia (ADR 0053).",
        "",
        "**Pausa** e **frente** são medidas pelo app a cada abertura do overlay (jogo pausado; overlay na frente); **som** e",
        "**pior problema** são o que o João relatou. Não testados: anticheat e multiplayer online (adiados, ADR 0057); GOG, EA,",
        "Ubisoft, Epic, Battle.net, Riot, CD Projekt RED, Rockstar, Amazon, itch.io e HoYoPlay (previstos).",
        "",
        "| aparelho | jogo | privilégio | pausa | frente | som | pior problema | versão | data |",
        "|---|---|---|---|---|---|---|---|---|",
    ]
    for ap in (PADRAO, *(a for a in APARELHOS if a != PADRAO)):
        for jr, privilegio in PRIVILEGIO.items():
            certas = [x for x in linhas if (x["aparelho"], x["jogo"]) == (ap, jr)]
            if certas or ap == PADRAO:
                nome = ap if ap == PADRAO else ap + " (uso do dia a dia)"
                texto.append("| " + " | ".join([nome, jr, privilegio, *resumo(certas)]) + " |")
    return "\n".join(texto) + "\n"


def ler_dados():
    if not os.path.isfile(DADOS):
        return []
    with open(DADOS, encoding="utf-8-sig", newline="") as f:
        return [linha(**{k: v or "" for k, v in x.items() if k}) for x in csv.DictReader(f)]


def gravar(caminho, texto):
    with open(caminho, "w", encoding="utf-8", newline="\n") as f:
        f.write(texto)


def gravar_dados(linhas):
    s = io.StringIO()
    w = csv.DictWriter(s, CAMPOS, lineterminator="\n")
    w.writeheader()
    w.writerows(linhas)
    gravar(DADOS, s.getvalue())


def main(argv):
    ap = argparse.ArgumentParser(description="Matriz de compatibilidade (Q7a)")
    ap.add_argument("--check", action="store_true")
    sub = ap.add_subparsers(dest="comando")
    sub.add_parser("colher").add_argument("logs", nargs="*")
    an = sub.add_parser("anotar")
    for nome in ("versao", "aparelho", "jogo"):
        an.add_argument(nome)
    an.add_argument("--som", default="", choices=SOM)
    an.add_argument("--problema", default="", choices=PROBLEMA)
    an.add_argument("--data", default=datetime.date.today().isoformat())
    a = ap.parse_args(argv)

    dados, novas = ler_dados(), []
    if a.comando == "anotar":
        novas = [linha(versao=a.versao, aparelho=a.aparelho, jogo=a.jogo, data=a.data, origem="relato", som=a.som, problema=a.problema)]
    elif a.comando == "colher":
        pasta = os.path.join(os.environ.get("LOCALAPPDATA", ""), "SunshineHelper")
        local = {"perfis": {}, "jogos": {}}
        try:
            with open(os.path.join(pasta, "matriz-local.json"), encoding="utf-8-sig") as f:
                local.update(json.load(f))
        except FileNotFoundError:
            print("AVISO: falta o matriz-local.json neste PC (veja o topo deste script); nada terá ID")
        # Os logs arquivados (app-AAAAMMDD.log) vêm antes do app.log, em ordem de data.
        logs = a.logs or sorted(glob.glob(os.path.join(pasta, "logs", "app-*.log"))) + [os.path.join(pasta, "logs", "app.log")]
        texto = []
        for caminho in logs:
            if os.path.isfile(caminho):
                with open(caminho, encoding="utf-8-sig", errors="replace") as f:
                    texto += f.read().splitlines()
        novas, sem_id = colher(texto, local)
        print(f"Colhido: {len(novas)} linha(s) medida(s) em {len(logs)} log(s)")
        if sem_id:
            print("Sem ID no matriz-local.json (só neste PC; não publicar): " + ", ".join(sorted(sem_id)))

    dados = juntar(dados, novas)
    ruins = erros(dados)
    for e in ruins:
        print("ERRO:", e)
    if ruins:
        return 1
    if a.check:
        atual = open(TABELA, encoding="utf-8-sig").read() if os.path.isfile(TABELA) else None
        if atual != matriz(dados):
            print("ERRO: docs/testes/matriz-compatibilidade.md está desatualizada; rode: python tools/gerar_matriz.py")
            return 1
        print("OK: matriz de compatibilidade em dia.")
        return 0
    if novas:
        gravar_dados(dados)
    gravar(TABELA, matriz(dados))
    print("Gerado: docs/testes/matriz-compatibilidade.md")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main(sys.argv[1:]))
