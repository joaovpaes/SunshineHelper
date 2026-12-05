# 0049. Plugins e MCP no Claude: dotnet, dotnet-diag, dotnet-advanced e Microsoft Learn; conferência automática; regra de permanência

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1 · C1 (AMB1) e C2 (AMB2)
- Relacionados: 0041 (só original e estável), 0055 (cota)

## Contexto

Plugins e servidores MCP podem poupar leitura de arquivos, mas os MCPs carregam as definições das ferramentas em toda
mensagem e gastam cota; skills só carregam quando a tarefa pede.

## Decisão

**Regra:** instalar só o que cobre uma lacuna que o CLI, os scripts e a CI ainda não cobrem, e só de projeto original e
estável (ADR 0041).

| Item | Tipo | Para quê | Quando |
|---|---|---|---|
| `dotnet` (dotnet/skills) | Plugin | Servidor de linguagem do C#: achar definições sem ler arquivos inteiros | C1 (AMB1) |
| `dotnet-diag` | Plugin | Critérios de performance (P13) | C1 (AMB1) |
| `dotnet-advanced` | Plugin | P/Invoke e chamadas ao Windows (M28) | C1 (AMB1) |
| Microsoft Learn (`https://learn.microsoft.com/api/mcp`) | MCP | Documentação oficial de Win32, WPF e .NET | C2 (AMB2) |

- **Não recomendar:** `dotnet-test` inteiro (MSTest; o projeto usa xUnit v3); Aaronontheweb/dotnet-skills completo;
  GitHub MCP (o `gh` e o resumo da CI bastam); MCPs de navegador, banco ou chat; Serena; Windows-MCP; superpowers; forks
  e versões nightly.
- **Conferência automática:** `tools/conferir_ambiente.py` roda no SessionStart. FALTA: mostrar o passo de instalação;
  EVITAR: explicar por que e como remover; "NÃO VERIFICADO · sem acesso ao comando claude" (do C1 em diante) não é
  FALTA: pedir antes a instalação do CLI.
- **Regra de permanência:** o autor roda `/usage` antes e depois de instalar; a coluna cota do diário mostra a
  tendência; se num ciclo a cota por PR subir sem queda nas falhas da CI, propor a remoção e um adendo neste ADR.

## Alternativas consideradas

- **Instalar o pacote completo de skills .NET:** custo de contexto alto, pouco uso.
- **Sem plugins:** o Claude lê arquivos inteiros para achar definições.

## Consequências

`docs/regras/dependencias-e-plataforma.md` aponta este ADR na parte de plugins e MCP.
