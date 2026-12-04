# Estado do projeto
Última atualização: 2026-12-04 · A7 em andamento (ramo `docs/a7-sunrise-ds`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: congelado até o fim da adaptação (A1 a A10); app sem mudanças até o ciclo C1
- Ciclo: C1 (a partir de sexta: data a confirmar, 17h) · Itens: ADRs 0024/0025/0029, Q0, T9
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: adaptação · Cota informada: 3% da semana e 21% da janela (2026-12-04, fim do A9; registrada no diário)
- Ideias sem triagem: 2 (`docs/progresso/ideias.log`)
- Em andamento: A7 (PR #180 em rascunho): skill `sunrise-ds` instalada (15 arquivos OK) e checagens L1 em `tools/ui/`; `rapido` vermelho até a decisão sobre 3 falhas do próprio design system (contraste `Info` e `Danger` sobre o tint em `SurfaceRaised`, tema escuro; opção marcada do segmentado sem contorno de foco)
- Próxima tarefa: concluir o A7 (briefing `docs/plano/briefings/PR_A7.md`); depois A4 → A5 → A6 → A10; resumo de abertura (A9.5) conferido no A7
- Bloqueios: —
- A resolver na adaptação: modelo de PR e `CONTRIBUTING.md` citam regras antigas (A5); `--diagnose` não existe no código (A5, bloco do `bug.yml`, e T9); PR #171 fica ignorado (o projeto será reestruturado)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A7 · o que fazer com as 3 falhas do design system · DECISÃO · bloqueia: sim (mesclar o A7)
- A8 · apagar os ramos de teste dos PRs #176 e #177 · DECISÃO · bloqueia: não

## Últimos PRs
- #179 — hooks do Claude Code, `verificar_rapido.ps1`, `fechar_pr.py` e `conferir_ambiente.py` (A9)
- #175 — esteira essencial: `rapido`, `windows` condicional, resumo de erros, título do PR, pacote `testar-pr` (A8)
- #174 — `ROADMAP.md`, `MAPA-DO-CODIGO.md` e índice de ADRs até 0060 (A3)
- #173 — `ESTADO.md` enxuto, diários e relatório de progresso (A2)

## Pendente de teste no PC
- `docs/testes-manuais.md`, "Ainda pendente" (os roteiros por ID em `docs/testes/` ainda não existem); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
