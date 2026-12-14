#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Confere se o ambiente do Claude Code tem os plugins e o MCP recomendados (seção 51 do plano), sem gastar tokens.

Uso (na raiz do repositório; o hook SessionStart roda sozinho):
    python tools/conferir_ambiente.py
Saída: até 8 linhas. Para cada item: OK, FALTA (com o comando de instalação), NÃO VERIFICADO ou EVITAR.
Os itens só passam a ser cobrados a partir do ciclo indicado (lido de docs/ESTADO.md); antes disso, aparecem como
"ainda não" para não misturar mudanças com a adaptação. Nunca falha: código de saída sempre 0.
"""
import os, re, shutil, subprocess, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
MARKETPLACE = "dotnet/skills"
RECOMENDADOS = [  # (tipo, nome, a partir do ciclo, para que serve, como instalar)
    ("plugin", "dotnet", 1, "servidor de linguagem do C# (achar definições sem ler arquivos inteiros)",
     "/plugin › Discover › dotnet (marketplace dotnet/skills) › escopo do projeto"),
    ("plugin", "dotnet-diag", 1, "critérios de performance (P13)",
     "/plugin › Discover › dotnet-diag (marketplace dotnet/skills) › escopo do projeto"),
    ("plugin", "dotnet-advanced", 1, "P/Invoke e chamadas ao Windows (M28)",
     "/plugin › Discover › dotnet-advanced (marketplace dotnet/skills) › escopo do projeto"),
    ("mcp", "microsoft-learn", 2, "documentação oficial de Win32, WPF e .NET",
     "claude mcp add --transport http microsoft-learn https://learn.microsoft.com/api/mcp"),
]
EVITAR = ["dotnet-test", "dotnet-skills", "github", "playwright", "serena", "windows-mcp", "superpowers"]


def rodar(args):
    try:
        r = subprocess.run(args, capture_output=True, text=True, timeout=20, cwd=RAIZ)
        return r.stdout.lower() if r.returncode == 0 else None
    except (OSError, subprocess.SubprocessError):
        return None


def ciclo_atual():
    try:
        txt = open(os.path.join(RAIZ, "docs", "ESTADO.md"), encoding="utf-8-sig").read()
    except OSError:
        return 0
    if re.search(r"congelad", txt, re.I) and not re.search(r"congelamento encerrado", txt, re.I):
        return 0
    m = re.search(r"Ciclo:\s*C(\d+)", txt)
    return int(m.group(1)) if m else 0


def build_tools():
    """Linha sobre as ferramentas de C++ que o NativeAOT usa para publicar no PC (só Windows)."""
    padrao = os.path.join(os.environ.get("SystemDrive", "C:") + os.sep, "Program Files (x86)",
                          "Microsoft Visual Studio", "Installer", "vswhere.exe")
    vswhere = shutil.which("vswhere") or (padrao if os.path.isfile(padrao) else None)
    achou = vswhere and rodar([vswhere, "-products", "*", "-requires",
                               "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath"])
    if achou and achou.strip():
        return "  OK            Build Tools com C++ (NativeAOT)"
    return "  FALTA         Build Tools com C++ (NativeAOT) · ver CONTRIBUTING.md, Ambiente"


def tem(saida, nome):
    return re.search(r"(^|[^a-z0-9-])" + re.escape(nome) + r"([^a-z0-9-]|$)", saida) is not None


def main():
    ciclo = ciclo_atual()
    plugins = rodar(["claude", "plugin", "list"])
    mcps = rodar(["claude", "mcp", "list"])
    linhas, faltas = [], 0
    for tipo, nome, desde, para, como in RECOMENDADOS:
        saida = plugins if tipo == "plugin" else mcps
        if ciclo < desde:
            linhas.append(f"  ainda não     {nome} ({para}) · entra no ciclo C{desde}")
        elif saida is None:
            linhas.append(f"  NÃO VERIFICADO {nome} · sem acesso ao comando claude")
        elif tem(saida, nome):
            linhas.append(f"  OK            {nome}")
        else:
            faltas += 1
            linhas.append(f"  FALTA         {nome} ({para}) · instalar: {como}")
    extras = [n for n in EVITAR if (plugins and tem(plugins, n)) or (mcps and tem(mcps, n))]
    if extras:
        linhas.append("  EVITAR        instalado e não recomendado: " + ", ".join(extras) + " (seção 51 do plano)")
    if os.name == "nt":
        linhas.append(build_tools())
    print(f"Ambiente do Claude · ciclo {'C' + str(ciclo) if ciclo else 'adaptação'}")
    print("\n".join(linhas[:7]))
    if faltas:
        print(f"  => avise o usuário: {faltas} item(ns) recomendado(s) faltando (marketplace: {MARKETPLACE})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
