#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Confere o docs/ESTADO.md, o CLAUDE.md e as .claude/rules/ (ROADMAP DOC6 e DOC5, zero tokens). Não grava nada; sai 1 se algo está errado.

Uso, na raiz do repositório: `python tools/checar_docs.py`

- CLAUDE.md: até 8 KB (regra nova vai para .claude/rules/ ou docs/regras/).
- Regras por pasta: cada .claude/rules/*.md tem `paths`, e todo padrão acha algum arquivo (senão nunca carrega).

No ESTADO.md:
- Tamanho: até 3,5 KB (o excedente vai para docs/historico/).
- IDs: todo ID citado aparece no ROADMAP (o atual ou os feitos, em docs/historico/), no problemas.log ou no ideias.log.
  Só conta como ID o que começa como um ID do plano: AP4, JR1 e HDR10 passam direto. "I43c" vale se o I43 existe.
- ADRs: todo número citado numa linha com "ADR" tem arquivo em docs/adr/.
- Problemas: um problema citado está em aberto no problemas.log, a fonte do ABERTOS.md. Fechou, sai do ESTADO.
- Próximo: é o primeiro item de "Agora". Numa sessão nova, o hook de abertura só mostra as primeiras linhas da seção.
"""
import glob, os, re, sys

import gerar_abertos

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
MAX_ESTADO = 3584
MAX_CLAUDE = 8192
ID = re.compile(r"(?<![\w-])(?:[A-Z]+\d*[a-z]?(?:-[A-Z0-9]+)+|[A-Z]+\d+)[a-z]?(?![\w-])")


def proximo_no_topo(estado):
    """True se o primeiro item de "## Agora" é o próximo passo. Sem a seção, não há o que conferir."""
    agora = re.search(r"^## Agora[ \t]*\n(.*?)(?=^## |\Z)", estado, re.M | re.S)
    return agora is None or agora.group(1).lstrip().startswith("- **Próximo")


def prefixo(id_):
    return re.match(r"[A-Z]*", id_).group(0)


def ids_das_tabelas(plano):
    """IDs da primeira coluna das tabelas que começam por "ID" ("CT2, CT3" são dois)."""
    ids, dentro = set(), None
    for linha in plano.splitlines():
        if not linha.startswith("|"):
            dentro = None
            continue
        celula = linha.split("|")[1].strip()
        if dentro is None:
            dentro = celula == "ID"
        elif dentro:
            ids.update(ID.findall(celula))
    return ids


def ids_do_log(log):
    """IDs da segunda coluna de um log separado por barras."""
    linhas = (linha.split("|") for linha in log.splitlines() if not linha.startswith("#"))
    return {c[1].strip() for c in linhas if len(c) > 2}


def conferir_estado(estado, plano, problemas, ideias, adrs):
    """Lista de erros. `plano` é o texto do ROADMAP mais o dos feitos; `adrs`, os números que têm arquivo."""
    erros = []
    tamanho = len(estado.encode("utf-8"))
    if tamanho > MAX_ESTADO:
        erros.append(f"{tamanho} bytes (limite {MAX_ESTADO}): leve o excedente para docs/historico/")
    if not proximo_no_topo(estado):
        erros.append('o primeiro item de "Agora" tem de ser "- **Próximo": a sessão nova só vê as primeiras linhas')
    do_plano = ids_das_tabelas(plano) | ids_do_log(ideias)
    com_problema = ids_do_log(problemas)
    prefixos = {prefixo(i) for i in do_plano | com_problema}
    conhecidos = do_plano | com_problema | set(ID.findall(plano))
    abertos = {a[0] for a in gerar_abertos.abertos(problemas)}
    for id_ in dict.fromkeys(ID.findall(estado)):
        if prefixo(id_) not in prefixos:
            continue
        if id_ not in conhecidos and re.sub(r"[a-z]$", "", id_) not in conhecidos:
            erros.append(f"{id_} não existe no ROADMAP, no problemas.log nem no ideias.log")
        elif id_ in com_problema - do_plano - abertos:
            erros.append(f"{id_} já foi fechado (não está no ABERTOS.md): tire do ESTADO ou reabra")
    citados = [n for linha in estado.splitlines() if "ADR" in linha for n in re.findall(r"(?<![\w#.-])\d{4}(?![\w.-])", linha)]
    erros += [f"ADR {n} não existe em docs/adr/" for n in dict.fromkeys(citados) if n not in adrs]
    return erros


def conferir_claude(texto):
    tamanho = len(texto.encode("utf-8"))
    if tamanho <= MAX_CLAUDE:
        return []
    return [f"{tamanho} bytes (limite {MAX_CLAUDE}): leve a regra para .claude/rules/ ou docs/regras/"]


def conferir_regra(texto, existe):
    """Erros do cabeçalho `paths` de uma regra; `existe(padrao)` diz se o padrão acha algum arquivo."""
    cabecalho = re.match(r"---\npaths:\n((?:  - \"[^\"]+\"\n)+)---\n", texto)
    if not cabecalho:
        return ["falta o cabeçalho com `paths` (uma lista de padrões entre aspas)"]
    return [f"nenhum arquivo em {p}" for p in re.findall(r'"([^"]+)"', cabecalho.group(1)) if not existe(p)]


def existe_arquivo(padrao):
    achados = glob.iglob(os.path.join(RAIZ, *padrao.split("/")), recursive=True)
    return any(os.path.isfile(a) for a in achados)


def ler(*partes):
    with open(os.path.join(RAIZ, *partes), encoding="utf-8-sig") as f:
        return f.read()


def main():
    feitos = sorted(glob.glob(os.path.join(RAIZ, "docs", "historico", "ROADMAP-feitos-*.md")))
    plano = "\n\n".join([ler("docs", "plano", "ROADMAP.md"), *(ler(f) for f in feitos)])
    adrs = {n[:4] for n in os.listdir(os.path.join(RAIZ, "docs", "adr")) if re.match(r"\d{4}-", n)}
    erros = {
        "docs/ESTADO.md": conferir_estado(ler("docs", "ESTADO.md"), plano, gerar_abertos.ler_log(),
                                          ler("docs", "progresso", "ideias.log"), adrs),
        "CLAUDE.md": conferir_claude(ler("CLAUDE.md")),
    }
    for regra in sorted(glob.glob(os.path.join(RAIZ, ".claude", "rules", "*.md"))):
        erros[f".claude/rules/{os.path.basename(regra)}"] = conferir_regra(ler(regra), existe_arquivo)
    for arquivo, lista in erros.items():
        for erro in lista:
            print(f"erro: {arquivo}: {erro}")
        if not lista:
            print(f"{arquivo}: OK")
    return 1 if any(erros.values()) else 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
