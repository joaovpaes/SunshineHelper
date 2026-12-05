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
    - Situação: testado no PC | pendente | a confirmar
Cada roteiro tem de 1 a 5 passos (lista numerada ou, sem ela, linhas de tabela "| 1 |").
O índice de ADRs entra no PR A6.
"""
import os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
TESTES = os.path.join(RAIZ, "docs", "testes")
FORA = {"INDICE.md", "matriz-compatibilidade.md"}
SITUACOES = ("testado no PC", "pendente", "a confirmar")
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
    corpo = texto.split("\n```")[0]
    # Os passos são a lista numerada; um roteiro sem lista usa as linhas numeradas de uma tabela.
    passos = len(re.findall(r"(?m)^\d+\. ", corpo)) or len(re.findall(r"(?m)^\| *\d+ *\|", corpo))
    if not 1 <= passos <= MAX_PASSOS:
        erros.append(f"{nome}: {passos} passos (de 1 a {MAX_PASSOS})")
    if erros:
        return None, erros
    celulas = [f"[{titulo.group(1).strip()}]({nome})", *(valores[c] for c in CAMPOS)]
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
        "[matriz-compatibilidade.md](matriz-compatibilidade.md).",
        "",
        "| Roteiro | ID ou PR | Versão | Situação |",
        "|---|---|---|---|",
        *linhas,
    ]) + "\n"
    return os.path.join(TESTES, "INDICE.md"), texto, erros


def main(argv):
    conferir = "--check" in argv
    caminho, texto, erros = indice_testes()
    for erro in erros:
        print("ERRO:", erro)
    if erros:
        return 1
    rel = os.path.relpath(caminho, RAIZ).replace(os.sep, "/")
    atual = ler(caminho) if os.path.exists(caminho) else None
    if conferir:
        if atual != texto:
            print(f"ERRO: {rel} está desatualizado; rode: python tools/gerar_indices.py")
            return 1
        print(f"OK: {rel} em dia.")
        return 0
    with open(caminho, "w", encoding="utf-8", newline="\n") as f:
        f.write(texto)
    print("Gerado:", rel)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
