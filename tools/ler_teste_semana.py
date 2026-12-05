#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Resultado do teste da semana sem prints e sem gastar tokens (ADR 0037, T5).

Uso (na raiz do repositório, com o GitHub CLI logado):
    python tools/ler_teste_semana.py v0.1.0-preview.21      (também aceita preview.21 ou rc.1)
Lê a issue "Teste da <etiqueta>" (modelos teste-semana.yml e teste-candidata.yml) com "gh issue view" e escreve até
5 linhas: a issue, itens marcados, desmarcados, aparelhos e observações. Código: 0 lida; 1 não encontrada; 2 uso/gh.
"""
import json, os, re, subprocess, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
MAX_LINHA = 200
CAIXA = re.compile(r"^\s*[-*]\s*\[([ xX])\]\s*(.*\S)\s*$")
VAZIO = "_No response_"


def gh(args):
    try:
        r = subprocess.run(["gh"] + args, capture_output=True, text=True, encoding="utf-8", timeout=30, cwd=RAIZ)
        return r.stdout if r.returncode == 0 else None
    except (OSError, subprocess.SubprocessError):
        return None


def curto(txt):
    txt = " ".join(txt.split())
    return txt if len(txt) <= MAX_LINHA else txt[: MAX_LINHA - 3] + "..."


def secoes(corpo):
    """Os formulários do GitHub gravam cada campo como "### Rótulo" seguido do valor."""
    out, titulo = {}, ""
    for linha in corpo.replace("\r\n", "\n").split("\n"):
        if linha.startswith("### "):
            titulo = linha[4:].strip()
            out[titulo] = []
        elif titulo and linha.strip() and linha.strip() != VAZIO:
            out[titulo].append(linha.strip())
    return out


def resumo(corpo):
    marcados, desmarcados, aparelhos, notas = [], [], [], []
    for titulo, linhas in secoes(corpo).items():
        baixo = titulo.lower()
        if baixo.startswith("observa"):
            notas = linhas
            continue
        for linha in linhas:
            m = CAIXA.match(linha)
            if not m:
                continue
            feito, texto = m.group(1) != " ", m.group(2)
            if "<" in texto and ">" in texto:  # linha de exemplo do modelo, não preenchida
                continue
            if baixo.startswith("aparelho"):
                resultado = texto.split("resultado:", 1)[-1].strip()
                if feito or resultado:
                    aparelhos.append(f"{texto.split(' ')[0]} {resultado or 'sem resultado escrito'}")
            elif baixo.startswith("interruptor"):
                continue
            else:
                (marcados if feito else desmarcados).append(texto)
    linha = lambda nome, itens: curto(f"{nome} ({len(itens)}): " + ("; ".join(itens) or "nenhum"))
    return [
        linha("Marcados", marcados),
        linha("Desmarcados", desmarcados),
        linha("Aparelhos", aparelhos),
        curto("Observações: " + (" ".join(notas) or "nenhuma")),
    ]


def main(argv):
    if len(argv) != 1:
        print("Uso: python tools/ler_teste_semana.py <etiqueta>"); return 2
    etiqueta = argv[0]
    if re.match(r"^(preview|rc)\.\d+$", etiqueta):
        busca = etiqueta
    elif re.match(r"^v\d+\.\d+\.\d+(-(preview|rc)\.\d+)?$", etiqueta):
        busca = etiqueta
    else:
        print(f"Etiqueta '{etiqueta}' fora do padrão (vX.Y.Z-preview.N, preview.N ou rc.N)"); return 2
    # Sem "--search": a busca do GitHub demora a indexar uma issue recém-criada.
    achadas = gh(["issue", "list", "--state", "all", "--limit", "200", "--json", "number,title,state"])
    if achadas is None:
        print("GitHub CLI indisponível ou sem login (gh auth status)"); return 2
    # "preview.2" não pode pegar a "preview.21".
    exato = re.compile(r"^Teste d[ae] .*" + re.escape(busca) + r"(?![\d.])", re.I)
    certas = sorted((i for i in json.loads(achadas) if exato.search(i["title"])), key=lambda i: i["number"])
    if not certas:
        print(f'Nenhuma issue "Teste da {etiqueta}" encontrada'); return 1
    num = certas[-1]["number"]
    bruto = gh(["issue", "view", str(num), "--json", "number,title,state,body"])
    if bruto is None:
        print(f"Não foi possível ler a issue #{num}"); return 2
    issue = json.loads(bruto)
    estado = "aberta" if issue["state"].upper() == "OPEN" else "fechada"
    print(curto(f"#{issue['number']} {issue['title']} ({estado})"))
    print("\n".join(resumo(issue["body"] or "")))
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main(sys.argv[1:]))
