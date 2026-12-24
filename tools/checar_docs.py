#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Confere o docs/ESTADO.md, o CLAUDE.md, as .claude/rules/ e o docs/MAPA-DO-CODIGO.md (ROADMAP DOC6, DOC5 e REF10, zero tokens).
Não grava nada; sai 1 se algo está errado.

Uso, na raiz do repositório: `python tools/checar_docs.py`

- CLAUDE.md: até 8 KB (regra nova vai para .claude/rules/ ou docs/regras/).
- Regras por pasta: cada .claude/rules/*.md tem `paths`, e todo padrão acha algum arquivo (senão nunca carrega).
- Mapa do código: todo caminho citado existe, e toda pasta de src/ com código tem ao menos uma entrada.

No ESTADO.md:
- Tamanho: até 3,5 KB (o excedente vai para docs/historico/).
- IDs: todo ID citado aparece no ROADMAP (o atual ou os feitos, em docs/historico/), no problemas.log ou no ideias.log.
  Só conta como ID o que começa como um ID do plano: AP4, JR1 e HDR10 passam direto. "I43c" vale se o I43 existe.
- ADRs: todo número citado numa linha com "ADR" tem arquivo em docs/adr/.
- Problemas: um problema citado está em aberto no problemas.log, a fonte do ABERTOS.md. Fechou, sai do ESTADO.
- Próximo: é o primeiro item de "Agora". Numa sessão nova, o hook de abertura só mostra as primeiras linhas da seção.
"""
import fnmatch, glob, os, re, subprocess, sys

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


ATALHO = re.compile(r"`([\w.]+/)` = `([^`]+/)`")
CODIGO = re.compile(r"[\w.*-]*\.(cs|csproj|xaml|py|ps1|cmd|sh)$")


def achados_no_mapa(citado, arquivos):
    """Os arquivos que um caminho do mapa aponta: arquivo, `pasta/`, `padrão*`, `Nome.cs` solto ou `.Parte.cs`."""
    if citado.endswith("/"):
        return {a for a in arquivos if a.startswith(citado)}
    if "*" in citado:
        return set(fnmatch.filter(arquivos, citado)) if "/" in citado else set()
    if "/" in citado:
        return {citado} & arquivos
    nomes = {a: a.rsplit("/", 1)[-1] for a in arquivos}
    return {a for a, nome in nomes.items() if nome == citado or (citado.startswith(".") and nome.endswith(citado))}


def conferir_mapa(texto, arquivos):
    """Erros do mapa do código. `arquivos` são todos os do repositório; os atalhos (`A/`) vêm da legenda do próprio mapa."""
    atalhos = dict(ATALHO.findall(texto))
    raizes = {a.split("/", 1)[0] for a in arquivos if "/" in a}
    erros, com_entrada = [], set()
    for citado in dict.fromkeys(re.findall(r"`([^`\s]+)`", ATALHO.sub("", texto))):
        inicio, barra, resto = citado.partition("/")
        caminho = atalhos.get(inicio + barra, inicio + barra) + resto
        base = caminho.removesuffix("(.cs)")
        if not (barra and (inicio + barra in atalhos or inicio in raizes)) and not CODIGO.search(base):
            continue  # nome de classe, arquivo que o app grava, código de log
        partes = [achados_no_mapa(c, arquivos) for c in ((base,) if base == caminho else (base, base + ".cs"))]
        if not all(partes):
            erros.append(f"`{citado}` não existe")
        com_entrada.update(a.rsplit("/", 1)[0] for a in set().union(*partes) if "/" in a)
    pastas = {a.rsplit("/", 1)[0] for a in arquivos if a.startswith("src/") and a.endswith(".cs")}
    return erros + [f"a pasta {p}/ tem código e nenhuma entrada" for p in sorted(pastas - com_entrada)]


def arquivos_do_git():
    """Os arquivos do repositório, com os novos ainda não gravados e sem os apagados."""
    comando = ["git", "-C", RAIZ, "ls-files", "-z", "--cached", "--others", "--exclude-standard"]
    saida = subprocess.run(comando, capture_output=True, check=True).stdout.decode("utf-8")
    return {a for a in saida.split("\0") if a and os.path.exists(os.path.join(RAIZ, a))}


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
        "docs/MAPA-DO-CODIGO.md": conferir_mapa(ler("docs", "MAPA-DO-CODIGO.md"), arquivos_do_git()),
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
