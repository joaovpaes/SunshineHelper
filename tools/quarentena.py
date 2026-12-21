#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Quarentena de teste instável (ROADMAP CI1, adendo do ADR 0036, zero tokens). Não altera nenhum arquivo.

Um teste em quarentena leva dois atributos no método:
    [Trait("Category", "Quarantine")]
    [Trait("Problem", "<ID em aberto no problemas.log>")]

Uso, na raiz do repositório:
- `python tools/quarentena.py conferir`: marcação completa e problema em aberto; sai 1 se algo está errado.
- `python tools/quarentena.py projetos`: projetos com teste em quarentena, numa linha (a CI usa).
- `python tools/quarentena.py resumo PASTA`: lê os TRX; falha vira aviso, e teste sem resultado sai 1 (a CI usa).
- `python tools/quarentena.py contar`: execuções verdes seguidas na main; com 20, o teste pode sair (usa o gh).
"""
import glob, io, json, os, re, subprocess, sys, zipfile
import xml.etree.ElementTree as ET
from collections import namedtuple

import gerar_abertos

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
VERDES = 20
ARTEFATO = "quarantine-results"
# Precisa do app aberto e de um passo próprio na CI: a quarentena não o roda.
SEM_SUPORTE = "SunshineHelper.UiTests"
MARCA = re.compile(r'Trait\(\s*"Category"\s*,\s*"Quarantine"\s*\)')
PROBLEMA = re.compile(r'Trait\(\s*"Problem"\s*,\s*"([^"]+)"\s*\)')
METODO = re.compile(r"^\s*public\s[^=;]*?(\w+)\s*\(")
CLASSE = re.compile(r"^\s*(?:(?:public|internal|sealed|abstract|partial)\s+)*class\s+(\w+)")
ESPACO = re.compile(r"^\s*namespace\s+([\w.]+)")

Teste = namedtuple("Teste", "nome problema projeto")


def ler_testes(codigo, projeto):
    """(testes em quarentena, erros) de um arquivo .cs. Só conta a marca em método."""
    testes, erros = [], []
    espaco = classe = ""
    atributos = []
    for numero, linha in enumerate(codigo.splitlines(), 1):
        if linha.strip().startswith("//"):
            continue
        if linha.strip().startswith("["):
            atributos.append(linha)
            continue
        if not linha.strip():
            continue
        juntos = "\n".join(atributos)
        atributos = []
        if m := ESPACO.match(linha):
            espaco = m.group(1)
        if m := CLASSE.match(linha):
            classe = m.group(1)
        if not MARCA.search(juntos):
            continue
        metodo, problema = METODO.match(linha), PROBLEMA.search(juntos)
        if not metodo or CLASSE.match(linha):
            erros.append(f"linha {numero}: a quarentena vai no método do teste, não na classe")
        elif not problema:
            erros.append(f'linha {numero}: falta [Trait("Problem", "<ID>")] em {metodo.group(1)}')
        else:
            testes.append(Teste(f"{espaco}.{classe}.{metodo.group(1)}", problema.group(1), projeto))
    return testes, erros


def ler_repositorio(raiz=RAIZ):
    testes, erros = [], []
    for caminho in sorted(glob.glob(os.path.join(raiz, "tests", "*.Tests", "**", "*.cs"), recursive=True)
                          + glob.glob(os.path.join(raiz, "tests", SEM_SUPORTE, "**", "*.cs"), recursive=True)):
        relativo = os.path.relpath(caminho, raiz).replace(os.sep, "/")
        partes = relativo.split("/")
        if "bin" in partes or "obj" in partes:
            continue
        with open(caminho, encoding="utf-8-sig") as f:
            achados, falhas = ler_testes(f.read(), "/".join(partes[:2]))
        testes += achados
        erros += [f"{relativo}, {falha}" for falha in falhas]
    return testes, erros


def conferir(testes, abertos):
    erros = [f"{t.nome}: o problema {t.problema} não está em aberto (corrigido? tire a marca)"
             for t in testes if t.problema not in abertos]
    return erros + [f"{t.nome}: a quarentena não roda os testes de {SEM_SUPORTE}"
                    for t in testes if t.projeto.endswith(SEM_SUPORTE)]


def ler_trx(texto):
    """{teste: passou?}. Um teste com vários casos só passa se todos passarem; pulado não conta."""
    resultados = {}
    for item in ET.fromstring(texto).findall(".//{*}UnitTestResult"):
        nome, saida = item.get("testName", "").split("(")[0], item.get("outcome")
        if saida == "NotExecuted":
            continue
        resultados[nome] = resultados.get(nome, True) and saida == "Passed"
    return resultados


def verdes_seguidos(nome, execucoes):
    """Passadas seguidas, da execução mais nova para trás. Execução sem o teste não conta nem zera."""
    total = 0
    for resultados in execucoes:
        if nome not in resultados:
            continue
        if not resultados[nome]:
            break
        total += 1
    return total


def resumo(testes, pasta):
    resultados = {}
    for caminho in glob.glob(os.path.join(pasta, "**", "*.trx"), recursive=True):
        with open(caminho, "rb") as f:
            resultados.update(ler_trx(f.read()))
    linhas, faltou = ["## Quarentena", "", "| Teste | Problema | Resultado |", "|---|---|---|"], False
    for t in testes:
        passou = resultados.get(t.nome)
        faltou |= passou is None
        texto = {True: "passou", False: "falhou (não bloqueia)", None: "sem resultado"}[passou]
        linhas.append(f"| {t.nome.rsplit('.', 1)[-1]} | {t.problema} | {texto} |")
        if passou is False:
            print(f"::warning::Quarentena: {t.nome} falhou ({t.problema}). Não bloqueia; a contagem volta a zero.")
        elif passou is None:
            print(f"::error::Quarentena: {t.nome} não rodou (a compilação falhou?).")
    print("\n".join(linhas))
    if destino := os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(destino, "a", encoding="utf-8") as f:
            f.write("\n".join(linhas) + "\n")
    return 1 if faltou else 0


def da_main(artefatos):
    """Só o que a main deste repositório produziu, do mais novo ao mais velho (um fork também pode ter uma "main")."""
    def vale(a):
        origem = a.get("workflow_run") or {}
        return (not a["expired"] and origem.get("head_branch") == "main"
                and origem.get("head_repository_id") == origem.get("repository_id"))
    return sorted(filter(vale, artefatos), key=lambda a: a["created_at"], reverse=True)


def gh(caminho):
    return subprocess.run(["gh", "api", caminho], check=True, capture_output=True).stdout


def baixar_execucoes():
    base = "repos/{owner}/{repo}/actions/artifacts"
    artefatos, pagina = [], 1
    while True:
        lote = json.loads(gh(f"{base}?name={ARTEFATO}&per_page=100&page={pagina}"))["artifacts"]
        artefatos += lote
        if len(lote) < 100:
            break
        pagina += 1
    for artefato in da_main(artefatos):
        resultados = {}
        with zipfile.ZipFile(io.BytesIO(gh(f"{base}/{artefato['id']}/zip"))) as z:
            for nome in z.namelist():
                if nome.endswith(".trx"):
                    resultados.update(ler_trx(z.read(nome)))
        yield resultados


def contar(testes):
    print("## Quarentena: execuções verdes seguidas na main\n")
    if not testes:
        print("Nenhum teste em quarentena.")
        return 0
    execucoes = []
    try:
        for resultados in baixar_execucoes():
            execucoes.append(resultados)
            if all(verdes_seguidos(t.nome, execucoes) >= VERDES or
                   any(r.get(t.nome) is False for r in execucoes) for t in testes):
                break
    except (OSError, subprocess.CalledProcessError) as erro:
        print(f"Não deu para ler os resultados do GitHub ({type(erro).__name__}).")
        return 0
    for t in testes:
        total = verdes_seguidos(t.nome, execucoes)
        fim = f"{VERDES} de {VERDES}: pode sair da quarentena" if total >= VERDES else f"{total} de {VERDES}"
        print(f"- {t.problema} · {t.nome.rsplit('.', 1)[-1]} · {fim}")
    return 0


def main(args):
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    comando = args[0] if args else ""
    if comando not in ("conferir", "projetos", "resumo", "contar") or (comando == "resumo") != (len(args) == 2):
        print(__doc__)
        return 2
    testes, erros = ler_repositorio()
    if comando == "projetos":
        print(" ".join(sorted({t.projeto for t in testes})))
        return 0
    if comando == "resumo":
        return resumo(testes, args[1])
    if comando == "contar":
        return contar(testes)
    erros += conferir(testes, {a[0] for a in gerar_abertos.abertos(gerar_abertos.ler_log())})
    for erro in erros:
        print(f"::error::Quarentena: {erro}")
    if not erros:
        print(f"quarentena: OK ({len(testes)} teste(s))")
    return 1 if erros else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
