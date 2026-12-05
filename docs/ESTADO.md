# Estado do projeto
Última atualização: 2026-12-05 · `main` após o PR #182

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: congelado até o fim da adaptação (A1 a A10); app sem mudanças até o ciclo C1
- Ciclo: C1 (a partir de sexta: data a confirmar, 17h) · Itens: ADRs 0024/0025/0029, Q0, T9
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: adaptação · Cota informada: 3% da semana e 21% da janela (2026-12-04, fim do A9; registrada no diário)
- Ideias sem triagem: 2 (`docs/progresso/ideias.log`)
- Em andamento: — (A4 mesclado, PR #182: roteiros em `docs/testes/`, `tools/gerar_indices.py`, modelos de issue de teste e rótulos)
- Próxima tarefa: A5, briefing `docs/plano/briefings/PR_A5.md`; depois A6 → A10
- Bloqueios: —
- A resolver na adaptação: modelo de PR e `CONTRIBUTING.md` citam regras antigas (A5); `--diagnose` não existe no código (A5, bloco do `bug.yml`, e T9); PR #171 fica ignorado (o projeto será reestruturado)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A8 · apagar os ramos de teste dos PRs #176 e #177 · DECISÃO · bloqueia: não

## Últimos PRs
- #182 — testes manuais em roteiros curtos, índice gerado e modelos das issues de teste (A4)
- #180 — skill `sunrise-ds` e checagens L1 de interface no job `rapido` (A7)
- #179 — hooks do Claude Code, `verificar_rapido.ps1`, `fechar_pr.py` e `conferir_ambiente.py` (A9)
- #175 — esteira essencial: `rapido`, `windows` condicional, resumo de erros, título do PR, pacote `testar-pr` (A8)

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
