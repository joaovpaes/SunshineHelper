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

## Adendo (2026-12-05, aceito pelo autor): analisador de C# em pré-versão no plugin `dotnet`

- **Problema:** o `lsp.json` do plugin `dotnet` 0.2.7 baixa o `roslyn-language-server` com `--prerelease`; no NuGet, em
  2026-12-05, o pacote não tinha nenhuma versão estável. Contraria "só original e estável" (esta decisão e o ADR 0041).
- **Decisão:** exceção só para esse analisador. É da Microsoft, roda apenas na sessão de desenvolvimento e não entra no
  app, no instalador nem na CI. Os três plugins ficam, no escopo do projeto.
- **Riscos:** a versão baixada pode mudar sem aviso e falhar; a saída é desligar o plugin `dotnet` (os outros dois não
  dependem dele). Quando houver versão estável e o plugin a usar, a exceção acaba.
- **PR:** AMB1.

## Alternativas consideradas

- **Instalar o pacote completo de skills .NET:** custo de contexto alto, pouco uso.
- **Sem plugins:** o Claude lê arquivos inteiros para achar definições.

## Consequências

`docs/regras/dependencias-e-plataforma.md` aponta este ADR na parte de plugins e MCP.
