# Roadmap

Fonte da verdade de status (camada 2). Status possíveis: **a fazer · em andamento · feito · testado no PC**.
Tipo: **M** melhoria, **Q** correção do overlay, **E** épico ou entrega; "—" para os demais prefixos (T, PF, S e outros).
As referências "seção N" apontam para o documento da adaptação. Decisões: `docs/adr/README.md`.

## Marco 0.1 — Estável (só comportamento; o visual não muda)

**Épicos do marco** (agrupam os itens abaixo): **E1** Overlay controlado (Q0 a Q5) · **E2** Settings seguros (Q6) ·
**E3** Qualidade e observabilidade (M13, M19, Q7).

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E1 | Overlay controlado (Q0 a Q5) | E | 0.1 | — | a fazer | Q0 a Q5 | — | — |
| E2 | Settings seguros (Q6) | E | 0.1 | — | a fazer | Q6 | — | — |
| E3 | Qualidade e observabilidade (M13, M19, Q7) | E | 0.1 | — | a fazer | M13, M19, Q7 | — | — |
| Q0 | Diagnóstico: uma linha por abertura do overlay (foco obtido, janela da frente em 100/300 ms, resultado e motivo da pausa) | Q | 0.1 | C1 | feito | — | — | — |
| T9 | Pacote de diagnóstico v2: logs do app e das dependências num arquivo de texto, com resumo e dados sensíveis ocultos (seção 18). **Criar** a linha de comando `SunshineHelper.exe --diagnose` (com `--horas N`), que **não existe** no código (conferido no A6), e atualizar o rótulo do `bug.yml` que a cita | — | 0.1 | C1 | feito | — | 0038 | — |
| T9a | Pacote v2, núcleo: fontes do app e do Sunshine, linha do tempo, resumo, dados ocultos (portão de privacidade na CI) e o comando `--diagnose --horas N`; rótulo do `bug.yml`. Em 2 PRs: regras puras (parte 1) e leitura dos arquivos com o comando (parte 2) | — | 0.1 | C1 | feito | — | 0038 | — |
| T9b | Pacote v2, mais fontes: Playnite, logs de eventos do Windows, telas, GPU, controle e a seção Estado | — | 0.1 | C1 | feito | T9a | 0038 | — |
| T9c | Pacote v2, gatilhos na interface (tela Log, bandeja, overlay, modo resgate) e a tela do que foi ocultado | — | 0.1 | C1 | feito | T9b | 0038 | — |
| T9d | Pacote v2, fechamento: skill `sh-diagnostico`, `docs/diagnostico.md` revisto e ADR 0038 aceita | — | 0.1 | C1 | feito | T9c | 0038 | — |
| T7 | Jogos de referência **JR1 a JR4** (seção 31.2A): sem launcher normal, sem launcher administrador, loja da Microsoft e Steam; **nenhum com anticheat**; sem jogo de GOG, EA, Ubisoft, Epic nem Battle.net (esses launchers são **previstos**, ADR 0057) | — | 0.1 | C1 | feito | — | 0057 | — |
| T10 | **Aparelhos de referência AP1 a AP6 e a matriz** (`docs/matriz-dispositivos.md`, criada no A5): bateria BT-A e BT-B **só no AP4** (tablet Redmi; adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia e complementam a matriz (seção 31) | — | 0.1 | C1 a C5 | em andamento | — | 0053 | — |
| PF7 | **Comparação com e sem o app** por aparelho (mesma resolução, HDR e FPS; Prep Command desligado): prova de que o app não piora a latência nem a fluidez (P13); feita no AP4 (adendo 2 do ADR 0053) | — | 0.1 | C1 | em andamento | — | 0043 | — |
| SS0 | **Inscrição na SignPath Foundation** (assinatura gratuita): tarefa do usuário; ajude-o com o texto do formulário (seção 24) | — | 0.1 | C1 | feito | — | 0047 | — |
| CQ1 | Medição de cota sem tokens: o usuário roda `npx ccusage@latest claude weekly --json` e `npx ccusage@latest blocks --json` no PC e envia ao Copilot com o `relatorio-progresso.log`; aumentar `cleanupPeriodDays` (padrão 30 dias) (seção 28) | — | 0.1 | C1 | em andamento | — | 0055 | — |
| CQ2 | Experimento de horário: nos dias úteis das 13h às 19h (pico relatado, Brasília), preferir tarefas leves (ESTADO, plano, revisão, ADR) e deixar a implementação para depois; manter só se o ccusage mostrar ganho (seções 28 e 33) | — | 0.1 | C1–C2 | a fazer | — | — | — |
| PF1 | Orçamento de performance oficial (tabela do ADR 0043) registrado no ADR e na skill `sh-padroes-codigo` | — | 0.1 | Adaptação · A6 | a fazer | — | 0043 | — |
| AMB1 | Plugins `dotnet`, `dotnet-diag` e `dotnet-advanced` instalados pelo usuário (escopo do projeto), com `/usage` antes e depois (seção 27) | — | 0.1 | C1 | feito | — | 0049 | — |
| M25 | **Tratador global de exceções** (`DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`, `AppDomain.UnhandledException`) que registra no log com `EventId` e dispara a reversão do snapshot; `OnStartup` protegido com try/catch e aviso na bandeja (seção 26) | M | 0.1 | C1 | feito | — | — | — |
| PF0 | Linha de base de performance: CPU, memória, tempo de aplicar o perfil e de abrir o overlay (pacote de diagnóstico e contadores do .NET) | — | 0.1 | C1 | testado no PC | — | 0043 | — |
| R1a | Estudo do caso real da queda de energia. Já conferido no código: a resolução é aplicada **sem** gravar no registro (`ChangeDisplaySettingsEx` com `dwFlags` 0) e o HDR usa `DisplayConfigSetDeviceInfo`, que o Windows mantém. Confirmar o que ficou gravado (HDR, ajuste do driver de vídeo ou outro) (causa da resolução errada depois da queda de energia) | — | 0.1 | C1 | feito | — | 0045 | — |
| S4 | Teste dos controles do autor (Xbox Series e Elite 2): todos os botões, traseiros, Share, vibração e resposta, pelo ViGEmBus como Xbox 360; resultado na matriz. **Estendido (ADR 0053):** o caminho do controle no AP4; AP1 e AP3 viram uso do dia a dia (adendo 2); e o possível conflito dos combos com **View** com o Menu rápido do Moonlight Xbox (seção 31.7). **Só teste, sem código** (ADR 0042) | — | 0.1 | C1 | em andamento | — | 0042, 0053 | — |
| PF2 | Custo de cada sessão no `relatorio-sessao.md` (CPU médio e pico, memória, latência do overlay e da aplicação), com contadores leves do app | — | 0.1 | C2 | feito | — | 0043 | — |
| PC2a | Testes de caracterização do overlay: fotografam o comportamento atual antes do Q1 (seção 20) | — | 0.1 | C2 | testado no PC | — | 0039 | — |
| Q1 | Extrair OverlaySession, InputGate e FreezeService para a Application, sem mudar comportamento, com testes; teste de arquitetura (NetArchTest) protegendo as camadas | Q | 0.1 | C2 | feito | PC2a | — | — |
| AMB2 | MCP Microsoft Learn instalado pelo usuário, numa semana sem outra mudança de ambiente (seção 27) | — | 0.1 | C2 | a fazer | — | 0049 | — |
| T1 | Autoverificação: o app soma os critérios medidos por sessão (sobre as linhas do Q0) e grava `relatorio-sessao.md` (seção 17) | — | 0.1 | C2 | feito | Q0 | 0037 | — |
| T2 | Simulador de sessão: `tools/simular_sessao.ps1` define `SUNSHINE_CLIENT_*` e chama o Trigger start e end | — | 0.1 | C2 | feito | — | 0037 | — |
| T4 | Teste da semana como issue: modelo `teste-semana.yml`; na preview, uma issue com caixas só para o que mudou (rótulos `area:*`) (E42) | — | 0.1 | A | feito | A4 | 0037 | — |
| T5 | Resultado sem digitar: `tools/ler_teste_semana.py` na abertura de sexta e `fechar_pr.py ... "testado no PC"` (E42) | — | 0.1 | A | feito | T4 | 0037 | — |
| T6 | Roteiro curto: até 5 passos Dado/Quando/Então, com a linha de log esperada (skill `sh-roteiro-teste`) (E42) | — | 0.1 | A | feito | — | 0037 | — |
| UX1 | L1 no job `rapido` (`tools/ui/check_tokens.py`): nenhum literal visual em XAML/C# com linha de base, tokens sincronizados, contraste AA, grade de 4 (E42) | — | 0.1 | A | feito | — | 0048 | — |
| SS4 | Revisar as políticas da SignPath quando o workflow mudar (contínuo; depende do SS0) (E42) | — | 0.1 | contínuo | a fazer | SS0 | 0047 | — |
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
| M29 | Testes sem espera real: trocar os 14 `Task.Delay`/`Thread.Sleep` de testes por `FakeTimeProvider` ou sinais (`SunshineLogFileSourceTests`, `WindowsProcessPauserTests`, `ControllerWatcherTests`, `WindowsElevatedProcessSystemTests`, `SunshineProcessWatchdogTests`) | M | 0.1 | C4 | a fazer | — | — | — |
| M30 | `TimeProvider` no `WindowsElevatedGameCloser` (hoje `DateTime.Now`/`UtcNow` nos laços de espera) | M | 0.1 | C4 | a fazer | — | — | — |
| PC3 | Interruptor de recurso: `IFeatureFlags`, grupo "Recursos em teste" na tela Geral; desligado na primeira preview (seção 20). Antes do Q2 | — | 0.1 | C4 | feito | — | 0039 | — |
| Q2 | Congelar antes de mostrar (atrás do interruptor; teste antes do código); pausa obrigatória na sessão; alvo pela extensão do Playnite e pela árvore de processos (ADR 0029; M1, M2, M3, M5) | Q | 0.1 | C4 | feito | M11, PC3 | 0029 | — |
| Q5 | Regra única de botões soltos no Domain; leitura do controle em thread própria; tempo testável com `TimeProvider`/`FakeTimeProvider` (M6, M8) | Q | 0.1 | C4 | a fazer | — | — | — |
| Q3 | Confirmar o foco; congelar o Playnite quando ativo com o overlay aberto, atrás do interruptor (ADR 0030; M4, M7) | Q | 0.1 | C5 | feito | — | 0030 | — |
| T3 | Marcar problema: atalho na bandeja e combo no overlay guardam 2 min de log, captura e jogo atual; linha no `problemas.log` | — | 0.1 | C5 | feito | — | 0037 | — |
| Q4 | Módulo de áudio: silenciar a sessão de áudio do processo do Playnite enquanto um jogo roda na transmissão, com reversão pelo snapshot, atrás de `audio.mutePlayniteDuringGame` (ADR 0063; Q4a regra e módulo, Q4b Core Audio e roteiro no AP4; M9) | Q | 0.1 | C5 | feito | — | 0063 | — |
| Q7 | Matriz de compatibilidade **por jogo e por aparelho** gerada pela autoverificação e checklist de regressão de 15 min (cobre as quatro categorias de JR1 a JR4; **anticheat e multiplayer online: adiados (ADR 0057); GOG, EA, Ubisoft, Epic e Battle.net: previstos, não testados**; todos os aparelhos AP1 a AP6; **portão da candidata:** AP1 a AP4 sem `bloqueante`, AP5 e AP6 com resultado registrado, seção 31.5) | Q | 0.1 | C6 | a fazer | — | — | — |
| E41 | Verificador de publicação aceita a candidata: tirar a mensagem desatualizada sobre `-rc.N` do `tools/checar_publicacao.py` (o `preview-release.yml` já aceita) (ideia I1); conferir número repetido também pelas etiquetas do git, no verificador e no workflow, não só pelas releases (ideia I2) | E | 0.1 | C6 | a fazer | — | 0040 | — |
| A11 | release-please em rascunho + workflow `promover` (estável do mesmo commit da candidata aprovada; L6) e primeira candidata `0.1.0-rc.1`; **SS1**: Trigger, app e DLLs próprias assinados na CI pela SignPath (previews e candidatas), se a inscrição já foi aprovada | — | 0.1 | C6 | a fazer | SS0 (só para o SS1) | 0040, 0047 | — |
| M19 | Log estruturado com código de evento e resumo por sessão | M | 0.1 | C6 | a fazer | — | — | — |
| E43 | Pacote de diagnóstico: o resumo traz os dados da sessão (aparelho, perfil, duração, se aplicou e reverteu bem), junto do M19; os itens do painel de saúde entram quando a tela existir (E5, 0.3) (ideia I4; limite do ADR 0038) | E | 0.1 | C6 | a fazer | M19 | 0038 | — |
| PF4 | Microbenchmarks (BenchmarkDotNet) dos caminhos quentes, no fluxo semanal; aviso se piorar mais de 10% | — | 0.1 | C6 | a fazer | — | 0043 | — |
| PF5 | Seção PERFORMANCE no relatório semanal (tendência e o que passou do orçamento); a candidata só é promovida dentro do orçamento | — | 0.1 | C6 | a fazer | — | 0043 | — |
| E48 | **Cobertura automatizada** (decisão do João, 2026-12-07; `docs/plano/revisao-testes-2026-12-07.md`): só chega ao João o que não dá para automatizar; o resto dos roteiros vira teste. Vem **antes** do C3/C4. Meta: Domain e Application ≥ 90%, Infrastructure ≥ 75%, App ≥ 50% | E | 0.1 | C1–C2 | em andamento | TA0 a TA7, S-ADB | — | — |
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
| TA6b | FlaUI nas telas que sobram: Perfis completo (resolução, HDR, FPS, combos), Controle, Atalhos, Launcher e fechar jogo, Log (pacote), extensão do Playnite; depois marca os roteiros TA6 do índice como automatizados | — | 0.1 | C2 | a fazer | TA6a | — | — |
| TA7 | Cobertura vira portão da CI: não pode cair (catraca) | — | 0.1 | C2 | a fazer | TA6b | — | — |
| S-ADB | Spike do tablet AP4 pelo cabo USB (E47 antecipado): abrir a transmissão no Moonlight, print, toque nos controles na tela, encerrar; **tela bloqueada**: o script desbloqueia com a senha guardada no Gerenciador de Credenciais do Windows (nunca no repositório, P11) e bloqueia de novo no fim; risco: opção extra de depuração da Xiaomi | — | 0.1 | C2 | a fazer | TA0 | — | — |

Os ciclos são estimativas: recalibre depois de C1 e C2 com a quantidade real de PRs por ciclo.

## Marco 0.2 — Transições (cerca de 11 ciclos; uma preview ao fim de cada bloco; versão estável `0.2.0`)

**Critério de pronto do `0.2.0`:** os blocos A a C com a preview testada no PC; L1 e L2 (UX1 e E37) são checks obrigatórios da CI; o overlay mede abaixo de 150 ms (UX3/UX4); sem bloqueante aberto; notas com os pré-requisitos (ADR 0051).

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S1–S3, S8, UX-S1 | Spikes de risco: S1 cortina × os jogos de referência JR1 a JR4 (qual API gráfica e se usa tela cheia exclusiva: a confirmar em cada um; foco e captura); S2 opções do Playnite pelo SDK; S3 launchers: testa o **Steam e o app Xbox** e monta o **modelo de previsão** dos demais (GOG, EA, Ubisoft, Epic e Battle.net; seção 34); S8 topologia de monitores temporária (desligar monitor e trocar o principal sem gravar no Windows; volta sozinha após reinício e corte de energia em 20 de 20; `output_name` do Sunshine com ID estável) (seção 29); UX-S1 renderização fora da tela, fonte Bahnschrift e desktop interativo no runner (seção 7.1) | — | 0.2 | Ciclo 0 | a fazer | — | — | — |
| E37 | **Testes de UI/UX (UX2):** modo `--ui-test` com dados falsos, harness do L2 (telas renderizadas fora da tela, nos dois temas e em 100%/150%) e referências das telas **atuais**, antes da remodelação (seção 24) | E | 0.2 | Bloco A | a fazer | UX-S1 | 0048 | — |
| E18 | Sunrise DS · temas e controles base (seção 10.3); as mudanças aparecem como diferenças visuais aprovadas pelo autor; **ícone do app e da bandeja, marca unificada, editor de perfil e o campo `curtain` do perfil (seção 38)**; corrigir as 3 exceções do L1 (`docs/progresso/problemas.log`, A7) | E | 0.2 | Bloco A | a fazer | E37 | 0033, 0060 | — |
| E12 | **Extensão do Playnite em C#** (antecipada: o Playnite 11 remove as extensões PowerShell). Avisos "jogo iniciando", "início cancelado" e "jogo parou" com origem, pasta, **caminho da capa** (seção 38.3) e PID; ajustes de sessão do Playnite com reversão; abrir o resgate pelo Playnite (M10, M11; ADR 0035) | E | 0.2 | Bloco A | a fazer | — | 0035 | — |
| E23 | **Cortina de transição**: conectar, iniciar, fechar e forçar fechamento sem o Windows aparecer; launcher pedindo atenção; início cancelado ou sem janela → "Voltar ao Playnite" (seção 11.1); **cartões com 4 fontes de capa e cache (seção 38.3)** | E | 0.2 | Bloco B | a fazer | E12, S1 | 0034, 0060 | — |
| E24 | **Launchers silenciosos**: detecção pelo próprio app e abertura silenciosa por launcher no início da sessão; fechamento gracioso e com atraso no fim; **só o Steam liga por padrão** (testado); os previstos (GOG, EA, Ubisoft, Epic, Battle.net) ficam desligados e etiquetados em Geral › Launchers; o app Xbox só tem a cortina (seções 11.1 e 34) | E | 0.2 | Bloco B | a fazer | S3 | 0034, 0057 | — |
| E25 | **Ambiente de sessão**: barra de tarefas oculta, janela de fundo preta do app, Não perturbe se o spike confirmar (seção 11.1) (**Could**: a parte "Não perturbe" sai primeiro se a capacidade apertar) | E | 0.2 | Bloco B | a fazer | — | 0034 | — |
| E38 | **Vários monitores** (seção 29): monitor de transmissão por ID estável; resolução, HDR e FPS miram esse monitor; snapshot de topologia; perfis **Principal** e **Preservar**; cortina e fundo preto em todas as telas; Playnite e cursor no monitor de transmissão; escolha na tela Geral, perguntada na primeira sessão com mais de um monitor, sem opção pré-marcada | E | 0.2 | Bloco B | a fazer | E25, S8 | 0050 | — |
| E19 | Sunrise DS · overlay no estilo do Guia do Xbox (seção 10.3) | E | 0.2 | Bloco C | a fazer | — | 0033 | — |
| E27 | Overlay Início com o jogo atual (capa vinda do E12, tempo de sessão) e avisos com ação ("RTSS fechado · A para abrir") | E | 0.2 | Bloco C | a fazer | E12 | — | — |
| UX3, UX4 | Fluxos e métricas de UX (L3/L4) com o overlay e a cortina; L1 e L2 viram checks obrigatórios antes da `0.2.0` | — | 0.2 | Bloco C | a fazer | E19, E23 | 0048 | — |
| E6 | Rotina de assinatura por versão e WDSI (SS3; a assinatura em si já começou no 0.1) (M20) | E | 0.2 | Bloco C | a fazer | — | 0047 | — |
| E47 | Teste automático da transmissão em celular e tablet Android pela depuração do Android (adb): abre o Moonlight, confere a conexão e encerra; requisito extra só neste teste, opcional (ideia I11) (spike antecipado no 0.1 como S-ADB, épico E48) | E | 0.2 | Bloco C | a fazer | T2 | — | — |

## Marco 0.3 — Confiança (cerca de 10 ciclos; versão estável `0.3.0`)

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S5 | Spike: Velopack × Trigger protegido e novo instalador `.msi` do Sunshine com o winget | — | 0.3 | Ciclo 0 | a fazer | — | 0028 | — |
| E4 | Velopack e atualização automática (Prep Commands apontam para o Trigger protegido, nunca para a pasta do Velopack); instalador e pacote de atualização assinados (SS2) | E | 0.3 | Bloco A · Instalação | a fazer | S5 | 0028 | — |
| T8 | Atualização automática da preview pelo canal de preview do Velopack (E42) | — | 0.3 | Bloco A | a fazer | E4 | 0028 | — |
| E21 | Dependências: detectar e instalar obrigatórias, recomendadas e opcionais, **só versões estáveis da lista aprovada** (seções 11 e 22) | E | 0.3 | Bloco A | a fazer | — | 0027, 0041 | — |
| E5 | Smart wizard: detectar, componentes, propor, aplicar com um UAC, verificar, vigiar, painel de saúde, Desfazer (M22); fixa `gamepad = x360` e um `gamepad_driver` que inclua o ViGEmBus; desliga as opções de monitor do Sunshine (`dd_*`); o painel de saúde alerta sobre fork ou pré-versão instalada (D17); **passo Monitores** que sempre pergunta o monitor de transmissão e o perfil, sem opção pré-marcada (seção 29); a detecção de pré-requisitos só confere o que as dependências exigem e diz qual delas exige (P14) | E | 0.3 | Bloco A | a fazer | E4, E21 | 0027, 0042 | — |
| E40 | **Limite declarado nas telas** (seção 30.5): aviso no assistente (Detectar e Conclusão), cards nas telas Geral e Perfis e linha no aparelho novo, com link para o guia; **Must** pequeno (cerca de 0,3 ciclo, dentro da folga do marco) | E | 0.3 | Bloco A | a fazer | — | 0052 | — |
| E46 | Assistente desmarca no Playnite a opção "Silenciar quando em segundo plano", pelos meios oficiais, com antes/depois e Desfazer (ideia I12; contorno do D-MUSICA-TELA, adendo 6 do ADR 0022) | E | 0.2 | a definir | a fazer | — | 0022 | — |
| E22 | Sunshine e Playnite **na instalação**: apps Playnite e Resgate no Sunshine; extensão instalada; tela cheia para o controle; Solaris opcional; guia de melhor experiência (seção 11) | E | 0.3 | Bloco A | a fazer | — | 0027 | — |
| E13 | Modo resgate pelo Moonlight (antecipado do antigo marco de Playnite); inclui o gatilho "Gerar pacote de diagnóstico" (ADR 0038, adiado do T9c) | E | 0.3 | Bloco B · Rede de segurança | a fazer | E22 | 0027 | — |
| E39 | **Perfil Exclusivo** (só o monitor de transmissão ligado e principal durante a sessão) e **Restaurar monitores** no modo resgate; **Should**: se não couber, vai para o 0.4 junto com o E10 (seção 29) | E | 0.3 | Bloco B | a fazer | E13 | 0050 | — |
| E20 | Sunrise DS · telas novas (Saúde, Assistente, Resgate) já no padrão (seção 10.3); a tela da cortina entra com o E23, no 0.2 | E | 0.3 | Bloco B | a fazer | — | 0033 | — |
| E26 | Aparelho novo reconhecido: o overlay propõe o perfil na primeira conexão (**Could**) | E | 0.3 | Bloco B | a fazer | — | — | — |
| E7 | Higiene: M28 SafeHandle nos handles nativos (Trigger elevado primeiro); M34 `StringComparison` nos 4 `Contains`; M14 `catch (Exception)`; M15 injeção de dependência; M18 testes de interface com FlaUI; M24 memória ociosa (meta do ADR 0043) | E | 0.3 | Bloco B | a fazer | — | — | — |
| E36 | **Wiki para usuários** gerada de `docs/wiki/` pelo fluxo `wiki-sync` (seção 23) | E | 0.3 | Bloco B | a fazer | — | — | — |

### Por que esta divisão e esta ordem (0.2 e 0.3)

- **Capacidade:** a priorização RICE contra a capacidade (seção 28) mostrou que o antigo 0.2 somava cerca de 18 ciclos,
  não 11. Foi dividido em dois marcos com versão estável própria; os seguintes avançam um número (0.4 Sem monitor,
  0.5 Continuidade).
- **Pilar P1:** o 0.2 entrega o que o usuário sente em toda sessão; o 0.3 serve a PCs novos e a outras pessoas (P9).
  Nada nas transições depende do instalador.
- **Ciclo 0:** riscos de dependência resolvidos antes do código que depende deles.
- **0.2 · A:** referências de UI antes da remodelação; extensão C# antes de qualquer recurso depender dela.
- **0.3 · A:** o assistente depende do instalador e da detecção de dependências; o resgate é instalado como app do
  Sunshine pelo E22.
- **Linha de corte:** os itens **Could** (parte "Não perturbe" do E25, E26) são os primeiros a passar para o marco
  seguinte; o E36 (wiki) pode sair logo depois do `0.3.0`; o E39 (**Should**) vai para o 0.4 com o E10 se não couber.
  Nunca saem: E12, E23, E37, E38 e UX4 no 0.2; E4, E21, E5, E40, E22 e E13 no 0.3.
- **Vários monitores (revisão 23):** o E38 vem depois do E25 porque estende a cortina e o fundo preto a todas as telas;
  o E39 vem depois do E13 porque o perfil Exclusivo desliga telas e só é liberado com o Restaurar monitores no resgate.

ADRs: 0033, 0034, 0035, 0048 e 0050 no 0.2; 0027 e 0028 no 0.3; 0051 já na adaptação.

## Marco 0.4 — Sem monitor (fases V1 a V5, seções 22 e 35; sem adaptador HDMI)

**Monitor virtual = recurso adicional, não prioridade** (decisão de 04/12/2026): o E28 e o M16 vêm primeiro; o bloco S7, E35 e E8 a E11 vai por último e nunca bloqueia outro marco. As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E28 | Ligar o PC de longe (Wake-on-LAN orientado pelo assistente) e suspender depois de X minutos do fim, por perfil | E | 0.4 | — | a fazer | — | — | — |
| M16 | Dividir o SessionOrchestrator | M | 0.4 | — | a fazer | — | — | — |
| S7, E35 | **Recuperação antes do login (R2, porta do bloco do monitor virtual):** S7 confirma no PC do autor; E35 instala uma tarefa de boot (SYSTEM, antes do login) que, havendo sessão pendente de outro boot, desliga o monitor virtual e devolve a saída física (o monitor real). Critério: desligar a tomada durante a sessão 20 vezes e a tela de login voltar no monitor real em 20 | E | 0.4 | — | a fazer | — | 0045 | — |
| E8 | **V1 · spike S9 e ADR 0026/0058 (zero código):** estuda o driver de monitor virtual no método do Vibepollo (seção 35.5): assinatura, licença, controle em tempo de execução, modos, HDR, queda e captura pelo Sunshine oficial. **Antes: ponto de restauração do Windows.** Resultado: driver principal e reserva, ou "sem monitor virtual" | E | 0.4 | — | a fazer | E35 | 0026, 0058 | — |
| E9 | **V2 e V3:** interface de provedor (**Nenhum** e **Driver**) e `VirtualDisplayModule` no snapshot (primeiro a aplicar, último a desfazer, monitor real conferido ao restaurar), **reaproveitando o snapshot de topologia do E38** | E | 0.4 | — | a fazer | E8, E38 | 0026, 0058 | — |
| E10 | **V4:** "Restaurar monitores" na bandeja, no overlay e no modo resgate; atalho de emergência | E | 0.4 | — | a fazer | E9 | — | — |
| E11 | **V5:** o assistente instala o driver aprovado (opcional), no método do Vibepollo: versão e SHA-256 fixados, conferência da assinatura e da versão, um único UAC, consentimento se houver certificado, reserva e desinstalação limpa | E | 0.4 | — | a fazer | E8 | 0058 | — |

Se o S9 não aprovar nenhum driver (ou se a cota não alcançar o bloco do monitor virtual), o marco fecha com o E10 e o E28 e o monitor virtual volta para "Planejado" (o PC continua exigindo monitor ligado). **Nenhuma fase com monitor virtual é liberada sem o E35 aprovado.**

## Marco 0.5 — Continuidade

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S6 | **Spike, primeiro:** o que o Sunshine informa ao retomar uma sessão (se roda de novo o Prep Command e se diz qual aparelho reconectou). E29 e E30 dependem disso | — | 0.5 | — | a fazer | — | — | — |
| E29 | Congelar o jogo quando a conexão cai e, ao reconectar, perguntar "Continuar?" | E | 0.5 | — | a fazer | S6 | — | — |
| E30 | Trocar de aparelho no meio do jogo, aplicando o perfil do novo aparelho com o jogo congelado | E | 0.5 | — | a fazer | S6 | — | — |
| E14 | Ler o controle sem depender do tipo (Windows.Gaming.Input ou HID): saída do ViGEmBus (M23, ADRs 0031 e 0042) | E | 0.5 | — | a fazer | — | 0031, 0042 | — |
| E34 | Opção "Xbox 360 / DualShock 4" no assistente, **só depois do E14**; escolha única para o PC, não por perfil (ADR 0042) | E | 0.5 | — | a fazer | E14 | 0042 | — |
| E31 | Teclado virtual pelo controle | E | 0.5 | — | a fazer | — | — | — |
| E32 | App e assistente navegáveis pelo controle; tamanho do texto do overlay por perfil | E | 0.5 | — | a fazer | — | — | — |

## Marco 1.0 — Pública

- **Reavaliação de anticheat e multiplayer online (ADR 0057, seção 34.4):** decisão do autor; sem épico próprio até lá.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E15 | Documentação | E | 1.0 | — | a fazer | — | — | — |
| E16 | Suporte | E | 1.0 | — | a fazer | — | — | — |
| E17 | Formatos congelados | E | 1.0 | — | a fazer | — | — | — |

## Pontos de melhoria (M1 a M24)

Origem: Parte III do Documento de Planejamento. Prioridade: P0 bloqueia o objetivo do marco; P1 importante no marco;
P2 desejável. O status é acompanhado nas tabelas dos marcos, no item que entrega cada ponto.

| ID | Título curto | Prioridade | Marco |
|---|---|---|---|
| M1 | Congelar o jogo antes de mostrar o overlay, com limite de espera | P0 | 0.1 |
| M2 | Pausa obrigatória na sessão, só com lista de exceções por jogo | P0 | 0.1 |
| M3 | Alvo da pausa pela extensão do Playnite e pela árvore de processos | P0 | 0.1 |
| M4 | Congelar o Playnite com o overlay aberto | P0 | 0.1 |
| M5 | XInput compartilhado: o congelamento é a garantia (HidHide como spike) | P0 | 0.1 |
| M6 | Ler o controle do overlay numa thread própria | P1 | 0.1 |
| M7 | Confirmar o foco em 100 e 300 ms e registrar | P0 | 0.1 |
| M8 | Regra única de botões soltos no Domain | P1 | 0.1 |
| M9 | Módulo de áudio: silenciar o Playnite, com reversão pelo snapshot | P0 | 0.1 |
| M10 | Extensão do Playnite em C#, com testes e canal de eventos | P0 | 0.2 (E12) |
| M11 | `playnite-game.json` com schemaVersion, PID, pasta, origem e horário | P0 | 0.1 · C3 |
| M12 | Extrair OverlaySession do `OverlayHost.cs` para a Application | P0 | 0.1 |
| M13 | Disparo assíncrono seguro (fim do `async void` e das tarefas sem observação) | P1 | 0.1 |
| M14 | Padronizar o `catch (Exception)` | P2 | 0.3 |
| M15 | Injeção de dependência no lugar da criação manual no AppHost | P2 | 0.3 |
| M16 | Dividir o SessionOrchestrator | P2 | 0.4 |
| M17 | Settings: subir o schemaVersion, cópia .bak e preservar campos desconhecidos | P0 | 0.1 |
| M18 | Testes da OverlaySession e da interface (FlaUI) | P1 | 0.1–0.3 |
| M19 | Log estruturado com código de evento e resumo por sessão | P1 | 0.1 |
| M20 | Assinatura gratuita (SignPath), instalador assinado e WDSI | P0 | 0.1 |
| M21 | Uma versão de teste por semana com checklist de 15 min | P1 | 0.1 |
| M22 | Smart wizard no lugar da configuração manual | P0 | 0.3 |
| M23 | Controle além do XInput (Windows.Gaming.Input ou HID) | P2 | 0.5 |
| M24 | Reduzir a memória ociosa | P2 | 0.3 |

## Riscos de dependência

Cada spike gera uma nota curta no ADR correspondente antes do código que depende dele (Apêndice A5 do Documento de
Planejamento).

| # | Dependência | Risco | Prevenção | Quando |
|---|---|---|---|---|
| D1 | Playnite · extensão | O Playnite 11 remove as extensões PowerShell (aviso da documentação oficial) | E12 em C# no início do 0.2; ADR 0035 | 0.2 · E12 |
| D2 | Playnite · eventos | PID do jogo nem sempre válido; início cancelado | Q2 usa pasta e árvore de processos (M11 em C3); cortina trata cancelamento e limite de tempo | 0.1 · C3; 0.2 · E23 |
| D3 | Playnite · opções | "Não minimizar" pode não estar no SDK ou não valer ao vivo | S2; alternativa com o Playnite fechado e backup | Ciclo 0 |
| D4 | Sunshine · controle | `gamepad_driver` e driver novo pago (Virtual HID); Xbox 360 só pelo ViGEmBus (encerrado); licença pode falhar no boot; DualSense e Xbox Series podem não aparecer por XInput | Assistente fixa `gamepad = x360` e um `gamepad_driver` com ViGEmBus; alerta de sessão sem controle; S4 com os controles do autor; E14 e E34 como saída (ADR 0042) | 0.1 · C1 (S4); E5; 0.5 |
| D5 | Sunshine · formatos | Log, `sunshine.conf` e `apps.json` mudam entre versões; pré-versões e mudanças que quebram; instalador agora `.msi` | Só estáveis da lista aprovada (ADR 0041); testes de contrato; versão mínima; S5 confere o `.msi` | E5; Ciclo 0 |
| D6 | Velopack | Atualização troca a pasta; Prep Command apontando para ela falha e cancela a transmissão | Prep Commands no Trigger protegido em Program Files; atualizar só fora de sessão; S5 | Ciclo 0; E4 |
| D7 | winget | Ausente, bloqueado ou com IDs alterados | Versões aprovadas com SHA-256 e download oficial | E21 |
| D8 | Launchers | Parâmetros não oficiais; EA e Xbox sem parâmetro; fechar no fim pode cortar sincronização de saves; **só Steam e app Xbox são testados; GOG, EA, Ubisoft, Epic e Battle.net são previstos (ADR 0057)** | S3 com o modelo de previsão; cortina minimiza qualquer janela; fechar só de forma graciosa e com atraso; abertura silenciosa **só no Steam** por padrão | Ciclo 0; E24 |
| D9 | Janela da cortina | Roubar foco do jogo, atrapalhar tela cheia exclusiva ou aparecer na captura | Janela sem ativação e sem clique; sai antes de o jogo pedir a tela cheia; S1 | Ciclo 0 |
| D10 | Congelar processos | Anticheat ou pasta protegida de jogo da loja da Microsoft negam a suspensão | Exceção automática por anticheat detectado; aviso "jogo não pausado"; o JR3 (loja da Microsoft, sem administrador) cobre o caso da pasta protegida; **anticheat e multiplayer online: adiados (ADR 0057), sem jogo de referência e sem teste: risco aberto de propósito** | 0.1 · C6 |
| D11 | Ambiente de sessão | Trocar papel de parede perde apresentação de slides ou Spotlight; Não perturbe sem API oficial | Janela de fundo preta do app; Não perturbe só com meio estável | E25 |
| D12 | APIs do Windows | Foco e suspensão mudam com atualizações | Congelamento como garantia; matriz revista a cada atualização grande | contínuo |
| D13 | RTSS | Fechado; formato do perfil pode mudar | ADR 0024; conferência no painel de saúde | contínuo |
| D14 | Monitor virtual | Nenhum driver é "projeto original" (ADR 0041); o driver pode ser auto-assinado (confiança no certificado), mudar de protocolo ou ser experimental; antivírus pode reagir | Exceção controlada (ADR 0058, C1 a C8); S9 antes do código; driver principal e reserva; consentimento do certificado; interface de provedor; **sem adaptador HDMI** | 0.4 · S9 e E8 |
| D15 | Retomar sessão | Sunshine pode não rodar o Prep Command nem informar o aparelho ao retomar | S6 no início do 0.5 | 0.5 |
| D22 | Windows · topologia de monitores | Troca de principal ou monitor desligado ficar gravado; numeração `DISPLAYn` muda; `output_name` sem ID estável em alguma versão | S8 antes do código; mudança sem gravar no Windows; snapshot de topologia; Restaurar monitores no resgate antes do Exclusivo | 0.2 · S8, E38; 0.3 · E39 |
| D23 | Requisitos e plataforma | O Sunshine sobe o requisito de hardware; o Windows muda numa build nova e quebra algo; ou o app passa a exigir algo a mais | P14 e ADR 0051; tabela do README conferida a cada versão aprovada; testar sempre na build mais recente e registrar a build nas notas; assistente diz quem exige | A5 e contínuo |
| D24 | Expectativa errada | O usuário acha que o app deixa cada jogo otimizado, ou o Claude passa a propor perfis por jogo ou "otimização automática" | ADR 0052: limite declarado no README, no guia, no assistente, em Geral, em Perfis e nas notas; regra no `CLAUDE.md`; pedidos nessa direção vão para "Sugestões" como fora do escopo | Adaptação (A1, A5, A6) e 0.3 (E40) |
| D25 | Cliente ou aparelho fraco visto como falha do app | TV e Fire TV Stick com latência nos comandos e imagem oscilando (observado pelo autor; causa não confirmada) | Bateria BT-A e BT-B; comparação com e sem o app (PF7); isolamento de causa (31.6); limite declarado (ADR 0052); portão da candidata só exige AP1 a AP4 | 0.1 · C1 a C6 |
| D26 | Cliente principal é da comunidade | O Moonlight Xbox (aparelho principal do autor) não é oficial, é beta e pode mudar; os combos com View podem conflitar com o Menu rápido dele | ADR 0053: testado e usado, sem promessa de suporte; problema só dele é "limite do cliente"; S4 estendido; matriz registra a versão do cliente em cada bateria | 0.1 · C1 |
| D27 | A cota acaba antes de a preview ser publicada | O fechamento não cabe na cota restante, ou a % não é informada e o Claude constrói até o fim | Fechamento a partir de cerca de 85% (15% reservados para publicar); o Claude pede a % a cada PR; se acabar antes, a publicação é a primeira tarefa da sexta ou o workflow manual no GitHub (seção 33.2) | Adaptação (A1, A10) |
| D16 | Processo com o Claude | Cota; verificação dos arquivos precisa de Python ou Node | Reserva de cota; verificação em Python e Node no `ARQUIVOS.md` | Adaptação |
| D18 | Queda de energia com monitor virtual ativo deixa o PC sem tela no login | Mudanças de tela persistidas pelo Windows; o app só restaura depois do login | R1 (C3); R2/E35 como porta do 0.4 (o Vibepollo faz igual: tarefa de restauração no boot); emergência manual no manual | 0.1 · C3; 0.4 |
| D20 | SignPath recusa ou demora; editor exibido é a fundação; reputação leva algumas versões | Aviso do SmartScreen continua | Inscrição no C1; desbloqueio no manual; WDSI; nada pago | 0.1 |
| D21 | Testes de UI instáveis no runner (sem desktop interativo, fontes) | Falsos alarmes | L2 fora da tela; runner e DPI fixos; tolerância; UX-S1; L3 local | 0.2 · Ciclo 0 |
| D19 | O orquestrador pesa no jogo ou na transmissão | Latência, FPS ou codificação piores | P13; orçamento; PF0 a PF5; recurso que estoura não entra | 0.1 |
| D17 | Fork ou pré-versão como dependência | Sugerir ou instalar fork, nightly ou beta | Regra no `CLAUDE.md`; lista de versões aprovadas só com estáveis; alerta no painel de saúde (ADR 0041) | Adaptação; E5 |
