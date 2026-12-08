# Estado do projeto
Última atualização: 2026-12-08 · limpeza da documentação pós-TA (histórico em `docs/historico/ESTADO-ate-2026-12-08.md`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Ciclo: C1 em fase de teste; C2, C3, C5 e E48 (TA0 a TA7, catraca de cobertura) feitos e mesclados. Cota informada: semana 60%, janela 1% (2026-12-08, fim da TA7). O ciclo fecha por objetivo e a reserva de fechamento é ~8% (adendo do ADR 0055, 2026-12-08). Medição de cota por PR no `docs/progresso/cota.log` (adendo 2 do ADR 0055): `fechar_pr.py inicio` no começo, `--semana/--janela` no fim
- **Próximo passo: S-ADB** (spike do tablet AP4 pelo cabo USB). **Exige o tablet e o PC do João**: não dá para fazer na nuvem nem pelo celular; retomar em casa. Depois dele: Q4 e interruptores no AP4 (roteiros em `docs/testes/`)
- Bloqueios: nenhum. Diagnósticos de 2026-12-06 resolvidos (F-7, F-8; a provar no AP4)
- Interruptores novos, desligados: `overlay.freezeFirst`, `launcher.restartOpenPlaynite`, `audio.mutePlayniteDuringGame`, `diagnostics.markProblem`
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial

## Último teste no PC
- Feito em 2026-12-06: o João confirmou todos os testes e fechou as issues #206, #224, #230 e #239. `preview.24`: porteiro, extensão 0.3.0 e transmissão sem aviso do Defender (só SmartScreen) ok; fechar o Playnite encerra a transmissão. Falta o resultado escrito do AP2
- Daqui em diante só teste no tablet (AP4, adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia. Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar as propostas ADR 0050 e 0060 · DECISÃO · não bloqueia
- CQ1 · enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia
- Em casa · (1) apagar a branch `ccr-492507a3-khv6ik` no GitHub (Branches, lixeira): LEMBRAR o João ao abrir a sessão nova; (2) S-ADB com o tablet AP4 e o PC · AÇÃO + TESTE · (2) bloqueia o próximo passo

## Versões
- Estável: (nenhuma) · Candidata: (nenhuma) · Preview atual: `v0.1.0-preview.24` (2026-12-06, validada); próxima: `preview.25`
- Dependabot #241 (EventLog 11, major) aberto, só a pedido

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-08.md` traz a linha "Próxima tarefa" de C2 a TA7 e a lista de PRs
