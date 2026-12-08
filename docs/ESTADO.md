# Estado do projeto
Última atualização: 2026-12-08 · E48d (histórico em `docs/historico/ESTADO-ate-2026-12-08.md`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Ciclo: C1 em fase de teste; C2, C3, C5 e E48 (TA0 a TA7, catraca de cobertura) feitos e mesclados. Ciclo fecha por objetivo (ADR 0055); medição de cota por PR encerrada (adendo 3): cota só quando o João informar
- S-ADB feito e mesclado (#337): `tools/tablet_adb.ps1` dirige o AP4 pelo cabo; resultado em `docs/plano/s-adb-resultado.md`
- E48a feito (PR #338): cobertura do App medida fora do processo (coverlet.console nos passos `--ui-test` e FlaUI; FlaUI fecha o app com WM_QUIT): 0% → 69,4%, linha de base 68,5
- E48b: a falha "Playnite was started a second time" (run 47966324063) contava os inícios na hora; a espera de 10 s do #330 já resolveu (19 CIs verdes desde então). O PR da E48b blinda o Playnite de mentira contra o `shutdown.flag` ainda aberto
- E48c feita (PR #340): corte aprovado pelo João e aplicado no índice: 25 roteiros a conferir (E48d), 16 essenciais ao 0.1 (E48e restauração, E48f pausa, E48g administrador e overlay; f8 no S-ADB), 20 em "melhoria contínua" (`docs/plano/e48c-corte-roteiros.md`)
- E48d feita: os 25 roteiros do grupo 1 conferidos e marcados "automatizado"; sobras em melhoria contínua, `uso-do-dia-a-dia.md` (Foco do overlay, Extensão do Playnite) e uma na E48e (app reaberto solta o jogo de administrador pausado)
- **Próximo passo: fila 1 = E48e**, depois E48f e E48g, Q4 e interruptores no AP4 (`docs/testes/`)
- Visão e objetivos: ADR 0065 (escopo: adendo ao 0041)
- Bloqueios: nenhum. Diagnósticos de 2026-12-06 resolvidos (F-7, F-8; a provar no AP4)
- Interruptores novos, desligados: `overlay.freezeFirst`, `launcher.restartOpenPlaynite`, `audio.mutePlayniteDuringGame`, `diagnostics.markProblem`
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial; a `preview.24` instalada não lê o `settings.json` v2 (0 perfil; a `preview.25` resolve)

## Último teste no PC
- Feito em 2026-12-06: o João confirmou todos os testes e fechou as issues #206, #224, #230 e #239. `preview.24`: porteiro, extensão 0.3.0 e transmissão sem aviso do Defender (só SmartScreen) ok; fechar o Playnite encerra a transmissão. Falta o resultado escrito do AP2
- Daqui em diante só teste no tablet (AP4, adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia. Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar as propostas ADR 0050 e 0060 · DECISÃO · não bloqueia
- CQ1 · enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum)

## Versões
- Estável: (nenhuma) · Candidata: (nenhuma) · Preview atual: `v0.1.0-preview.24` (2026-12-06, validada); próxima: `preview.25`
- Dependabot #241 (EventLog 11, major) aberto, só a pedido

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-08.md` traz a linha "Próxima tarefa" de C2 a TA7 e a lista de PRs
