#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Gera os índices da documentação (zero tokens).

Uso, na raiz do repositório:
    python tools/gerar_indices.py            reescreve os índices
    python tools/gerar_indices.py --check    não grava; sai 1 se um índice está desatualizado ou um roteiro é inválido

Índice de testes (docs/testes/INDICE.md): lido do cabeçalho de cada docs/testes/<id>.md:
    # Título
    - ID ou PR: ...
    - Versão: ...
    - Situação: testado no PC | pendente | a confirmar | a automatizar | automatizado | melhoria contínua |
                  dia a dia | arquivado
    - Destino: ...   (obrigatório em "a automatizar" e "automatizado": o ID do PR do E48, ex.: TA2; nas outras, opcional:
                      "melhoria contínua" fica fora do 0.1 e ganha teste quando a área for mexida (E48c), "dia a dia"
                      aponta o item de docs/testes/uso-do-dia-a-dia.md, "arquivado" diz por quê)
Cada roteiro tem de 1 a 5 passos (lista numerada ou, sem ela, linhas de tabela "| 1 |").

Índice de ADRs (docs/adr/README.md): escrito à mão, só conferido. Cada docs/adr/NNNN-*.md (menos o 0000) tem o
cabeçalho padrão ("# NNNN. Título", "- Status: ...", "- Data: ...") e uma linha na tabela do índice, e vice-versa;
a primeira palavra do status no arquivo e no índice é a mesma.

