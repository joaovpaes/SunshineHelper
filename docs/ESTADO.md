# Estado do projeto
Última atualização: 2026-12-08 · E48g (histórico em `docs/historico/ESTADO-ate-2026-12-08.md`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Ciclo: C1 em fase de teste; C2, C3, C5 e E48 (TA0 a TA7, catraca de cobertura) feitos e mesclados. Ciclo fecha por objetivo (ADR 0055); medição de cota por PR encerrada (adendo 3): cota só quando o João informar
- S-ADB feito e mesclado (#337): `tools/tablet_adb.ps1` dirige o AP4 pelo cabo; resultado em `docs/plano/s-adb-resultado.md`
- E48a a E48e feitas (#338 a #342): cobertura do App medida, corte dos 61 roteiros (`docs/plano/e48c-corte-roteiros.md`), grupo 1 conferido, `scripts/ci-smoke-restore.ps1` (app derrubado e erro fatal: o PC volta)
- E48f e E48g feitas (#343, #344): Sair da bandeja solta o jogo congelado; os 7 roteiros de administrador e overlay e as 2 sobras conferidos contra os testes e marcados "automatizado"; `CloseGameRound` prova que o Select + Y solta o jogo pausado antes de fechar. Grupo 2 do corte pronto, só o f8 fica no S-ADB
- **Próximo passo: Q4 e interruptores no AP4** (`docs/testes/`): versão da `main` em `C:\Projetos\Preview` (no lugar da `preview.24`), 4 chaves ligadas; S-ADB2 corrigiu o `tablet_adb.ps1` (`docs/plano/s-adb-resultado.md`). Falta escolher o jogo e rodar
- Visão e objetivos: ADR 0065 (escopo: adendo ao 0041)
- Bloqueios: nenhum. Diagnósticos de 2026-12-06 resolvidos (F-7, F-8; a provar no AP4)
- Interruptores novos, desligados: `overlay.freezeFirst`, `launcher.restartOpenPlaynite`, `audio.mutePlayniteDuringGame`, `diagnostics.markProblem`
- A resolver: a `preview.24` regravou o `settings.json` em v1 com 1 perfil às 19:11 de 08/12 (o app da `main` lê). RTSS 7.3.7 e .NET do Playnite na fonte oficial; a `preview.24` instalada não lê o `settings.json` v2 (0 perfil; a `preview.25` resolve)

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
