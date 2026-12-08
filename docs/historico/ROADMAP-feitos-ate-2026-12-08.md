# Roadmap — itens feitos até 2026-12-08

Itens com status **feito** ou **testado no PC** movidos de `docs/plano/ROADMAP.md` na limpeza pós-TA (colunas originais, sem mudança de conteúdo).
As dependências do ROADMAP que citam estes IDs se resolvem aqui. Itens novos concluídos continuam no ROADMAP até a próxima limpeza.

## Marco 0.1 — Estável (só comportamento; o visual não muda)

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| Q0 | Diagnóstico: uma linha por abertura do overlay (foco obtido, janela da frente em 100/300 ms, resultado e motivo da pausa) | Q | 0.1 | C1 | feito | — | — | — |
| T9 | Pacote de diagnóstico v2: logs do app e das dependências num arquivo de texto, com resumo e dados sensíveis ocultos (seção 18). **Criar** a linha de comando `SunshineHelper.exe --diagnose` (com `--horas N`), que **não existe** no código (conferido no A6), e atualizar o rótulo do `bug.yml` que a cita | — | 0.1 | C1 | feito | — | 0038 | — |
| T9a | Pacote v2, núcleo: fontes do app e do Sunshine, linha do tempo, resumo, dados ocultos (portão de privacidade na CI) e o comando `--diagnose --horas N`; rótulo do `bug.yml`. Em 2 PRs: regras puras (parte 1) e leitura dos arquivos com o comando (parte 2) | — | 0.1 | C1 | feito | — | 0038 | — |
| T9b | Pacote v2, mais fontes: Playnite, logs de eventos do Windows, telas, GPU, controle e a seção Estado | — | 0.1 | C1 | feito | T9a | 0038 | — |
| T9c | Pacote v2, gatilhos na interface (tela Log, bandeja, overlay, modo resgate) e a tela do que foi ocultado | — | 0.1 | C1 | feito | T9b | 0038 | — |
| T9d | Pacote v2, fechamento: skill `sh-diagnostico`, `docs/diagnostico.md` revisto e ADR 0038 aceita | — | 0.1 | C1 | feito | T9c | 0038 | — |
| T7 | Jogos de referência **JR1 a JR4** (seção 31.2A): sem launcher normal, sem launcher administrador, loja da Microsoft e Steam; **nenhum com anticheat**; sem jogo de GOG, EA, Ubisoft, Epic nem Battle.net (esses launchers são **previstos**, ADR 0057) | — | 0.1 | C1 | feito | — | 0057 | — |
| SS0 | **Inscrição na SignPath Foundation** (assinatura gratuita): tarefa do usuário; ajude-o com o texto do formulário (seção 24) | — | 0.1 | C1 | feito | — | 0047 | — |
| AMB1 | Plugins `dotnet`, `dotnet-diag` e `dotnet-advanced` instalados pelo usuário (escopo do projeto), com `/usage` antes e depois (seção 27) | — | 0.1 | C1 | feito | — | 0049 | — |
| M25 | **Tratador global de exceções** (`DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`, `AppDomain.UnhandledException`) que registra no log com `EventId` e dispara a reversão do snapshot; `OnStartup` protegido com try/catch e aviso na bandeja (seção 26) | M | 0.1 | C1 | feito | — | — | — |
| PF0 | Linha de base de performance: CPU, memória, tempo de aplicar o perfil e de abrir o overlay (pacote de diagnóstico e contadores do .NET) | — | 0.1 | C1 | testado no PC | — | 0043 | — |
| R1a | Estudo do caso real da queda de energia. Já conferido no código: a resolução é aplicada **sem** gravar no registro (`ChangeDisplaySettingsEx` com `dwFlags` 0) e o HDR usa `DisplayConfigSetDeviceInfo`, que o Windows mantém. Confirmar o que ficou gravado (HDR, ajuste do driver de vídeo ou outro) (causa da resolução errada depois da queda de energia) | — | 0.1 | C1 | feito | — | 0045 | — |
| PF2 | Custo de cada sessão no `relatorio-sessao.md` (CPU médio e pico, memória, latência do overlay e da aplicação), com contadores leves do app | — | 0.1 | C2 | feito | — | 0043 | — |
| PC2a | Testes de caracterização do overlay: fotografam o comportamento atual antes do Q1 (seção 20) | — | 0.1 | C2 | testado no PC | — | 0039 | — |
| Q1 | Extrair OverlaySession, InputGate e FreezeService para a Application, sem mudar comportamento, com testes; teste de arquitetura (NetArchTest) protegendo as camadas | Q | 0.1 | C2 | feito | PC2a | — | — |
| T1 | Autoverificação: o app soma os critérios medidos por sessão (sobre as linhas do Q0) e grava `relatorio-sessao.md` (seção 17) | — | 0.1 | C2 | feito | Q0 | 0037 | — |
| T2 | Simulador de sessão: `tools/simular_sessao.ps1` define `SUNSHINE_CLIENT_*` e chama o Trigger start e end | — | 0.1 | C2 | feito | — | 0037 | — |
| T4 | Teste da semana como issue: modelo `teste-semana.yml`; na preview, uma issue com caixas só para o que mudou (rótulos `area:*`) (E42) | — | 0.1 | A | feito | A4 | 0037 | — |
| T5 | Resultado sem digitar: `tools/ler_teste_semana.py` na abertura de sexta e `fechar_pr.py ... "testado no PC"` (E42) | — | 0.1 | A | feito | T4 | 0037 | — |
| T6 | Roteiro curto: até 5 passos Dado/Quando/Então, com a linha de log esperada (skill `sh-roteiro-teste`) (E42) | — | 0.1 | A | feito | — | 0037 | — |
| UX1 | L1 no job `rapido` (`tools/ui/check_tokens.py`): nenhum literal visual em XAML/C# com linha de base, tokens sincronizados, contraste AA, grade de 4 (E42) | — | 0.1 | A | feito | — | 0048 | — |
| E42 | Documentos, achados da auditoria do A10: linhas no ROADMAP para T4, T5, T6, T8, R3, SS4 e UX1 (com o status real de cada uma), critério do marco 0.2 e título "Limite declarado" no `CLAUDE.md` (respeitando o teto de linhas) (ideia I3) | E | 0.1 | C2 | feito | — | — | — |
| E45 | CI: o filtro do job `mudancas` inclui `global.json`, `scripts/**` e `.editorconfig` (hoje mudá-los não roda o job `windows`) (ideia I9, antiga I-A8-1) | E | 0.1 | C2 | feito | — | 0036 | — |
| Q6 | Settings: subir schemaVersion a cada mudança de formato, cópia .bak antes de migrar, preservar campos desconhecidos, testes de ida e volta com snapshot (Verify) (M17) | Q | 0.1 | C3 | feito | — | — | — |
| E44 | Pacote de diagnóstico: incluir o `settings.json` sem segredos e com os dados sensíveis ocultos (P11), com teste (ideia I5; limite do ADR 0038) | E | 0.1 | C3 | feito | Q6 | 0038 | — |
| M13 | Disparo assíncrono seguro (fim do `async void` e do `_ = ...Async()` sem observação), conferido pelos analisadores VS Threading (o `AnalysisLevel latest-recommended`, o `Nullable` e os avisos como erro **já estão ativos** no `Directory.Build.props`; latest-recommended` (entram como aviso, com linha de base) | M | 0.1 | C3 | feito | — | — | — |
| M11 | `playnite-game.json` com schemaVersion, pasta de instalação, origem, horário e PID (quando o Playnite informar; nem sempre é válido); o app confere se o PID existe. **Pré-requisito do Q2** | M | 0.1 | C3 | feito | — | — | — |
| N | `Nullable`, avisos como erro e `latest-recommended` **já estão ativos** no `Directory.Build.props`; conferir as 3 supressões de aviso existentes e registrar o motivo de cada uma | — | 0.1 | C3 | feito | — | — | — |
| R1 | Devolver o que o Windows mantém depois de queda de energia (pelo R1a, provavelmente o HDR), já no início do Windows ou no login, sem depender da janela do app; a resolução já é temporária e não muda (ADR 0045) | — | 0.1 | C3 | feito | R1a | 0045 | — |
| R3 | Depois do login o app reverte o resto pelo snapshot (já existe); reforçar com teste (ADR 0045; E42) | — | 0.1 | C3 | feito | R1 | 0045 | — |
| PE1 + M26 | **Evoluir** o `FileDiagnosticLog` que já existe (hoje grava sincronamente com `File.AppendAllText` a cada linha, sob lock, e já gira em 1 MB com um `.1`): fila assíncrona em lote numa thread própria, retenção e nomes do ADR 0044, descarga da fila no fechamento e na falha (seção 26) | M | 0.1 | C3 | feito | — | 0044 | — |
| M27 | Gravação forçada em disco (`Flush(flushToDisk: true)` antes do `File.Replace`) em `FileSettingsFileStore` (settings e aparelhos), como o snapshot já faz | M | 0.1 | C3 | feito | — | — | — |
| M31 | Remover o bloqueio de código assíncrono em `SnapshotActiveProfileSource.cs:30` (ler o snapshot de forma assíncrona ou guardar o perfil ativo em memória) e documentar com teste o `GetResult()` do `OnExit` | M | 0.1 | C3 | feito | — | — | — |
| PF3 | Teste de fumaça de performance na CI: o job `windows` roda o app em `--perf-smoke` por 60 s e falha se passar do orçamento | — | 0.1 | C3 | feito | — | 0043 | — |
| PC3 | Interruptor de recurso: `IFeatureFlags`, grupo "Recursos em teste" na tela Geral; desligado na primeira preview (seção 20). Antes do Q2 | — | 0.1 | C4 | feito | — | 0039 | — |
| Q2 | Congelar antes de mostrar (atrás do interruptor; teste antes do código); pausa obrigatória na sessão; alvo pela extensão do Playnite e pela árvore de processos (ADR 0029; M1, M2, M3, M5) | Q | 0.1 | C4 | feito | M11, PC3 | 0029 | — |
| Q3 | Confirmar o foco; congelar o Playnite quando ativo com o overlay aberto, atrás do interruptor (ADR 0030; M4, M7) | Q | 0.1 | C5 | feito | — | 0030 | — |
| T3 | Marcar problema: atalho na bandeja e combo no overlay guardam 2 min de log, captura e jogo atual; linha no `problemas.log` | — | 0.1 | C5 | feito | — | 0037 | — |
| Q4 | Módulo de áudio: silenciar a sessão de áudio do processo do Playnite enquanto um jogo roda na transmissão, com reversão pelo snapshot, atrás de `audio.mutePlayniteDuringGame` (ADR 0063; Q4a regra e módulo, Q4b Core Audio e roteiro no AP4; M9) | Q | 0.1 | C5 | feito | — | 0063 | — |
| TA0 | Reclassificar os 75 roteiros pendentes (situações "automatizado" e "arquivado" no índice e no `gerar_indices.py`), lista curta "uso do dia a dia" e skill `sh-roteiro-teste` revista | — | 0.1 | C1 | feito | — | — | — |
| TA1 | Relatório de cobertura na CI (sem barrar) + Domain: `SettingsValidator`, `ProfileForm`, `SunshineLogLevelCheck`; corrigir os 2 testes de Infrastructure que falham com a tarefa elevada instalada | — | 0.1 | C1 | feito | TA0 | — | — |
| TA2 | Infrastructure no runner Windows: snapshot em arquivo, RTSS (arquivo de exemplo), resolução, congelar processo de mentira, lista de janelas | — | 0.1 | C1 | feito | TA1 | — | — |
| TA2b | Tomada no `RtssHooks` (RTSS falso em arquivo) e teste de trocar e voltar a resolução no runner, atrás de variável de ambiente; fecha pr-5a e pr-6 | — | 0.1 | C2 | feito | TA2 | — | — |
| TA3 | Administrador no runner: fechar, congelar e recusas do auxiliar elevado com cadeia Sunshine de mentira (skill `sh-revisao-elevado`) | #316 | 0.1 | C2 | feito | TA1 | 0017 | — |
| TA3b | Tarefa agendada no runner: instalar, disparar e remover (precisa do auxiliar publicado; junto com a TA4); fecha d2c, d | — | 0.1 | C2 | feito | TA3 | 0017 | — |
| TA4 | Trigger NativeAOT e porteiro na CI (sai 0, dentro do orçamento, P3) + `--diagnose` com logs de exemplo | #318 | 0.1 | C2 | feito | TA1 | 0038 | — |
| TA4b | Diagnóstico com Playnite e eventos do Windows de exemplo, e porteiro com Playnite de mentira (f7); fecha t9b, t9d, f7 | — | 0.1 | C2 | feito | TA4 | 0038 | — |
| TA5a | Modo `--ui-test` com controle e jogo falsos: esqueleto e ciclo abrir, focar, congelar, fechar e retomar na CI (parte do E37 antecipada) | — | 0.1 | C2 | feito | TA2 | — | — |
| TA5b | `--ui-test`: telas e ações do overlay (Perfis, Ajustes, Controle, Janelas, Salvar), linha q0, marcar problema, erro injetado (m25); fecha os roteiros do overlay | — | 0.1 | C2 | feito | TA5a | — | — |
| TA5c | `--ui-test`: aplicar e salvar perfil, linha q0, erro injetado (m25); sobra da TA5b | — | 0.1 | C2 | feito | TA5b | — | — |
| TA6a | Telas do app com FlaUI: projeto `tests/SunshineHelper.UiTests`, passo da CI, os 7 itens do menu, Perfis (recusar, salvar, excluir) e Geral (idioma, caminho do log) lidos de volta no `settings.json` (M18 antecipado) | — | 0.1 | C2 | feito | TA5b | — | — |
| TA6b | FlaUI nas telas que sobram: Perfis completo (resolução, HDR, FPS, combos), Controle, Atalhos, Launcher e fechar jogo, Log (pacote), extensão do Playnite; depois marca os roteiros TA6 do índice como automatizados | — | 0.1 | C2 | feito | TA6a | — | — |
| TA7 | Cobertura vira portão da CI: não pode cair (catraca) | — | 0.1 | C2 | feito | TA6b | — | — |
