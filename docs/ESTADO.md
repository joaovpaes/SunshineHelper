# Estado do projeto
Última atualização: 2026-12-05 · PR do A10 (fim da adaptação)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: adaptação concluída no A10; congelamento encerrado: o app volta a mudar no ciclo C1
- Ciclo: C1 (a partir de sexta: data a confirmar, 17h) · Itens: ADRs 0024/0025/0029, Q0, T9
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 (abre depois do merge do A10) · Cota informada: 7% da semana e 18% da janela (2026-12-05, fim do A6)
- Ideias sem triagem: 5 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1, I2, I3)
- Em andamento: A10 (manutenção automática: Dependabot, rótulos, fluxo semanal, publicação)
- Próxima tarefa: abrir o ciclo C1 (ADRs 0024/0025/0029, Q0, T9), em sessão nova
- Bloqueios: —
- A resolver: no T9 (C1), **criar** o `--diagnose` (não existe; registrado no ADR 0038 e no ROADMAP) e atualizar o rótulo do `bug.yml`; conferir RTSS 7.3.7 e o .NET do Playnite na fonte oficial (README); PR #171 fica ignorado (o projeto será reestruturado)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A10 · Dependabot pode abrir mais de 2 PRs por semana sem mudar o `dependabot.yml` · DECISÃO · bloqueia: não
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A8 · apagar os ramos de teste dos PRs #176 e #177 · DECISÃO · bloqueia: não
- A10 · auditoria: completar IDs no ROADMAP, critério do 0.2 e título "Limite declarado"; instalar 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não

## Últimos PRs
- A10 — auto-merge do Dependabot, rótulos de área, fluxo semanal, `checar_publicacao.py` e `ler_teste_semana.py`
- #185 — ADRs 0024 a 0060 escritos e índice conferido pela CI (A6)
- #184 — escopo novo no README e nos guias, matriz de dispositivos e modelos (A5)
- #181 e #183 — atualização do `xunit.runner.visualstudio` e título dos PRs do Dependabot (F-1)
- #182 — testes manuais em roteiros curtos, índice gerado e modelos das issues de teste (A4)

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
