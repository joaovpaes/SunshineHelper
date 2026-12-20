# Roadmap · itens feitos até 2026-12-20

Saíram do `docs/plano/ROADMAP.md` na dieta DOC4: o marco 0.1 inteiro (publicado em 2026-12-09), os itens feitos do 0.2
e a lista M1 a M24. Os mais antigos: `ROADMAP-feitos-ate-2026-12-08.md`. Não ler na rotina.

## Marco 0.1 — Estável (só comportamento; o visual não muda)

**Épicos do marco** (agrupam os itens abaixo): **E1** Overlay controlado (Q0 a Q5) · **E2** Settings seguros (Q6) ·
**E3** Qualidade e observabilidade (M13, M19, Q7).

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E1 | Overlay controlado (Q0 a Q5) | E | 0.1 | — | feito | Q0 a Q5 | — | — |
| E2 | Settings seguros (Q6) | E | 0.1 | — | feito | Q6 | — | — |
| E3 | Qualidade e observabilidade (M13, M19, Q7) | E | 0.1 | — | feito | M13, M19, Q7 | — | — |
| T10 | **Aparelhos de referência AP1 a AP6 e a matriz** (`docs/matriz-dispositivos.md`, criada no A5): bateria BT-A e BT-B **só no AP4** (tablet Redmi; adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia e complementam a matriz (seção 31) | — | 0.1 | C1 a C5 | passou para o 0.2 | — | 0053 | — |
| PF7 | **Comparação com e sem o app** por aparelho (mesma resolução, HDR e FPS; Prep Command desligado): prova de que o app não piora a latência nem a fluidez (P13); feita no AP4 (adendo 2 do ADR 0053) | — | 0.1 | C1 | passou para o 0.2 | — | 0043 | — |
| CQ1 | Medição de cota sem tokens: o usuário roda `npx ccusage@latest claude weekly --json` e `npx ccusage@latest blocks --json` no PC e envia ao Copilot com o `relatorio-progresso.log`; aumentar `cleanupPeriodDays` (padrão 30 dias) (seção 28) | — | 0.1 | C1 | encerrado (o estudo de cota acabou: ADR 0055, adendo 3) | — | 0055 | — |
| CQ2 | Experimento de horário: nos dias úteis das 13h às 19h (pico relatado, Brasília), preferir tarefas leves (ESTADO, plano, revisão, ADR) e deixar a implementação para depois; manter só se o ccusage mostrar ganho (seções 28 e 33) | — | 0.1 | C1–C2 | encerrado (o estudo de cota acabou: ADR 0055, adendo 3) | — | — | — |
| PF1 | Orçamento de performance oficial (tabela do ADR 0043) registrado no ADR e na skill `sh-padroes-codigo` | — | 0.1 | Adaptação · A6 | feito | — | 0043 | — |
| S4 | Teste dos controles do autor (Xbox Series e Elite 2): todos os botões, traseiros, Share, vibração e resposta, pelo ViGEmBus como Xbox 360; resultado na matriz. **Estendido (ADR 0053):** o caminho do controle no AP4; AP1 e AP3 viram uso do dia a dia (adendo 2); e o possível conflito dos combos com **View** com o Menu rápido do Moonlight Xbox (seção 31.7). **Só teste, sem código** (ADR 0042) | — | 0.1 | C1 | passou para o 0.2 | — | 0042, 0053 | — |
| AMB2 | MCP Microsoft Learn instalado pelo usuário, numa semana sem outra mudança de ambiente (seção 27) | — | 0.1 | C2 | passou para o 0.2 | — | 0049 | — |
| SS4 | Revisar as políticas da SignPath quando o workflow mudar (contínuo; depende do SS0) (E42) | — | 0.1 | contínuo | passou para o 0.2 | SS0 | 0047 | — |
| M29 | Testes sem espera real: trocar os 14 `Task.Delay`/`Thread.Sleep` de testes por `FakeTimeProvider` ou sinais (`SunshineLogFileSourceTests`, `WindowsProcessPauserTests`, `ControllerWatcherTests`, `WindowsElevatedProcessSystemTests`, `SunshineProcessWatchdogTests`) | M | 0.1 | C4 | feito | — | — | — |
| M30 | `TimeProvider` no `WindowsElevatedGameCloser` (hoje `DateTime.Now`/`UtcNow` nos laços de espera) | M | 0.1 | C4 | feito | — | — | — |
| Q5 | Regra única de botões soltos no Domain; leitura do controle em thread própria; tempo testável com `TimeProvider`/`FakeTimeProvider` (M6, M8) | Q | 0.1 | C4 | feito | — | — | — |
| Q7 | Matriz de compatibilidade **por jogo e por aparelho** gerada pela autoverificação e checklist de regressão de 15 min (cobre as quatro categorias de JR1 a JR4; **anticheat e multiplayer online: adiados (ADR 0057); GOG, EA, Ubisoft, Epic e Battle.net: previstos, não testados**; **portão da candidata:** só o AP4, sem `bloqueante` (adendo 2 do ADR 0053)). Em três PRs (decisão do João, 2026-12-09): **Q7a** matriz gerada do log · **Q7b** checklist de 15 min · **Q7c** portão da candidata no `checar_publicacao.py` | Q | 0.1 | C6 | feito | — | 0037, 0053 | — |
| E41 | Verificador de publicação aceita a candidata: tirar a mensagem desatualizada sobre `-rc.N` do `tools/checar_publicacao.py` (o `preview-release.yml` já aceita) (ideia I1); conferir número repetido também pelas etiquetas do git, no verificador e no workflow, não só pelas releases (ideia I2) | E | 0.1 | C6 | feito | — | 0040 | — |
| A11 | Workflow `promover` (rascunho da estável do mesmo commit da candidata aprovada; L6) e primeira candidata `0.1.0-rc.1`. Em dois PRs: **A11a** `promover` · E51 · **A11b** notas e publicação da rc.1. Sem release-please (adendos de 2026-12-09 aos ADRs 0036 e 0040; decisão A do João); **SS1** de fora: a SignPath recusou | — | 0.1 | C6 | feito | SS0 (só para o SS1) | 0040, 0047 | — |
| M19 | Log estruturado com código de evento e resumo por sessão | M | 0.1 | C6 | feito | — | — | — |
| E43 | Pacote de diagnóstico: o resumo traz os dados da sessão (aparelho, perfil, duração, se aplicou e reverteu bem), junto do M19; os itens do painel de saúde entram quando a tela existir (E5, 0.3) (ideia I4; limite do ADR 0038) | E | 0.1 | C6 | feito | M19 | 0038 | — |
| PF4 | Microbenchmarks (BenchmarkDotNet) dos caminhos quentes, no fluxo semanal; aviso se piorar mais de 10% | — | 0.1 | C6 | feito | — | 0043 | — |
| PF5 | Seção PERFORMANCE no relatório semanal (tendência e o que passou do orçamento); a candidata só é promovida dentro do orçamento | — | 0.1 | C6 | feito | — | 0043 | — |
| E48 | **Cobertura automatizada** (decisão do João, 2026-12-07; `docs/plano/revisao-testes-2026-12-07.md`): só chega ao João o que não dá para automatizar; o resto dos roteiros vira teste. Vem **antes** do C3/C4. Meta: Domain e Application ≥ 90%, Infrastructure ≥ 75%, App ≥ 50% | E | 0.1 | C1–C2 | passou para o 0.2 | TA0 a TA7, S-ADB | — | — |
| S-ADB | Spike do tablet AP4 pelo cabo USB (E47 antecipado): abrir a transmissão no Moonlight, print, toque nos controles na tela, encerrar; **tela bloqueada**: o script desbloqueia com a senha guardada no Gerenciador de Credenciais do Windows (nunca no repositório, P11) e bloqueia de novo no fim; risco: opção extra de depuração da Xiaomi | — | 0.1 | C2 | feito | TA0 | — | — |
| E49 | Script que gera o rascunho das notas de versão a partir de `docs/progresso/diario.log` (o Claude só revisa; skill `sh-notas-release`) | E | 0.1 | — | feito | — | 0055 | — |
| E50 | Agrupar tarefas pequenas da mesma área num único PR (regra do plano, para gastar menos cota por PR) | E | 0.1 | — | passou para o 0.2 | — | 0055 | — |
| E48a | Cobertura do App aparece como 0% na catraca (`scripts/coverage-baseline.json`) mesmo com `--ui-test` e FlaUI na CI: medir, corrigir a coleta ou o piso. Fila 1, depois do S-ADB | E | 0.1 | — | feito | S-ADB | — | — |
| E48b | Teste instável `ci-smoke-launchwait.ps1` (TA4b: "Playnite was started a second time", passou ao reexecutar): achar a causa e estabilizar. Fila 1 | E | 0.1 | — | feito | S-ADB | — | — |
| E48c | Corte dos 61 roteiros "a automatizar" em `docs/testes/INDICE.md`: propor quais são essenciais para o 0.1 e quais viram melhoria contínua; **a decisão do corte é do João**. Fila 1 | E | 0.1 | — | feito | S-ADB | — | — |
| E48d | Conferir os 25 roteiros do grupo 1 do corte (`docs/plano/e48c-corte-roteiros.md`) contra os testes que já existem (`--ui-test`, FlaUI, TA2, TA3) e passar a "automatizado"; passo sem cobertura vai para E48e a E48g ou para "melhoria contínua". Só documentação e índice. Fila 1 | E | 0.1 | — | feito | E48c | — | — |
| E48e | Testes de restauração (P2): snapshot pendente em disco → abrir o app → desfaz (pr-9b-bandeja-2, f2) e erro fatal no meio da transmissão desfaz (m25, passos 2 a 5); o app reaberto solta o jogo de administrador que ficou pausado (i2-pausa-admin-1, passo 3; sobra da E48d) | E | 0.1 | — | feito | E48c | — | — |
| E48f | Testes de pausa e Playnite: pausa com launcher, fim e queda (i1-2, i1-3), pausa obrigatória (q2c), congelar o Playnite (q3b), foco recusado pelo Windows (adendo do ADR 0021) | E | 0.1 | — | feito | E48c | — | — |
| E48g | Testes de administrador e overlay: confirmação e proteções do fechar (d-2), frente sobre jogo de administrador (p2), pausa de administrador (i2-2), overlay restaurar e fim (f-2), q0 (passos 2 a 4), preview15-3; sobras da E48f: Select + Y solta o jogo pausado antes de fechar (i1-pausa-2, passo 4) e o log sem "did not bring" sobre jogo de administrador (adendo do ADR 0021, janelas-2, passo 2) | E | 0.1 | — | feito | E48c | 0017, 0019 | — |
| F-9 | Correção (ADR 0046) de D-MUDO-ARQUIVO-VELHO: `playnite-game.json` deixado por um Playnite que já fechou (Sair do Jogo, queda) não conta como jogo aberto, e o Playnite não fica mudo no menu (`PlayniteGameFileRule`); provar no Q4 passo 5 no AP4 antes da `preview.25` | — | 0.1 | C1 | feito | — | 0063 | — |
| S-ADB4 | Log do Moonlight do tablet (AP4) para diagnóstico: comando `logcat` no `tools/tablet_adb.ps1` grava só o log do Moonlight da sessão, com IPs, MACs, uniqueid e usuário ocultos (P11; regras do `LogRedactor`); entra no roteiro de defeitos da skill `sh-diagnostico` e no Q4 de novo. Ferramenta de desenvolvimento, fora do app. Decisão do João (2026-12-08): no 0.1, depois do F-9 (ideia I11) | — | 0.1 | C1 | feito | F-9 | — | — |
| F-10 | Correção (ADR 0046) de D-MUDO-SEM-RECUPERAR: depois de o app cair com o jogo aberto, o mudo do Playnite não sai quando o Playnite volta a tocar. `PlayniteAudioSessionWatcher` chama `GetSessionEnumerator` antes de `RegisterSessionNotification` e o log diz se o vigia iniciou e se o aviso chegou; provar no Q4 passo 5 no AP4 antes da `preview.25`. Decisão do João (2026-12-08): agora | — | 0.1 | C1 | testado no PC | F-9 | 0063 | — |
| F-11 | Correção (ADR 0046) do M35: o Voltar já encerra a sessão por `disconnect`, então o Sair do Jogo chegava sem snapshot e não fechava o jogo. `ChooseQuitGameAsync` usa a origem guardada pelo `disconnect` (`_disconnected`); provar no roteiro m35 passo 1 no AP4 | — | 0.1 | C1 | feito | M35 | 0016 | — |
| F-12 | Correção (ADR 0046) de D-M35-QUIT-JANELA: o Playnite registra o iniciador sem janela (`jr4-launcher` do JR4) e o Sair do Jogo desistia. `PauseTargetResolver` procura pela pasta e pelos filhos quando o processo informado não tem janela (vale também para a pausa) | — | 0.1 | C1 | feito | F-11 | 0016 | — |
| M35 | D-SAIR-JOGO-ABERTO: no "Sair do Jogo" do Moonlight o Sunshine fecha só o Playnite e o jogo da Steam fica aberto. Fechar o jogo no fim da transmissão com pedido educado (sem forçar, para não perder progresso), atrás de interruptor desligado (`session.closeGameOnQuit`); **adendo 9 ao ADR 0016** (aceito em 2026-12-09). Era "M31" (ID já usado; renumerado). Decisão do João (2026-12-08): próximo ciclo | M | 0.1 | C4 | feito | F-9 | 0016 | — |
| E51 | **Revisão final de limpeza de código e scripts sem uso** (antes da versão estável). Feito: removidos `tools/phase0/` e os roteiros `manual-tests` já automatizados (display, rtss, trigger-channel; fica o hdr-module, ainda usado no dia a dia); `make-icon.py` fica (gera o ícone) e `checar_semanal.py` fica (o `semanal.yml` usa); IDE0005, IDE0051, IDE0052 e IDE0060 viraram erro no build (79 `using` e 1 parâmetro removidos); medição por PR segue como recurso opcional. Lista levantada: `tools/make-icon.py`, `tools/phase0/`, `tools/checar_semanal.py`, `tools/manual-tests/` já automatizados, analisadores IDE0051, IDE0052, IDE0060 e IDE0005; avaliar se o recurso opcional de medição por PR (`fechar_pr.py inicio`, `cota.log`) ainda é útil. Manter o código Legacy do Trigger | E | 0.1 | antes de A11 | feito | — | 0055 | — |

Os ciclos são estimativas: recalibre depois de C1 e C2 com a quantidade real de PRs por ciclo.

## Marco 0.2 — itens feitos até 2026-12-20

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S3 | Spike de risco dos launchers: testa o **Steam e o app Xbox** e monta o **modelo de previsão** dos demais (GOG, EA, Ubisoft, Epic e Battle.net; seção 34; fichas em `docs/matriz-launchers.md`) | — | 0.2 | Ciclo 0 | feito | — | — | — |
| S8 | Spike de risco da topologia de monitores, **parte com um monitor**: `output_name` do Sunshine recebe o `device_id`, que o app calcula sozinho (EDID + ID de instância, regra da libdisplaydevice; `docs/plano/s8-resultado.md`). A parte com vários monitores virou o S8b (0.4, decisão do João, adendo do ADR 0050). S1, S2 e UX-S1 feitos: #383, `docs/plano/s1-resultado.md`, nota no ADR 0034 | — | 0.2 | Ciclo 0 | feito | — | 0050 | — |
| E37 | **Testes de UI/UX (UX2):** modo `--ui-test` com dados falsos, harness do L2 (telas renderizadas fora da tela, nos dois temas e em 100%/150%) e referências das telas **atuais**, antes da remodelação (seção 24) | E | 0.2 | Bloco A | feito | UX-S1 | 0048 | — |
| E12 | **Extensão do Playnite em C#** (antecipada: o Playnite 11 remove as extensões PowerShell). Avisos "jogo iniciando", "início cancelado" e "jogo parou" com origem, pasta, **caminho da capa** (seção 38.3) e PID; ajustes de sessão do Playnite com reversão; abrir o resgate pelo Playnite (M10, M11; ADR 0035) | E | 0.2 | Bloco A | feito | — | 0035 | — |
| E25 | **Ambiente de sessão**: barra de tarefas oculta, janela de fundo preta do app, Não perturbe se o spike confirmar (seção 11.1) (**Could**: a parte "Não perturbe" sai primeiro se a capacidade apertar) | E | 0.2 | Bloco B | feito | — | 0034 | — |
| E19 | Sunrise DS · overlay no estilo do Guia do Xbox (seção 10.3); E19a visual, E19b abas LB/RB, chips e Início, E19c-1 Voltar ao Playnite, E19c-2 Fechar o jogo | E | 0.2 | Bloco C | feito | — | 0033, 0015, 0016, 0021 | — |
| E27 | Overlay Início com o jogo atual (capa vinda do E12, tempo de sessão) e avisos com ação ("RTSS fechado · A para abrir") | E | 0.2 | Bloco C | feito | E12 | — | — |
| UX3, UX4 | Fluxos e métricas de UX (L3/L4) com o overlay e a cortina; L1 e L2 viram checks obrigatórios antes da `0.2.0` (#442; a cortina fica coberta pelo L2 e por "reduzir animações", sem fluxo de ponta a ponta) | — | 0.2 | Bloco C | feito | E19, E23 | 0048 | — |
| E47 | Teste automático da transmissão em celular e tablet Android pela depuração do Android (adb): abre o Moonlight, confere a conexão, guarda o log do Moonlight (logcat, dados ocultos; começa no S-ADB4) e encerra; requisito extra só neste teste, opcional (ideia I11) (spike antecipado no 0.1 como S-ADB, épico E48) | E | 0.2 | Bloco C | feito | T2 | — | — |
| I33 | Cartão "Aguardando conexão com o Controle…" no começo da transmissão (igual ao aviso de fechar o jogo, com círculo de 30 s), depois ícone de controle desconectado até o controle chegar; log `controller#2108` com os tempos; interruptor `session.controllerNotice` (ideia I33) | E | 0.2 | — | testado no PC | — | 0015 | — |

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
