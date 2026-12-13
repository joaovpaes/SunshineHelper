# Estado do projeto
Última atualização: 2026-12-12 · **`v0.1.0` estável publicada**; marco 0.2 em andamento

## Agora
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`. Visão e objetivos: ADR 0065. Bloqueios: nenhum
- Ciclo (decisão do João, 2026-12-10, opção D): **design primeiro**. UX-S1, S1, S2, E37 e E18a a E18o feitos (#383 a #402; detalhe no `diario.log` e em `docs/historico/ESTADO-ate-2026-12-11.md`). Overlay (E19) e cortina no ciclo seguinte; S3 antes do E24; S8 feito (parte com um monitor)
- **Objetivo do ciclo (João, 2026-12-12):** fechar o 0.2 inteiro antes de gerar a preview; o que precisar de correção se corrige nela
- **Regra do João (2026-12-10):** o PDF do protótipo é o objetivo, sem inferir design (CLAUDE.md, Interface). Comparação: `docs/plano/briefings/comparacao/` (local)
- **Feito:** E19c/E19d/E18p (#405 a #409) e o E12 inteiro (#410 a #413; ADR 0035 aceito). Falta do E18: dependentes de função nova, cortina, monitor virtual e as 5 abas do editor; ícones de "Restaurar" e do Playnite provisórios (Home). Modo resgate completo: E13 (0.3)
- **E23 (cortina) em andamento** (ADR 0034): E23a a E23e e E23-LOJA-QUIETA mesclados (#414 a #416, #418 a #420). S3 feito (`docs/matriz-launchers.md`; arte do launcher e "jogo que não pega o foco" adiados até caso real). Interruptor `transitions.curtain` desligado.
- **E24 (launchers silenciosos) em andamento:** plano no adendo E24 do ADR 0034 (briefing local `PR_E24.md`). E24a (catálogo e regras) mesclado (#423); E24b (detecção, módulo, fechar após 5 min, interruptor `transitions.silentLaunchers`) mesclado (#424) e provado no AP4; E24c (linha `launcher#6407` por jogo) feito. E24d (tela) espera a página no protótipo (decisão do João, opção A). Aberto no `problemas.log`: E23-AVISO-INICIO
- **E25 (ambiente de sessão) feito:** plano no adendo E25 do ADR 0034. E25a (barra de tarefas oculta, módulo `session-taskbar`, interruptor `transitions.hideTaskbar` desligado) mesclado (#426); E25b (fundo preto, módulo `session-backdrop`, interruptor `transitions.blackBackdrop` desligado) mesclado (#427); os dois provados no AP4. E25c (só lê a regra "Não perturbe ao jogar" e escreve `dnd#6504` no log) mesclado (#428). A linha `dnd#6504` se confere num teste no tablet com a versão da `main` (o PC está com a `v0.1.0`)
- **S8 feito** (parte com um monitor, `docs/plano/s8-resultado.md`); vários monitores (S8b, E38, E39) no 0.4 (adendo do ADR 0050)
- **E27 e E19 feitos** (#430 a #434; `overlay.rtssWarning` desligado; ícone por aparelho = ideia I23)
- **Próximo (João, 2026-12-12, opção A):** editor de perfil (E18), depois UX3/UX4, E47, E46. E18q (campo `curtain`, `schemaVersion` 3, adendo do ADR 0060) · E18r cortina respeita `show` e usa o cartão (**os dois feitos**, #435 e #436) · E18s editor com abas (**feito**, #437) · E18s2 não salvo, erros e confirmações (**feito**, #438) · E18t-1 coluna "Como fica na cortina" e miniaturas (**feito**, #439) · E18t-2a aba Cartão da cortina e Duplicar com o cartão (**feito**, #440) · E18t-2b botão "Ver a cortina" (**feito**, #441); o editor de perfil terminou. **UX3/UX4 feitos** (#442; UX4 já estava na proteção da `main`; aberturas reais do overlay passaram de 150 ms no `freeze-ms`, observar), **E47 feito** (`tablet_adb.ps1 run` dá PASS/FAIL; celular sem prova), **próximo: E46**. Sem "Monitor virtual" até o 0.4
- **Só depois da interface completa (João, 2026-12-11):** I19, I20 e D-OVERLAY-PLAYNITE-ENTRADA (primeiro um teste automatizado que reproduza). I16 (Hz no perfil) só depois do 0.2, com adendo aos ADRs 0050 e 0024
- CI instável: D-CI-CONSUMO-LIMITE (normal 0,10 a 0,17%, limite 0,2%): o `perf-smoke.json` agora traz `windowCpuPercent`; na próxima falha, ler antes de repetir (início alto = aquecimento; espalhado = trabalho em repouso) · `OverlayRenderingTests...draws_the_same_picture_twice` (E18a, ler `pixels differ`) e D-CI-SMOKE-FATAL-20S (`problemas.log`)
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040); na estável, 6 interruptores ligados (`OnByDefault`), `diagnostics.markProblem` desligado
- Pendências: `baseline.json` do PF4 · D-DIAG-SETTINGS-BOM
- D-PLAYNITE-SAFEMODE resolvido (#417, ADR 0062 adendo 9); o João liga `launcher.clearPlayniteSafeStart` no dia a dia
## Último teste no PC
- 2026-12-09: `v0.1.0-rc.1` no AP4 (JR1 a JR4), tudo ok, 0 ERROR; issue #379 fechada por decisão do João. A `v0.1.0` é o mesmo commit (8b08e67)
- Teste só no tablet (AP4, adendo 2 do ADR 0053). Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar a proposta ADR 0050 (a 0060 foi aprovada; adendo de 2026-12-12 já leva o E38 para o 0.4) · DECISÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia
- LIMP · decisões da limpeza pós-v0.1 (tabela no corpo do PR): exemplo de jogo no texto de UI, teste instável A/B, E48 A/B, interruptores ligados, spikes do S1 · DECISÃO · não bloqueia
- E18-CONTROLE · aba Controle do editor de perfil: seguir o protótipo (sem − / + do tempo; combos gravados só no Salvar) ou manter · DECISÃO · não bloqueia o E18s2

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum)

## Versões
- Estável: **`v0.1.0`** (2026-12-09, commit 8b08e67) · Candidata: (nenhuma) · Preview: (nenhuma)
- No GitHub só existe a `v0.1.0`: as versões e etiquetas preview e rc não estão mais lá. Números antigos continuam sem reuso (lista em `docs/releases/`)

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-09.md` traz o marco 0.1 inteiro
