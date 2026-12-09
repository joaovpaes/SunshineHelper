# Estado do projeto — até 2026-12-08

Cópia integral do `docs/ESTADO.md` de 2026-12-07 (TA6b/TA7), guardada na limpeza pós-TA. O histórico de C2 a TA7 está na linha "Próxima tarefa"; a lista "Últimos PRs", os bloqueios resolvidos e as versões também. Estado atual: `docs/ESTADO.md`.

---

# Estado do projeto
Última atualização: 2026-12-07 · TA6b feito (#330)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: C1 fechado; `preview.24` publicada (2026-12-06) e testada (#239 fechada); testes seguintes só no tablet (AP4)
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Funcional (testado no tablet, 2026-12-06): porteiro `LaunchWait` configurado no Sunshine; fechar o Playnite encerra a transmissão (D-STREAM-NAO-PARA resolvido)
- Resultado do teste no PC da semana (`preview.23`, #230): transmite e encerra sem aviso do Defender (só SmartScreen); F-6b e F-6c ok (aviso aparece e some). Da `preview.22` (#224): PC2a e F-4 ok; F-5 registrou e a música voltou; D-STREAM-NAO-PARA; log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: teste do C1 · Cota informada: 59% da semana e 7% da janela (2026-12-07, fim da TA7)
- Em andamento: D-STREAM-NAO-PARA: código do porteiro `SunshineHelper.LaunchWait.exe` mesclado (#237, ADR 0062); teste na preview.24, issue #239 (`docs/testes/d-stream-nao-para.md`). D-MUSICA-TELA: causa provada (opção "Silenciar quando em segundo plano" do Playnite); decisão A (adendo 6 do ADR 0022): contorno no guia, extensão 0.3.0 sem código de música (#234); teste na preview.24; ideia I12 (assistente desmarca). S4 e T10/PF7: aparelho de teste agora só o AP4 (adendo 2 do ADR 0053); AP1 e AP3 viram uso do dia a dia. T7: a confirmar JR3/JR4. F-3 (#202) foi para o uso do dia a dia (TA0). PF0 fora do orçamento
- Próxima tarefa: Q1 feito (#244, #246, #248); triagem do C2 feita (I11 vira E47, I12 é E46); E42 e E45 feitos; T2, T1, M11 e PC3 feitos e mesclados (#251, #253, #256, #257); PF2 feito (#255, aguarda mesclar). C2 só tem AMB2 (do João) e SS4 (espera o SS0); Q2 (C4): ADR 0029 e 0030 aceitas em 2026-12-06; Q2 feito: Q2a (#259), Q2b (#261) e Q2c (#263: pausa obrigatória com exceções `controller.overlay.pauseExceptions`, `schemaVersion` 2; chave `overlay.freezeFirst` desligada; roteiros `q2-congelar-antes.md` e `q2-pausa-obrigatoria.md` no AP4); Q3a (#265: foco em 100 e 300 ms) e Q3b (#267: congela o Playnite junto com o jogo, `paused.json` com `launcher` opcional; roteiro `q3-congelar-playnite.md` no AP4) mesclados, atrás de `overlay.freezeFirst`; Q3 feito. Q4: o João escolheu fazer (2026-12-06); ADR 0063 aceito em 2026-12-06 (silenciar o Playnite só com jogo aberto na transmissão, interruptor `audio.mutePlayniteDuringGame`); depois: Q4a (regra e módulo) e Q4b (Core Audio e roteiro no AP4). F-7 feito (#274, mesclado: porteiro reabre o Playnite já aberto atrás de `launcher.restartOpenPlaynite`, desligada; roteiro `f7-porteiro-reabre-playnite.md` no AP4). F-8 feito (#276: a retomada do mesmo cliente mantém o início da transmissão, ADR 0016 adendo 8). Q4a feito (#278: módulo `playnite-audio` e tomadas na Application, atrás de `audio.mutePlayniteDuringGame`, desligada; sem adaptador real). Q4b feito (#280: adaptador Core Audio em `I/Audio/`, vigia do `playnite-game.json`, nota, ligação no `AppHost`; roteiro `q4-silenciar-playnite.md` no AP4; medição de custo e prova no PC ficam para o AP4). T3a feito (#282: `ProblemMarker`, `FileProblemStore`, captura PNG do monitor principal em `diagnosticos\problemas\`; sem UI nem interruptor ainda). T3b feito (#285: item "Marcar problema" na bandeja e no overlay atrás de `diagnostics.markProblem`, desligada; roteiro `t3-marcar-problema.md` no AP4; T3 feito). Q6 feito (#288: `SettingsJsonMerge` preserva campos desconhecidos ao salvar; cópia `backups\settings-vN-antes-da-migracao.json` antes de migrar). C5 inteiro feito; E44 feito (#290: `SettingsSource` põe o `settings.json` com segredos ocultos na seção Estado do pacote; ADR 0038 adendo 2). M27 feito (#292: `FileSettingsFileStore` grava em disco antes do `File.Replace`). M31 feito (#294: o vigia lê o perfil ativo sem bloquear; teste do `GetResult()` do `OnExit` pendente). R1 e R3 já estavam prontos (R1 = F-2 #201; R3 coberto por testes do restore); conferido sem mudar código. N feito (7 supressões de aviso registradas na skill `sh-armadilhas-compilador`, sem mudar código). M13a feito (#299: `SafeFire` em `A/Diagnostics`, log 9010 para tarefa sem espera que falha; ainda sem uso). M13b feito (#301: 27 tarefas sem espera passam por `SafeFire`; `NamedPipeChannelServer` e `MainWindow.Package.cs` ficaram de fora). M13c feito (#303: 21 `async void` das telas passam por `AppHost.Fire`/`SafeFire`; sobra `App.OnStartup`; analisadores VS Threading como aviso, linha de base na skill `sh-armadilhas-compilador`; o CI exclui VSTHRD do `dotnet format`); M13 inteiro feito. PE1+M26 feito (#305: log assíncrono em lote, rotação por dia e 10 MB, retenção 14 dias/100 MB, adendo do ADR 0044; arquivo ativo segue `app.log`). PF3 feito (#307: `--perf-smoke` + passo na CI; 1ª medição: CPU 0,069%, memória 90 MB). Regra nova: `docs/regras/testes-automatizados.md` (#308, estudo de automação em todo código novo que exija teste). TA0 feito (#311: 89 roteiros reclassificados; 74 `a automatizar` com Destino TA1–TA6/S-ADB, 8 `dia a dia` em `docs/testes/uso-do-dia-a-dia.md`, 7 arquivados; nenhum na fila do João). TA1 feito (#312: relatório de cobertura de todos os projetos na CI, só Domain e Application barram; código gerado fora da conta; Domain 99,7%, Application 92,6%, Infrastructure 51%; 2 testes da tarefa elevada pulam onde ela existe; `aviso-nivel-log` automatizado). TA2 feito (#314: 24 testes de Infrastructure no runner; resolução e RTSS reais ficam na TA2b). TA3 feito (#316: `ElevatedCloseChainTests`, cadeia sunshine.exe/fakegame.exe de mentira no runner; fechar, encerrar, congelar, soltar e recusas; pulam fora do administrador). TA4 feito (#318: `scripts/ci-smoke-published.ps1` na CI: Trigger publicado sai 0 com o app aberto e fechado, `--diagnose` com log de exemplo e privacidade; pr-7 e t9a automatizados; flake da TA3 corrigido). TA5a feito (#320: `--ui-test <jogo.exe>` abre o overlay real com controle e jogo falsos; 9 passos, passou no runner; `FakeGame` em `tests/tools/`; pausa ligada só em memória). TA5b feito (#321: `--ui-test` percorre as 5 telas, pacote e Marcar problema; `OverlaySession.Probe`; 19 passos na CI). TA5c feito (#323: `--ui-test` aplica e salva perfil, confere a linha `open report` do Q0 e o erro de tela `[9001]` do M25; devolve o `settings.json`; roteiros q0 e m25 só no passo 1). TA2b feito (`SUNSHINEHELPER_FAKE_RTSS_DIR` troca o RTSS por um arquivo; `RtssFakeProfileTests` e `ResolutionSwitchTests`, este só com `SUNSHINEHELPER_TEST_DISPLAY_CHANGE=1` na CI; pr-5a e pr-6 automatizados). TA3b feito (#326: `scripts/ci-smoke-elevated-task.ps1` instala a tarefa agendada real no runner, dispara com `RunEx` (11 e 17), confere pasta travada e XML, remove; d2c automatizado). TA4b feito (#327: `scripts/ci-smoke-launchwait.ps1` com o Playnite de mentira `tests/tools/FakePlaynite`: reabre, não fecha com jogo ou modo comum ou chave desligada; seção 4 do `ci-smoke-published.ps1`: pacote com pasta de Playnite de mentira, evento do Windows e `paused.json`; f7, t9b e t9d automatizados, o resto no `uso-do-dia-a-dia.md`). TA6a feito (#329: `tests/SunshineHelper.UiTests` com FlaUI 5.0.0, passo "Screens of the app (FlaUI)" na CI; só roda com `SUNSHINEHELPER_UI_TESTS=1`, no PC pula; 7 telas, Perfis recusar/salvar/excluir e Geral idioma/caminho do log; o `x:Name` do WPF é o ID de automação). TA6b feito (#330: `MoreScreenTests`, 6 testes FlaUI: Perfis completo, Controle, Atalhos, Launcher, Fechar jogo, Log e pacote; StackPanel não aparece na árvore de automação, use TextBlock; roteiros TA6 do índice seguem `a automatizar` por cobertura parcial). TA7 feito (#332: catraca de cobertura; `scripts/coverage-baseline.json` com Domain 99,7, Application 92,6, Infrastructure 61,5, Protocol 100, App 0; cair mais de 0,3 ponto reprova; subir 1 ponto pede gravar o novo valor medido na CI). **Próximo:** S-ADB (spike do tablet); C3 já está todo feito. CQ1 na segunda (2026-12-07)
- Bloqueios: nenhum. Diagnóstico de 2026-12-06 (problemas.log): o porteiro foi ligado e testado pelo João no tablet (fechar o Playnite encerra a transmissão; demora um pouco, a cortina deve cobrir); D-FECHAR-ADMIN-PLAYNITE-ABERTO: corrigido pelo F-7 (a provar no AP4); Lantern Engine do Bloodborne ficar aberto: do port, fora do escopo, descartado; D-FECHAR-PROTEGIDO-RETOMADA: corrigido pelo F-8 (#276, a provar no AP4 com `f8-retomada-fechar-jogo.md`); adendo 8 do ADR 0062 aceito (o porteiro reabre o Playnite, interruptor `launcher.restartOpenPlaynite`); D-BLOODBORNE-NAO-ABRE descartado (era do próprio jogo, o João corrigiu)
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 e Defender · a SignPath Foundation recusou o pedido (2026-12-07: falta visibilidade pública; pode reaplicar depois ou assinar pelo plano pago); decidir o caminho de assinatura (SS1) · DECISÃO · bloqueia: não; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da preview.22
- CQ1 · segunda (2026-12-07): enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · bloqueia: não
- A6 · revisar as propostas ADR 0050 e 0060 (0029 e 0030 aceitas em 2026-12-06) · DECISÃO · bloqueia: não
- D-MUSICA-TELA · licença para abrir um aviso (issue) do defeito no repositório do Playnite · DECISÃO · bloqueia: não

## Últimos PRs
- #330 — TA6b: demais telas do app testadas com FlaUI na CI
- #329 — TA6a: telas do app testadas com FlaUI na CI
- #327 — TA4b: porteiro com Playnite de mentira e pacote de diagnóstico com Playnite, eventos e jogo congelado na CI
- #314 — TA2: testes de Infrastructure no runner (snapshot, resolução, janelas, FPS)
- #299 — M13a: `SafeFire` registra no log tarefa em segundo plano que falha
- #294 — M31: leitura do perfil ativo sem bloquear o vigia do controle
- #292 — M27: `settings.json` forçado em disco antes de trocar o arquivo
- #290 — E44: `settings.json` sem segredos no pacote de diagnóstico
- #288 — Q6: settings preserva campos desconhecidos e guarda cópia antes de migrar
- #285 — T3b: "Marcar problema" na bandeja e no overlay atrás de `diagnostics.markProblem`
- #282 — T3a: `ProblemMarker` (log de 2 min, captura da tela e jogo) sem UI
- #280 — Q4b: adaptador Core Audio para silenciar o Playnite atrás de `audio.mutePlayniteDuringGame`
- #278 — Q4a: módulo `playnite-audio` atrás de `audio.mutePlayniteDuringGame`
- #276 — F-8: a retomada do mesmo cliente mantém o início da transmissão (combo de fechar)
- #274 — F-7: o porteiro reabre o Playnite já aberto atrás de `launcher.restartOpenPlaynite`
- #269 — ADR 0063: silenciar o Playnite pelo mixer só com jogo aberto na transmissão (Q4)
- #267 — Q3b: congela o Playnite junto com o jogo atrás de `overlay.freezeFirst`
- #265 — Q3a: confirma o foco do overlay em 100 e 300 ms atrás de `overlay.freezeFirst`
- #263 — Q2c: pausa obrigatória com exceções atrás de `overlay.freezeFirst` (`schemaVersion` 2)
- #261 — Q2b: congelar o jogo antes de mostrar o overlay (300 ms / 1,5 s) atrás de `overlay.freezeFirst`
- #259 — Q2a: alvo da pausa pelo Playnite (PID, pasta/árvore, janela da frente) atrás de `overlay.freezeFirst`
- #251 — T2: `tools/simular_sessao.ps1` (aberto)
- #248 — Q1c: `OverlaySession` na Application (fecha o Q1)
- #246 — Q1b: `OverlayInputGate` na Application
- #246 — Q1b: `OverlayInputGate` (botões, espera de soltar, suspensão dos combos) na Application
- #244 — Q1a: tomadas do overlay e `OverlayFreeze` na Application; teste de arquitetura
- #236 — ADR 0062: porteiro da transmissão (D-STREAM-NAO-PARA)
- #234 — D-MUSICA-TELA: extensão 0.3.0 sem código de música; contorno no guia (adendo 6 do ADR 0022)

## Pendente de teste no PC
- Nada pendente: o João confirmou (2026-12-06) que todos os testes foram feitos e fechou as issues #206, #224, #230 e #239. Daqui em diante, só o teste no tablet (AP4, adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia. Índice em `docs/testes/INDICE.md`

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.24 (2026-12-06) · teste: porteiro, extensão 0.3.0 e transmissão sem aviso do Defender ok (#239); falta o resultado escrito do AP2; releases e tags anteriores à `preview.24` apagadas em 2026-12-06 a pedido do João (a 24 está validada). Dependabot #241 (EventLog 11, major) aberto, só a pedido
- Próxima preview: preview.25 · interruptores novos (desligados): `overlay.freezeFirst`, `launcher.restartOpenPlaynite`, `audio.mutePlayniteDuringGame`, `diagnostics.markProblem`

## Histórico
`docs/historico/` (não ler na rotina)

- E48a feito (PR #338): cobertura do App medida fora do processo (coverlet.console nos passos `--ui-test` e FlaUI; FlaUI fecha o app com WM_QUIT): 0% → 69,4%, linha de base 68,5
- E48b: a falha "Playnite was started a second time" (run 47966324063) contava os inícios na hora; a espera de 10 s do #330 já resolveu (19 CIs verdes desde então). O PR da E48b blinda o Playnite de mentira contra o `shutdown.flag` ainda aberto
- E48c feita (PR #340): corte aprovado pelo João e aplicado no índice: 25 roteiros a conferir (E48d), 16 essenciais ao 0.1 (E48e restauração, E48f pausa, E48g administrador e overlay; f8 no S-ADB), 20 em "melhoria contínua" (`docs/plano/e48c-corte-roteiros.md`)

## Agora (linhas movidas em 2026-12-08, F-9)
- S-ADB feito e mesclado (#337): `tools/tablet_adb.ps1` dirige o AP4 pelo cabo; resultado em `docs/plano/s-adb-resultado.md`
- E48a a E48e feitas (#338 a #342): cobertura do App medida, corte dos 61 roteiros (`docs/plano/e48c-corte-roteiros.md`), grupo 1 conferido, `scripts/ci-smoke-restore.ps1` (app derrubado e erro fatal: o PC volta)
- E48f e E48g feitas (#343, #344): Sair da bandeja solta o jogo congelado; os 7 roteiros de administrador e overlay e as 2 sobras conferidos contra os testes e marcados "automatizado"; `CloseGameRound` prova que o Select + Y solta o jogo pausado antes de fechar. Grupo 2 do corte pronto, só o f8 fica no S-ADB

## Agora (linhas movidas em 2026-12-08, S-ADB4)
- Q4 no AP4 (2026-12-08, Black Myth: Wukong, versão da `main`): passos 1 e 3 ok (mudo em <1 s; sai em ~1 s pelo combo e no fim da transmissão); passo 4 só no teste de unidade; passo 2 não provado (no Playnite, "Silenciar quando em segundo plano" estava desmarcado); **passo 5 falhou**: defeito D-MUDO-ARQUIVO-VELHO (`problemas.log`). Visto também: "Sair do Jogo" fecha o Playnite, mas o jogo fica aberto
- S-ADB3 feito (este PR): o teste no AP4 imita o uso real (abrir pela lista do Moonlight, controle ligado a sessão toda, navegar no Playnite pelo direcional, `pause` = Voltar, `resume` = Retornar ao Jogo, `stop` sem `force-stop`, `pcshot`); `docs/plano/s-adb-resultado.md`. Confirmado: "Sair do Jogo" fecha o Playnite, mas o jogo da Steam fica aberto (D-SAIR-JOGO-ABERTO, `problemas.log`)
- Decisão do João (2026-12-08, opção A): F-9 agora, antes da `preview.25`; D-SAIR-JOGO-ABERTO vira M31 no próximo ciclo (adendo ao ADR 0016 com Opus, fechar com pedido educado, interruptor desligado)
- F-9 feito e mesclado (#347): `playnite-game.json` deixado por um Playnite que já fechou não conta como jogo aberto (`PlayniteGameFileRule`; log "left over")
