# Estado do projeto
Última atualização: 2026-12-06 · Q1b mesclado (#246)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.24` publicada (2026-12-06), aguardando teste no PC (#239); `preview.23` testada (#230)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana (`preview.23`, #230): transmite e encerra sem aviso do Defender (só SmartScreen); F-6b e F-6c ok (aviso aparece e some). Da `preview.22` (#224): PC2a e F-4 ok; F-5 registrou e a música voltou; D-STREAM-NAO-PARA; log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 33% da semana e 21% da janela (2026-12-06, fim do T2)
- Em andamento: D-STREAM-NAO-PARA: código do porteiro `SunshineHelper.LaunchWait.exe` mesclado (#237, ADR 0062); teste na preview.24, issue #239 (`docs/testes/d-stream-nao-para.md`). D-MUSICA-TELA: causa provada (opção "Silenciar quando em segundo plano" do Playnite); decisão A (adendo 6 do ADR 0022): contorno no guia, extensão 0.3.0 sem código de música (#234); teste na preview.24; ideia I12 (assistente desmarca). S4 e T10/PF7: faltam AP1 e AP3. T7: a confirmar JR3/JR4. Teste pendente: F-3 (#202). PF0 fora do orçamento
- Próxima tarefa: Q1 feito (Q1a #244, Q1b #246, Q1c #248: `OverlayFreeze`, `OverlayInputGate` e `OverlaySession` na Application, sem mudar comportamento). T2 feito (#251, aguarda mesclar). Próximo no ROADMAP: abrir a triagem do ciclo e escolher o item seguinte do C2 (Q2 depende das ADR 0029 e 0030). CQ1 na segunda (2026-12-07)
- Bloqueios: nenhum
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial; 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 e Defender · avisar quando a SignPath responder (formulário de 2026-12-05) ou o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da preview.22 · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q2, C4; o Q1 não muda comportamento)
- D-MUSICA-TELA · licença para abrir um aviso (issue) do defeito no repositório do Playnite · DECISÃO · bloqueia: não
- S4: Xbox (AP1) e notebook (AP3) no teste prático (`s4-controles-2.md`) · TESTE · e a % de cota (`/usage`) · DADO

## Últimos PRs
- #251 — T2: `tools/simular_sessao.ps1` (aberto)
- #248 — Q1c: `OverlaySession` na Application (fecha o Q1)
- #246 — Q1b: `OverlayInputGate` na Application
- #246 — Q1b: `OverlayInputGate` (botões, espera de soltar, suspensão dos combos) na Application
- #244 — Q1a: tomadas do overlay e `OverlayFreeze` na Application; teste de arquitetura
- #236 — ADR 0062: porteiro da transmissão (D-STREAM-NAO-PARA)
- #234 — D-MUSICA-TELA: extensão 0.3.0 sem código de música; contorno no guia (adendo 6 do ADR 0022)

## Pendente de teste no PC
- Issue #239 (preview.24): porteiro, extensão 0.3.0, BT-A/BT-B no AP2; teste prático AP1 e AP3. Issue #230 (preview.23): BT-A/BT-B no AP2 sem registro; índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.24 (2026-12-06) · teste: porteiro, extensão 0.3.0 e transmissão sem aviso do Defender ok (#239); falta o resultado escrito do AP2 e AP1/AP3; anterior: `preview.23`, parcial, sem bloqueante (#230); aprovada: `preview.21` (#206); `preview.22` reprovada. Dependabot #241 (EventLog 11, major) aberto, só a pedido
- Próxima preview: preview.25 · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
