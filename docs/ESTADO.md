# Estado do projeto
Última atualização: 2026-12-05 · F-6a em PR (#227)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.22` testada, com **bloqueante** aberto (D-DEFENDER-TRIGGER)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana (`preview.22`, #224): PC2a e F-4 ok; F-5 registrou e a música voltou; o Defender pôs o Trigger em quarentena e a transmissão não abriu (autor liberou); fechar o Playnite nem sempre encerra a transmissão (D-STREAM-NAO-PARA: Playnite já aberto, Sunshine trata como detached); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 24% da semana e 32% da janela (2026-12-05, início do F-6a)
- Em andamento: D-DEFENDER-TRIGGER (decidido ADR 0061, opção A; `Behavior:Win32/Persistence.A!ml` ligado à tarefa elevada instalada às 20:20:59; Trigger sem mudança desde a `preview.21`). D-MUSICA-TELA: o Playnite **não** vem para a frente; registra `Detected screen settings changes` na troca (`playnite.log`). S4 e T10/PF7: faltam AP1 e AP3. T7: a confirmar JR3/JR4. Teste pendente: F-3 (#202). PF0 fora do orçamento
- Próxima tarefa: mesclar o #227 (F-6a); depois F-6b (plano com Opus): ler a ação da tarefa e mostrar "precisa reinstalar" sem usar a antiga; `install`/`uninstall` apagam a cópia antiga do Trigger; avisos de arquivo removido. **Nenhuma preview antes do F-6b.** Não ler/hashear o Trigger da preview.22 no PC. Depois D-MUSICA-TELA, D-STREAM-NAO-PARA, Q1; CQ1 na segunda (2026-12-07)
- Bloqueios: D-DEFENDER-TRIGGER impede promover a `preview.22`
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial; 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder (formulário de 2026-12-05) · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- Defender · WDSI `3845da77` "In progress": avisar quando mudar; cópia elevada e tarefa em quarentena (não restaurar nem clicar em Permitir até o F-6b); "Wacatac" (preview.8) segue permitido no PC · DADO · bloqueia: não
- S4: Xbox (AP1) e notebook (AP3) no teste prático (`s4-controles-2.md`) · TESTE · e a % de cota (`/usage`) · DADO

## Últimos PRs
- #225 — publicação e teste da preview.22; aviso do Defender nas notas
- #223 — notas da v0.1.0-preview.22
- #222 — F-5: registra quem passa pela frente (D-MUSICA-TELA)
- #221 — F-4: oculta o ID da Steam no pacote de diagnóstico

## Pendente de teste no PC
- Issue #224: AP2 (BT-A, BT-B) e teste prático a confirmar; índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.22 (2026-12-05) · teste: **reprovada** (Defender, bloqueante); anterior aprovada: `preview.21` (#206)
- Próxima preview: preview.23 · o que entra: a correção do Defender e o C2 · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
