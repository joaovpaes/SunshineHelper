# Estado do projeto
Última atualização: 2026-12-14 · **`v0.1.0` estável publicada**; marco 0.2 em andamento

## Agora
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`. Visão e objetivos: ADR 0065. Bloqueios: nenhum
- Ciclo (decisão do João, 2026-12-10, opção D): **design primeiro**. UX-S1, S1, S2, E37 e E18a a E18o feitos (#383 a #402; detalhe no `diario.log` e em `docs/historico/ESTADO-ate-2026-12-11.md`). Overlay (E19) e cortina no ciclo seguinte; S3 antes do E24; S8 feito (parte com um monitor)
- **Objetivo do ciclo (João, 2026-12-12):** fechar o 0.2 inteiro antes de gerar a preview; o que precisar de correção se corrige nela
- **Regra do João (2026-12-10):** o PDF do protótipo é o objetivo, sem inferir design (CLAUDE.md, Interface). Comparação: `docs/plano/briefings/comparacao/` (local)
- **Feito:** E19c/E19d/E18p (#405 a #409) e o E12 inteiro (#410 a #413; ADR 0035 aceito). Falta do E18: dependentes de função nova, cortina, monitor virtual e as 5 abas do editor; ícones de "Restaurar" e do Playnite provisórios (Home). Modo resgate completo: E13 (0.3)
- **E23 (cortina) em andamento** (ADR 0034): E23a a E23e e E23-LOJA-QUIETA mesclados (#414 a #416, #418 a #420). S3 feito (`docs/matriz-launchers.md`; arte do launcher e "jogo que não pega o foco" adiados até caso real). Interruptor `transitions.curtain` desligado.
- **E24 (launchers silenciosos) em andamento:** plano no adendo E24 do ADR 0034 (briefing local `PR_E24.md`). E24a (catálogo e regras) mesclado (#423); E24b (detecção, módulo, fechar após 5 min, interruptor `transitions.silentLaunchers`) mesclado (#424) e provado no AP4; E24c (linha `launcher#6407` por jogo) feito. E24d (tela) espera a página no protótipo (decisão do João, opção A). Aberto no `problemas.log`: E23-AVISO-INICIO
- **E25 (ambiente de sessão) feito:** plano no adendo E25 do ADR 0034. E25a (barra de tarefas oculta, módulo `session-taskbar`, interruptor `transitions.hideTaskbar` desligado) mesclado (#426); E25b (fundo preto, módulo `session-backdrop`, interruptor `transitions.blackBackdrop` desligado) mesclado (#427); os dois provados no AP4. E25c (só lê a regra "Não perturbe ao jogar" e escreve `dnd#6504` no log) mesclado (#428). Linha `dnd#6504` conferida no AP4 (2026-12-12)
- **S8 feito** (parte com um monitor, `docs/plano/s8-resultado.md`); vários monitores (S8b, E38, E39) no 0.4 (adendo do ADR 0050)
- **E27 e E19 feitos** (#430 a #434; `overlay.rtssWarning` desligado; ícone por aparelho = ideia I23)
- **Feito (João, 2026-12-12, opção A):** editor de perfil E18q a E18t-2b (#435 a #441), UX3/UX4 (#442; aberturas reais do overlay passaram de 150 ms no `freeze-ms`, observar), E47 (`tablet_adb.ps1 run` dá PASS/FAIL; celular sem prova); E46 retirado (adendo do ADR 0063). **E23-CORTINA-DIALOGO** (2026-12-13, opção A): caixa de pergunta à frente tira a cortina (adendo do ADR 0034), #444 mesclado e **provado no AP4** (2026-12-13). E23-AVISO-INICIO: registro do aviso (`curtain#6306`, extensão 1.3.1); esperar repetir com o log novo. Sem "Monitor virtual" até o 0.4
- **Só depois da interface completa (João, 2026-12-11):** I19, I20 e D-OVERLAY-PLAYNITE-ENTRADA (primeiro um teste automatizado que reproduza). I16 (Hz no perfil) só depois do 0.2, com adendo aos ADRs 0050 e 0024
- **João (2026-12-13, opção A): publicar a `v0.2.0-preview.1` com o que está pronto**; itens abertos (E24d, resto do E23 e do E18, E6, overlay > 150 ms) ficam para as próximas previews, e as correções vêm depois. Ele guarda parte da cota para o defeito do overlay. Na fila (`problemas.log`): D-OVERLAY-PLAYNITE-ENTRADA (não reproduzido por ele; o combo LS+RS chega ao Playnite antes de o overlay abrir) e D-STREAM-NAO-PARA reaberto (Playnite em modo janela aberto antes: Sair do Jogo não fecha; causa provada no AP4)
- **`v0.2.0-preview.1` publicada** (2026-12-13, #450; issue #449). **E47, teste completo no tablet ajustado no AP4** (#451, 2026-12-13): **rodado inteiro pelo João** (31 min, 35 casos, 10 com falha); o Control Resonant ficou aberto porque a sessão do JR3 falhou ao começar (D-SNAPSHOT-EM-USO, 2ª vez). Roteiro corrigido (2026-12-13): o bloco para se a sessão não aplicar e a recusa de resolução pelo driver não conta como erro no fim; falta ver no próximo teste completo. Defeitos do app que ele achou (`problemas.log`): D-OVERLAY-PLAYNITE-ENTRADA (reproduzido; um A no overlay chega a abrir jogo), D-TELA-CONFERENCIA-ANTIGA, D-SNAPSHOT-EM-USO (2 vezes; **corrigido no #452**, 2026-12-13, com teste) e D-OVERLAY-FECHA-SOZINHO (1 vez; a brecha da troca do arquivo, suspeita, também fechada no #452; confirmar no próximo teste completo)
- **D-PLAYNITE-CONTROLE-SAIDA (João, 2026-12-13, opção A):** causa provada no AP4 (`problemas.log`, adendo do ADR 0035). **mesclado (#448, 2026-12-13)**: módulo `playnite-input`, chave `playnite.reactivate` desligada; build do ramo provado no AP4
- **D-OVERLAY-PLAYNITE-ENTRADA (2026-12-13, "pode seguir"):** causa provada no AP4 (troca de tela e janela de progresso do Playnite o reativam atrás do overlay); **mesclado (#454)** (serviço `PlayniteOverlayQuiet`, chave `playnite.quietUnderOverlay` desligada, adendo 2 do ADR 0035), build do ramo provado no AP4. **D-TELA-CONFERENCIA-ANTIGA (2026-12-13):** causa provada pelo `app.log` (a conferência de 3 s de uma troca anterior repunha 3840x2160 quando o pedido novo achava a tela já certa); correção com teste no PR #455 (2 brechas: pedido que achava a tela certa e troca de HDR antes do pedido; contador `DisplayChangeTurns`), **provada no AP4** com o build do ramo (3/3), **mesclado (#455)**. **D-OVERLAY-FECHAR-SEGUNDO-A (2026-12-14, "pode seguir" = opção A):** o 2º A se perdia num quadro lento do overlay (teste reproduz); correção e linha `overlay#2002` no ramo `fix/d-overlay-fechar-segundo-a`; **mesclado (#456)**, **provado no AP4** com o build do ramo (JR1 e JR3, 13 casos sem falha; quadros de até 690 ms no log, sobretudo nas telas Ajustes e Perfis: observar). **D-OVERLAY-NOME-BOTAO (2026-12-14):** textos L3/R3 → LS/RS, com teste (a nota da tela Controle segue "L3 + R3", como no protótipo); PR aberto, aguarda "pode mesclar". Teste instável anotado: CI-OVERLAY-FREEZEFIRST-INSTAVEL. Fora: o combo LS+RS ainda abre o painel de filtros
- CI instável: D-CI-CONSUMO-LIMITE (normal 0,10 a 0,17%, limite 0,2%): o `perf-smoke.json` agora traz `windowCpuPercent`; na próxima falha, ler antes de repetir (início alto = aquecimento; espalhado = trabalho em repouso) · `OverlayRenderingTests...draws_the_same_picture_twice` (E18a, ler `pixels differ`) e D-CI-SMOKE-FATAL-20S (`problemas.log`)
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040); na estável, 6 interruptores ligados (`OnByDefault`), `diagnostics.markProblem` desligado
- Pendências: `baseline.json` do PF4 · D-DIAG-SETTINGS-BOM
- D-PLAYNITE-SAFEMODE resolvido (#417, ADR 0062 adendo 9); o João liga `launcher.clearPlayniteSafeStart` no dia a dia
## Último teste no PC
- 2026-12-13 15:32: teste completo na `v0.2.0-preview.1` (João fora, autorizado no chat), 35 casos, 8 falhas, PC devolvido; resultado em comentário na issue #449. **Ordem dos defeitos (João, 2026-12-13, "pode seguir"):** D-OVERLAY-PLAYNITE-ENTRADA → D-TELA-CONFERENCIA-ANTIGA → D-OVERLAY-FECHAR-SEGUNDO-A → D-OVERLAY-NOME-BOTAO, um de cada vez (roteiro já corrigido no #453)
- 2026-12-09: `v0.1.0-rc.1` no AP4 (JR1 a JR4), tudo ok, 0 ERROR; issue #379 fechada por decisão do João. A `v0.1.0` é o mesmo commit (8b08e67)
- Teste só no tablet (AP4, adendo 2 do ADR 0053). Índice: `docs/testes/INDICE.md`

- 2026-12-13: `main` (6906752) no AP4: a cortina de conexão saiu 1,6 s depois com a pergunta de modo seguro à frente; PC devolvido à `v0.1.0`
- 2026-12-12: `main` (b41b2f4) no AP4 com as transições ligadas: cortina (conexão, JR3 e JR4, abrir e fechar), Steam silenciosa (abriu e fechou 5 min depois), barra oculta, fundo preto (só pelo log) e volta 8/8, tudo ok; achado E23-CORTINA-DIALOGO no `problemas.log`; PC devolvido à `v0.1.0`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar a proposta ADR 0050 (a 0060 foi aprovada; adendo de 2026-12-12 já leva o E38 para o 0.4) · DECISÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia
- LIMP · decisões da limpeza pós-v0.1 (tabela no corpo do PR): exemplo de jogo no texto de UI, teste instável A/B, E48 A/B, interruptores ligados, spikes do S1 · DECISÃO · não bloqueia
- E18-CONTROLE · aba Controle do editor de perfil: seguir o protótipo (sem − / + do tempo; combos gravados só no Salvar) ou manter · DECISÃO · não bloqueia o E18s2
- ISSUE-4432 · depois de uma versão com a correção, comentar na issue do Playnite (causa, passos e link; texto aprovado antes) · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)

## Versões
- Estável: **`v0.1.0`** (2026-12-09, commit 8b08e67) · Candidata: (nenhuma) · Preview: **`v0.2.0-preview.1`** (2026-12-13, f24069c)
- No GitHub existem a `v0.1.0` e a `v0.2.0-preview.1`: as previews e rc do 0.1 não estão mais lá. Números antigos continuam sem reuso (lista em `docs/releases/`)

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-09.md` traz o marco 0.1 inteiro
