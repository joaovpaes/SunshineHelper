# Estado do projeto
Última atualização: 2026-12-05 · F-5 (registro para o D-MUSICA-TELA)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: em 2026-12-05 o autor não percebeu erro na `preview.21` (#206; roteiros não confirmados um a um); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 · Cota informada: 23% da semana e 20% da janela (2026-12-05, fim do #222)
- Ideias sem triagem: 1 (I11, testes pelo adb). Triagem de 2026-12-05: aceitas E41 a E45 (C2, C3 e C6, ver ROADMAP); I6, I7, I8 e I10 para depois (I-A8-1/2 regravadas como I9/I10)
- Em andamento: T7 feito (#218; API de JR3 e JR4 e abertura do JR3 pelo Playnite a confirmar). S4 (AP2 testado em 2026-12-05, na matriz; `s4-controles-2.md` (AP1, AP3) na fase de teste). SS0 feito (resposta da SignPath pendente). PC2a-2 mesclado (#210; `ShortcutNames` fora das tomadas: levar no Q1). `pc2a-overlay-tomadas.md` entra na preview.22. F-3 (#202) com teste no PC pendente. T10: BT-A, BT-B e a rodada sem o app (PF7) feitas no AP2: mesmo comportamento; faltam os outros aparelhos. F-4 (#221) corrige o D-DIAG-STEAMID (adiantado a pedido do autor); teste no PC pendente (`f4-steam-id.md`). Defeito importante aberto: D-MUSICA-TELA (o Playnite religa a música ao ser ativado e a extensão 0.2.0 não tem efeito; F-5, #222, só registra quem passa pela frente; teste em `f5-front-trace.md`; correção no C2 com essa evidência, junto do adendo do ADR 0022). PF0 (#199): fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: fechar o C1 (preview.22, em sessão nova); CQ1 só falta enviar ao Copilot (segunda, 2026-12-07); S4, T10 e PF7 no AP1 e AP3 na fase de teste; C2: D-MUSICA-TELA primeiro, depois Q1
- Bloqueios: —
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder por e-mail (formulário enviado em 2026-12-05) · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt` e `cota-blocos.txt` (Downloads) e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A9/A10 · Dependabot pode passar de 2 PRs/semana · DECISÃO · bloqueia: não
- S4 · fase de teste: `s4-controles-2.md` no Xbox (AP1) e no notebook (AP3) · TESTE · bloqueia: não

## Últimos PRs
- #222 — F-5: registra quem passa pela frente (D-MUSICA-TELA)
- #221 — F-4: oculta o ID da Steam no pacote de diagnóstico
- #220 — AMB1: plugins .NET no projeto; exceção do analisador em pré-versão (ADR 0049)
- #218 — T7: jogos de referência na matriz
- #216 — T10 e PF7 no celular (AP2), mesclado
- #215 — resultado do S4 no celular e cotas do #214 e #215, mesclado

## Pendente de teste no PC
- Issue #206 "Teste da v0.1.0-preview.21"; roteiros em `docs/testes/INDICE.md` (Q0, T9a a T9d, M25, F-2, F-3, BT-A e BT-B); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.21 (2026-12-05) · teste: aprovada pelo autor (sem erro percebido; #206)
- Próxima preview: preview.22 · o que entra: F-4 (#221), F-5 (#222) e o restante a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
