---
paths:
  - "docs/**"
  - "CLAUDE.md"
  - ".claude/**"
---

# Documentos
- **Onde a regra mora:** ligada a uma pasta, em `.claude/rules/` (com `paths`); de tema sem pasta, em `docs/regras/`, com uma
  linha no mapa do `CLAUDE.md`. Nunca direto no `CLAUDE.md`, que tem teto de 8 KB.
- **Limites:** `python tools/checar_docs.py` confere o `CLAUDE.md` (8 KB) e o `docs/ESTADO.md` (3,5 KB, IDs, problemas em
  aberto). O excedente do ESTADO vai para `docs/historico/`, que não se lê na rotina.
- **Próximo no topo:** o primeiro item de "Agora", no ESTADO, é sempre `- **Próximo`. Numa sessão nova (`/clear`), a abertura só mostra
  as primeiras linhas da seção (o `checar_docs.py` confere).
- **Gerados, nunca à mão:** `ABERTOS.md`, `docs/testes/INDICE.md` (`python tools/gerar_indices.py`) e
  `matriz-compatibilidade.md` (`tools/gerar_matriz.py`). Os `.log` de `docs/progresso/` só mudam pelo `tools/fechar_pr.py`,
  e não se leem na rotina.
- Regras completas do autor: no Projeto do Claude ("regras-git-github.md", "padrao-modelo-esforco.md"), fora do repositório.
- **Fora do git:** `docs/plano/briefings/`. O PDF do Documento de Planejamento é referência: não ler inteiro.
- Precisou mais de uma vez de algo fora do ESTADO e dos índices: propor um resumo para os índices (ADR 0032).
- ADR: skill `sh-novo-adr`. Diagrama: skill `sh-diagramas`.
