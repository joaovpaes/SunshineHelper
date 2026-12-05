# Estado do projeto
Última atualização: 2026-12-05 · publicação da v0.1.0-preview.22 (fechamento do C1)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado com a `preview.22` publicada; fase de teste no PC
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: `preview.22` pendente (#224); a `preview.21` (#206) sem erro percebido; log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 23% da semana e 20% da janela (2026-12-05, fim do #222)
- Ideias sem triagem: 1 (I11, testes pelo adb). última triagem em 2026-12-05 (ver ROADMAP e `ideias.log`)
- Em andamento: S4 e T10/PF7 (AP2 feito; faltam AP1 e AP3, `s4-controles-2.md`). T7 feito (API de JR3 e JR4 e abertura do JR3 pelo Playnite a confirmar). SS0: resposta da SignPath pendente. `ShortcutNames` fora das tomadas: levar no Q1. Teste no PC pendente: F-3 (#202), F-4, F-5, PC2a. Defeito importante aberto: D-MUSICA-TELA (o Playnite religa a música ao ser ativado; F-5 só registra; correção no C2 com essa evidência e o adendo do ADR 0022). PF0: fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: ler o resultado de #224 (linhas `front trace` do F-5); CQ1 só falta enviar ao Copilot (segunda, 2026-12-07); C2: D-MUSICA-TELA primeiro, depois Q1
- Bloqueios: —
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder por e-mail (formulário enviado em 2026-12-05) · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt` e `cota-blocos.txt` (Downloads) e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A9/A10 · Dependabot pode passar de 2 PRs/semana · DECISÃO · bloqueia: não
- S4 e teste da `preview.22` (#224): celular primeiro; Xbox (AP1) e notebook (AP3) no teste prático · TESTE · bloqueia: o D-MUSICA-TELA depende do F-5

## Últimos PRs
- #223 — notas da v0.1.0-preview.22
- #222 — F-5: registra quem passa pela frente (D-MUSICA-TELA)
- #221 — F-4: oculta o ID da Steam no pacote de diagnóstico
- #220 — AMB1: plugins .NET no projeto; exceção do analisador em pré-versão (ADR 0049)

## Pendente de teste no PC
- Issue #224 "Teste da v0.1.0-preview.22" (roteiros: `pc2a-overlay-tomadas.md`, `f4-steam-id.md`, `f5-front-trace.md`, BT-A e BT-B no AP2); índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.22 (2026-12-05) · teste: pendente (#224); anterior: `preview.21`, aprovada pelo autor (#206)
- Próxima preview: preview.23 · o que entra: correções do teste e o C2 · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
