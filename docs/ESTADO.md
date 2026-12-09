# Estado do projeto
Última atualização: 2026-12-09 · preview.26 em teste (#359); F-11 e F-12 mesclados, M35 provado; ciclo C1 fechado (histórico em `docs/historico/ESTADO-ate-2026-12-08.md`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Ciclo: C1 em fase de teste; C2, C3, C5 e E48 (TA0 a TA7, catraca de cobertura) feitos e mesclados. Ciclo fecha por objetivo (ADR 0055); medição de cota por PR encerrada (adendo 3): cota só quando o João informar
- S-ADB (#337) e E48a a E48g (#338 a #344) feitos e mesclados; detalhes em `docs/historico/ESTADO-ate-2026-12-08.md`
- Q4 de novo no AP4 (2026-12-08 23:39, `main` b975997, fluxo S-ADB3): passos 1, 2 e 3 ok (mudo 60 ms após o jogo; passo 2 com HDR trocado pelo Win+Alt+B: a música do menu voltou a tocar, mas mudo, sem chegar ao tablet; sai em <1 s no combo e no fim). F-9 provado (arquivo velho ignorado). **Passo 5 falhou:** D-MUDO-SEM-RECUPERAR (`problemas.log`): o mudo ficou no menu até o fim da transmissão seguinte; suspeita: o vigia não chama `GetSessionEnumerator` antes de registrar. Sair do Jogo fechou o jogo 2 de 2 vezes (D-SAIR-JOGO-ABERTO não repetiu)
- S-ADB4 feito e mesclado (#348): `tablet_adb.ps1 logcat` grava o log do Moonlight com dados ocultos
- F-10 feito e mesclado (#349): vigia do áudio do Playnite em todas as saídas, lista de sessões antes de registrar, thread MTA e logs da área `audio`
- **Q4 passo 5 ok no AP4** (2026-12-09 00:06, `main` eef543e com F-10): app derrubado com o Wukong aberto, Sair do Jogo fechou jogo e Playnite; app e transmissão de novo: mudo desfeito 7 ms após a sessão de áudio do Playnite (4,3 s após abrir); mixer sem mudo. D-MUDO-SEM-RECUPERAR resolvido; F-10 testado no PC
- **`preview.25` aprovada** (2026-12-09): issue #350 com todas as caixas marcadas e fechada; AP4 ok (o João). **Próximo passo:** ciclo novo na sexta 17h (objetivo a definir com o João); registro no ramo `docs/registros-pos-preview25` (sem PR; levar no próximo PR de trabalho)
- **Ciclo novo (decisão do João, 2026-12-09, opção A; cota semanal informada: 73% livre):** M35 (o antigo "M31", D-SAIR-JOGO-ABERTO) e depois C4 (Q5, M29, M30). **M35 feito e mesclado (#352):** "Sair do Jogo" pede ao jogo para fechar (adendo 9 ao ADR 0016), atrás de `session.closeGameOnQuit` (desligado); teste no AP4 pelo roteiro `docs/testes/m35-fechar-jogo-ao-sair.md` (entra na issue de teste do ciclo). **C4:** o Q5 foi dividido (decisão do João, 2026-12-09): **Q5a** regra única de botões soltos no Domain (`HeldButtons`, sem mudar comportamento; este PR, que leva também o registro do M35) · **Q5b** leitura do controle do overlay em thread própria, atrás de `overlay.inputThread` (desligado) · **Q5c** `TimeProvider` no overlay, junto com M29 e M30. **Q5a feito e mesclado (#353). Q5b feito e mesclado (#354):** `BackgroundGamepadSampler` lê o controle do overlay numa thread (~4 ms), atrás de `overlay.inputThread` (desligado); roteiro `docs/testes/q5b-controle-em-thread.md` (entra na issue de teste do ciclo). **Q5c feito (PR #355, decisão A do João: três PRs):** o relógio do overlay (`DispatcherOverlayClock`) usa `TimeProvider` e a abertura e o congelamento são medidos por ele (sem `Stopwatch` solto); `WindowsForegroundFocus.Thread.Sleep` fica como está (adaptador Win32, sem lógica). **M30 feito (PR #356):** `WindowsElevatedGameCloser` usa `TimeProvider` (revisão de segurança: só o lado do app mudou). **M29 feito (PR #357):** `SunshineLogFileSource` recebe `TimeProvider`; testes do log, vigia e controle sem espera real (`ManualTimeProvider`, sinais); `WindowsProcessPauserTests` e `WindowsElevatedProcessSystemTests` seguem com `Eventually` (leem threads reais). **C4 fechado (2026-12-09):** notas `docs/releases/v0.1.0-preview.26.md` e issue de teste prontas; `preview.26` publicada (2026-12-09), issue de teste #359 (o João testa M35 e Q5b no AP4). **Teste da preview.26 no AP4 (2026-12-09):** Q5b ok (4 passos); M35 passos 2 e 4 ok, **passo 1 falhou** (D-M35-QUIT-APOS-DISCONNECT, `problemas.log`): o Voltar já encerra a sessão por `disconnect` (revertOnDisconnect nos 3 perfis) e o Sair do Jogo chega sem snapshot, então `ChooseQuitGameAsync` devolve null sem log. Decisão do João: **F-11** corrige (teste antes; Opus decide o desenho, Sonnet implementa); passo 3 do M35 e resultado na issue #359 pendentes
- **F-11 (#360) e F-12 (#361) mesclados; M35 provado no AP4 por teste automático (2026-12-09, `main` 3b62291):** passos 1, 3 e 4 ok (Sair do Jogo depois do Voltar fecha o `b1-Win64-Shipping` em 0,6 s; jogo aberto antes da transmissão fica; chave desligada não muda nada), passo 2 e Q5b já ok. Comentado na issue #359 (o João marca as caixas e fecha). O M35 chega ao usuário na próxima preview (a preview.26 não tem F-11 nem F-12). `D-M35` e `D-M35-QUIT-JANELA` resolvidos
- **Ciclo novo (decisão do João, 2026-12-09, opção A):** objetivo E3 · qualidade e observabilidade: **M19** (EventId em toda linha + linha de resumo no fim da sessão), depois **E43** (resumo no pacote de diagnóstico) e **PF4** (microbenchmarks). Desenho decidido (opção A do João: peça própria, sem dependência nova): adendo de 2026-12-09 ao ADR 0044. **M19a feito (PR #362, aguardando CI e "pode mesclar"):** `DiagnosticEvents` (4 códigos), linha `área#código: mensagem` atrás de `diagnostics.eventIds` (desligado), relatório lê pelo código. **Próximo: M19b** (demais pontos de log, por área) e M19c (linha de resumo da sessão)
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
- Estável: (nenhuma) · Candidata: (nenhuma) · Preview atual: `v0.1.0-preview.25` (2026-12-09, validada, issue #350 fechada) · publicada, em teste (#359): `v0.1.0-preview.26` (M35, Q5b desligados; roteiros m35 e q5b no AP4)
- Dependabot #241 (EventLog 11, major) aberto, só a pedido

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-08.md` traz a linha "Próxima tarefa" de C2 a TA7 e a lista de PRs
