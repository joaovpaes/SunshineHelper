# Estado do projeto
Última atualização: 2026-12-05 · D-STREAM-NAO-PARA: ADR 0062 (#236)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.23` testada no PC; D-DEFENDER-TRIGGER resolvido (#230)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana (`preview.23`, #230): transmite e encerra sem aviso do Defender (só SmartScreen); F-6b e F-6c ok (aviso aparece e some). Da `preview.22` (#224): PC2a e F-4 ok; F-5 registrou e a música voltou; D-STREAM-NAO-PARA; log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 29% da semana e 9% da janela (2026-12-05, fim do #234)
- Em andamento: D-STREAM-NAO-PARA: causa confirmada (Playnite já aberto antes da sessão → Sunshine o trata como solto); decisão A, ADR 0062 (#236): porteiro `SunshineHelper.LaunchWait.exe`; falta o PR do código (projeto, testes, guia; corrige a aspa sobrando `start"`/`end"` no apps.json). D-MUSICA-TELA: causa provada (opção "Silenciar quando em segundo plano" do Playnite); decisão A (adendo 6 do ADR 0022): contorno no guia, extensão 0.3.0 sem código de música (#234); teste na preview.24; ideia I12 (assistente desmarca). S4 e T10/PF7: faltam AP1 e AP3. T7: a confirmar JR3/JR4. Teste pendente: F-3 (#202). PF0 fora do orçamento
- Próxima tarefa: D-STREAM-NAO-PARA (código, Sonnet · médio, pelo ADR 0062), Q1; CQ1 na segunda (2026-12-07)
- Bloqueios: nenhum
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial; 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 e Defender · avisar quando a SignPath responder (formulário de 2026-12-05) ou o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da preview.22 · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- D-MUSICA-TELA · licença para abrir um aviso (issue) do defeito no repositório do Playnite · DECISÃO · bloqueia: não
- S4: Xbox (AP1) e notebook (AP3) no teste prático (`s4-controles-2.md`) · TESTE · e a % de cota (`/usage`) · DADO

## Últimos PRs
- #236 — ADR 0062: porteiro da transmissão (D-STREAM-NAO-PARA)
- #234 — D-MUSICA-TELA: extensão 0.3.0 sem código de música; contorno no guia (adendo 6 do ADR 0022)
- #231 — notas da preview.23

## Pendente de teste no PC
- Issue #230 (preview.23): BT-A/BT-B no AP2 sem registro; teste prático AP1 e AP3; índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.23 (2026-12-05) · teste: parcial, sem bloqueante (#230); anterior aprovada: `preview.21` (#206); `preview.22` reprovada
- Próxima preview: preview.24 · o que entra: a definir · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
