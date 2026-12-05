# Estado do projeto
Última atualização: 2026-12-05 · `main` após o PR #181

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: congelado até o fim da adaptação (A1 a A10); app sem mudanças até o ciclo C1
- Ciclo: C1 (a partir de sexta: data a confirmar, 17h) · Itens: ADRs 0024/0025/0029, Q0, T9
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: adaptação · Cota informada: 5% da semana e 3% da janela (2026-12-05, fim do A4; registrada no diário)
- Ideias sem triagem: 2 (`docs/progresso/ideias.log`)
- Em andamento: A5 (PR aberto): README, guias, pré-requisitos, matriz de dispositivos e modelos; F-1 (Dependabot, #183) e #181 mesclados
- Próxima tarefa: A6, briefing `docs/plano/briefings/PR_A6.md`; depois A10
- Bloqueios: —
- A resolver na adaptação: `--diagnose` não existe no código (rótulo do `bug.yml`, aguarda decisão; e T9); conferir RTSS 7.3.7 e o .NET do Playnite na fonte oficial (README); PR #171 fica ignorado (o projeto será reestruturado)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A8 · apagar os ramos de teste dos PRs #176 e #177 · DECISÃO · bloqueia: não

## Últimos PRs
- #181 e #183 — atualização do `xunit.runner.visualstudio` e título dos PRs do Dependabot (F-1)
- #182 — testes manuais em roteiros curtos, índice gerado e modelos das issues de teste (A4)
- #180 — skill `sunrise-ds` e checagens L1 de interface no job `rapido` (A7)

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
