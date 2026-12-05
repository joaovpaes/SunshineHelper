# Estado do projeto
Última atualização: 2026-12-05 · teste da v0.1.0-preview.22 (Defender acusa o Trigger)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.22` testada, com **bloqueante** aberto (D-DEFENDER-TRIGGER)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana (`preview.22`, #224): PC2a e F-4 ok; F-5 registrou e a música voltou; o Defender pôs o Trigger em quarentena (autor liberou); log em `%LOCALAPPDATA%\SunshineHelper\logspp.log`
- Fase do ciclo: teste do C1 · Cota informada: 23% da semana e 20% da janela (2026-12-05, fim do #222)
- Ideias sem triagem: 1 (I11, testes pelo adb). última triagem em 2026-12-05 (ver ROADMAP e `ideias.log`)
- Em andamento: D-DEFENDER-TRIGGER (`Behavior:Win32/Persistence.A!ml`; 20:22 pelo `sunshine.exe`, 20:30 numa cópia recém-baixada; arquivo igual ao publicado; Trigger sem mudança desde a `preview.21`, que não teve detecção neste PC). D-MUSICA-TELA: o Playnite **não** vem para a frente; registra `Detected screen settings changes` na troca (`playnite.log`). S4 e T10/PF7: faltam AP1 e AP3. T7: a confirmar JR3/JR4. SS0: sem resposta da SignPath. Teste pendente: F-3 (#202). `ShortcutNames` fora das tomadas (Q1). PF0 fora do orçamento (246 MB em repouso; p95 do overlay)
- Próxima tarefa: correção do D-DEFENDER-TRIGGER (diagnóstico primeiro; sem burlar o antivírus); depois D-MUSICA-TELA com a evidência nova, depois Q1; CQ1: enviar ao Copilot (segunda, 2026-12-07)
- Bloqueios: D-DEFENDER-TRIGGER impede promover a `preview.22`
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder por e-mail (formulário enviado em 2026-12-05) · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt` e `cota-blocos.txt` (Downloads) e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- Defender · enviar o Trigger à Microsoft como falso positivo (WDSI) · AÇÃO · bloqueia: sim · A9/A10: Dependabot pode passar de 2 PRs/semana · DECISÃO
- S4: Xbox (AP1) e notebook (AP3) no teste prático (`s4-controles-2.md`) · TESTE · e a % de cota (`/usage`) · DADO

## Últimos PRs
- #223 — notas da v0.1.0-preview.22
- #222 — F-5: registra quem passa pela frente (D-MUSICA-TELA)
- #221 — F-4: oculta o ID da Steam no pacote de diagnóstico
- #220 — AMB1: plugins .NET no projeto; exceção do analisador em pré-versão (ADR 0049)

## Pendente de teste no PC
- Issue #224: AP2 (BT-A, BT-B) e teste prático a confirmar; índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.22 (2026-12-05) · teste: **reprovada** (Defender, bloqueante); anterior aprovada: `preview.21` (#206)
- Próxima preview: preview.23 · o que entra: a correção do Defender e o C2 · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
