# Estado do projeto
Última atualização: 2026-12-05 · notas da preview.23 em PR; falta mesclar e publicar

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.22` testada, com **bloqueante** aberto (D-DEFENDER-TRIGGER)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana (`preview.22`, #224): PC2a e F-4 ok; F-5 registrou e a música voltou; Defender bloqueou o Trigger; fechar o Playnite nem sempre encerra a transmissão (D-STREAM-NAO-PARA: Playnite já aberto, Sunshine trata como detached); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 27% da semana e 55% da janela (2026-12-05, fim do F-6c)
- Em andamento: D-DEFENDER-TRIGGER (ADR 0061; detalhes em `docs/progresso/problemas.log`). D-MUSICA-TELA: o Playnite **não** vem para a frente; registra `Detected screen settings changes` na troca (`playnite.log`). S4 e T10/PF7: faltam AP1 e AP3. T7: a confirmar JR3/JR4. Teste pendente: F-3 (#202). PF0 fora do orçamento
- Próxima tarefa: publicar a `preview.23` (notas em PR; issue #230; só com "pode publicar"). Não ler/hashear o Trigger da preview.22 no PC. Em seguida D-MUSICA-TELA, D-STREAM-NAO-PARA, Q1; CQ1 na segunda (2026-12-07)
- Bloqueios: D-DEFENDER-TRIGGER impede promover a `preview.22`
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial; 2 testes de Infrastructure falham com a tarefa elevada instalada

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder (formulário de 2026-12-05) · DADO · bloqueia: não (só o SS1)
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- Defender · WDSI `3845da77` "In progress": avisar quando mudar; cópia elevada e tarefa em quarentena (não restaurar nem clicar em Permitir até a preview.23) · DADO · bloqueia: não
- S4: Xbox (AP1) e notebook (AP3) no teste prático (`s4-controles-2.md`) · TESTE · e a % de cota (`/usage`) · DADO

## Últimos PRs
- #229 — F-6c: aviso de Trigger sumido
- #228 — F-6b: tarefa antiga pede reinstalar; aviso de auxiliar removido
- #227 — F-6a: auxiliar elevado separado do Trigger

## Pendente de teste no PC
- Issue #224: AP2 (BT-A, BT-B) e teste prático a confirmar; F-6b (`f6b-migracao-tarefa.md`) e F-6c (`f6c-trigger-sumido.md`) na preview.23; índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.22 (2026-12-05) · teste: **reprovada** (Defender, bloqueante); anterior aprovada: `preview.21` (#206)
- Próxima preview: preview.23 (a publicar; teste na #230) · o que entra: a correção do Defender (F-6a, F-6b, F-6c) · nas notas: Prep Command que aponte para o Trigger em `Program Files` para de funcionar ao reinstalar a permissão · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