Problemas em aberto (docs/progresso/ABERTOS.md): gerado do problemas.log por tools/gerar_abertos.py.
"""
import os, re, sys

import gerar_abertos

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
TESTES = os.path.join(RAIZ, "docs", "testes")
FORA = {"INDICE.md", "matriz-compatibilidade.md", "uso-do-dia-a-dia.md", "regressao-15min.md"}
SITUACOES = ("testado no PC", "pendente", "a confirmar", "a automatizar", "automatizado", "melhoria contínua", "dia a dia",
             "arquivado")
COM_DESTINO = ("a automatizar", "automatizado")
CAMPOS = ("ID ou PR", "Versão", "Situação")
MAX_PASSOS = 5


def ler(caminho):
    with open(caminho, encoding="utf-8-sig") as f:
        return f.read()


def roteiro(nome):
    """Devolve (linha do índice, lista de erros) de um arquivo de roteiro."""
    texto = ler(os.path.join(TESTES, nome))
    erros = []
    titulo = re.search(r"(?m)^# (.+)$", texto)
    valores = {}
    for campo in CAMPOS:
        m = re.search(rf"(?m)^- {campo}:[ \t]*(\S.*?)[ \t]*$", texto)
        if m:
            valores[campo] = m.group(1)
        else:
            erros.append(f"{nome}: falta a linha '- {campo}: ...'")
    if not titulo:
        erros.append(f"{nome}: falta o título '# ...'")
    if valores.get("Situação") not in (None, *SITUACOES):
        erros.append(f"{nome}: situação deve ser uma de: {', '.join(SITUACOES)}")
    destino = re.search(r"(?m)^- Destino:[ \t]*(\S.*?)[ \t]*$", texto)
    if valores.get("Situação") in COM_DESTINO and not destino:
        erros.append(f"{nome}: situação '{valores['Situação']}' pede a linha '- Destino: TAn'")
    corpo = texto.split("\n```")[0]
    # Os passos são a lista numerada; um roteiro sem lista usa as linhas numeradas de uma tabela.
    passos = len(re.findall(r"(?m)^\d+\. ", corpo)) or len(re.findall(r"(?m)^\| *\d+ *\|", corpo))
    if not 1 <= passos <= MAX_PASSOS:
        erros.append(f"{nome}: {passos} passos (de 1 a {MAX_PASSOS})")
    if erros:
        return None, erros
    celulas = [f"[{titulo.group(1).strip()}]({nome})", *(valores[c] for c in CAMPOS), destino.group(1) if destino else "—"]
    return "| " + " | ".join(c.replace("|", "/") for c in celulas) + " |", []


def indice_testes():
    linhas, erros = [], []
    for nome in sorted(os.listdir(TESTES)):
        if nome.endswith(".md") and nome not in FORA:
            linha, novos = roteiro(nome)
            erros += novos
            if linha:
                linhas.append(linha)
    texto = "\n".join([
        "# Índice de testes",
        "",
        "Gerado por `python tools/gerar_indices.py`: não edite à mão. Matriz por jogo:",
        "[matriz-compatibilidade.md](matriz-compatibilidade.md). O que só se vê usando:",
        "[uso-do-dia-a-dia.md](uso-do-dia-a-dia.md). Passada final no AP4: [regressao-15min.md](regressao-15min.md).",
        "",
        "Situação: **pendente** e **a confirmar** são do João; **a automatizar** vira teste no PR do Destino (épico E48);",
        "**melhoria contínua** fica fora do 0.1 e ganha teste quando a área for mexida (E48c); "
        "**dia a dia** sai do passo a passo e vai para a lista de uso; **arquivado** já foi provado ou superado.",
        "",
        "| Roteiro | ID ou PR | Versão | Situação | Destino |",
        "|---|---|---|---|---|",
        *linhas,
    ]) + "\n"
    return os.path.join(TESTES, "INDICE.md"), texto, erros


ADR = os.path.join(RAIZ, "docs", "adr")
STATUS_ADR = ("proposta", "aceita", "planejada", "substituída", "rejeitada")


def palavra_status(texto):
    m = re.match(r"\s*([^\W\d_]+)", texto)
    return m.group(1).lower() if m else ""


def conferir_adrs():
    """Devolve a lista de erros entre os arquivos de ADR e a tabela de docs/adr/README.md."""
    erros, arquivos = [], {}
    for nome in sorted(os.listdir(ADR)):
        m = re.match(r"(\d{4})-[a-z0-9-]+\.md$", nome)
        if not m or m.group(1) == "0000":
            continue
        numero = m.group(1)
        if numero in arquivos:
            erros.append(f"docs/adr: dois arquivos com o número {numero}")
        texto = ler(os.path.join(ADR, nome))
        if not re.search(rf"(?m)^# {numero}\. \S", texto):
            erros.append(f"docs/adr/{nome}: falta o título '# {numero}. ...'")
        status = re.search(r"(?m)^- Status:[ \t]*(\S.*)$", texto)
        if not re.search(r"(?m)^- Data:[ \t]*\S", texto):
            erros.append(f"docs/adr/{nome}: falta a linha '- Data: ...'")
        if not status:
            erros.append(f"docs/adr/{nome}: falta a linha '- Status: ...'")
        arquivos[numero] = palavra_status(status.group(1)) if status else ""
    indice = {}
    for numero, situacao in re.findall(r"(?m)^\| (\d{4}) \|[^|]*\| ([^|]*) \|[^|]*\|\s*$", ler(os.path.join(ADR, "README.md"))):
        if numero in indice:
            erros.append(f"docs/adr/README.md: o ADR {numero} aparece duas vezes")
        indice[numero] = palavra_status(situacao)
    for numero in sorted(set(arquivos) | set(indice)):
        if numero not in indice:
            erros.append(f"docs/adr/README.md: falta a linha do ADR {numero}")
        elif numero not in arquivos:
            erros.append(f"docs/adr: a linha {numero} do índice não tem arquivo")
        elif indice[numero] not in STATUS_ADR:
            erros.append(f"docs/adr/README.md: status do ADR {numero} deve começar por {', '.join(STATUS_ADR)}")
        elif arquivos[numero] != indice[numero]:
            erros.append(f"ADR {numero}: status '{arquivos[numero]}' no arquivo e '{indice[numero]}' no índice")
    return erros


def main(argv):
    conferir = "--check" in argv
    caminho, texto, erros = indice_testes()
    erros += conferir_adrs()
    for erro in erros:
        print("ERRO:", erro)
    if erros:
        return 1
    velhos = 0
    for caminho, texto in ((caminho, texto), (gerar_abertos.ABERTOS, gerar_abertos.texto(gerar_abertos.ler_log()))):
        rel = os.path.relpath(caminho, RAIZ).replace(os.sep, "/")
        atual = ler(caminho) if os.path.exists(caminho) else None
        if not conferir:
            with open(caminho, "w", encoding="utf-8", newline="\n") as f:
                f.write(texto)
            print("Gerado:", rel)
        elif atual != texto:
            print(f"ERRO: {rel} está desatualizado; rode: python tools/gerar_indices.py")
            velhos += 1
        else:
            print(f"OK: {rel} em dia.")
    if conferir and not velhos:
        print("OK: docs/adr/README.md confere com os arquivos.")
    return 1 if velhos else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
