# Roadmap

Fonte da verdade de status (camada 2). Status possíveis: **a fazer · em andamento · feito · testado no PC**.
Tipo: **M** melhoria, **Q** correção do overlay, **E** épico ou entrega; "—" para os demais prefixos (T, PF, S e outros).
As referências "seção N" apontam para o documento da adaptação. Decisões: `docs/adr/README.md`.
**Itens feitos** (C1, C3, C5, E48/TA0–TA7 e demais): `docs/historico/ROADMAP-feitos-ate-2026-12-08.md` (mesmas colunas; dependências que citam esses IDs se resolvem lá). Aqui ficam só os itens a fazer, em andamento ou bloqueados.

## Objetivos (ADR 0065)

| Objetivo | Critério | IDs principais |
|---|---|---|
| 1. Configuração fácil e estável, com transmissão consistente (prioridade) | PC pronto em menos de 15 min; monitor volta sozinho em 20 de 20 quedas; frame pacing regular em 60, 90 e 120 fps com RTSS | E4, E5, E21, E22, E52, E55, S-ADB, E48 |
| 2. Controlar o PC inteiro pelo controle (diferencial) | Os três problemas do overlay resolvidos | E1, Q4, M9 |
| 3. Chegar aos usuários | Relatos de 2 ou 3 testadores de fora | E36 (e `docs/validacao/`) |
| 4. Confiança e colaboração | SmartScreen sem aviso; primeiro colaborador externo | SS0, SS4, E42 (e `CONTRIBUTING.md`) |

## Marco 0.1 — Estável (só comportamento; o visual não muda)

**Épicos do marco** (agrupam os itens abaixo): **E1** Overlay controlado (Q0 a Q5) · **E2** Settings seguros (Q6) ·
**E3** Qualidade e observabilidade (M13, M19, Q7).

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E1 | Overlay controlado (Q0 a Q5) | E | 0.1 | — | a fazer | Q0 a Q5 | — | — |
| E2 | Settings seguros (Q6) | E | 0.1 | — | a fazer | Q6 | — | — |
| E3 | Qualidade e observabilidade (M13, M19, Q7) | E | 0.1 | — | a fazer | M13, M19, Q7 | — | — |
| T10 | **Aparelhos de referência AP1 a AP6 e a matriz** (`docs/matriz-dispositivos.md`, criada no A5): bateria BT-A e BT-B **só no AP4** (tablet Redmi; adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia e complementam a matriz (seção 31) | — | 0.1 | C1 a C5 | em andamento | — | 0053 | — |
| PF7 | **Comparação com e sem o app** por aparelho (mesma resolução, HDR e FPS; Prep Command desligado): prova de que o app não piora a latência nem a fluidez (P13); feita no AP4 (adendo 2 do ADR 0053) | — | 0.1 | C1 | em andamento | — | 0043 | — |
| CQ1 | Medição de cota sem tokens: o usuário roda `npx ccusage@latest claude weekly --json` e `npx ccusage@latest blocks --json` no PC e envia ao Copilot com o `relatorio-progresso.log`; aumentar `cleanupPeriodDays` (padrão 30 dias) (seção 28) | — | 0.1 | C1 | em andamento | — | 0055 | — |
| CQ2 | Experimento de horário: nos dias úteis das 13h às 19h (pico relatado, Brasília), preferir tarefas leves (ESTADO, plano, revisão, ADR) e deixar a implementação para depois; manter só se o ccusage mostrar ganho (seções 28 e 33) | — | 0.1 | C1–C2 | a fazer | — | — | — |
| PF1 | Orçamento de performance oficial (tabela do ADR 0043) registrado no ADR e na skill `sh-padroes-codigo` | — | 0.1 | Adaptação · A6 | feito | — | 0043 | — |
| S4 | Teste dos controles do autor (Xbox Series e Elite 2): todos os botões, traseiros, Share, vibração e resposta, pelo ViGEmBus como Xbox 360; resultado na matriz. **Estendido (ADR 0053):** o caminho do controle no AP4; AP1 e AP3 viram uso do dia a dia (adendo 2); e o possível conflito dos combos com **View** com o Menu rápido do Moonlight Xbox (seção 31.7). **Só teste, sem código** (ADR 0042) | — | 0.1 | C1 | em andamento | — | 0042, 0053 | — |
| AMB2 | MCP Microsoft Learn instalado pelo usuário, numa semana sem outra mudança de ambiente (seção 27) | — | 0.1 | C2 | a fazer | — | 0049 | — |
| SS4 | Revisar as políticas da SignPath quando o workflow mudar (contínuo; depende do SS0) (E42) | — | 0.1 | contínuo | a fazer | SS0 | 0047 | — |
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
| E48 | **Cobertura automatizada** (decisão do João, 2026-12-07; `docs/plano/revisao-testes-2026-12-07.md`): só chega ao João o que não dá para automatizar; o resto dos roteiros vira teste. Vem **antes** do C3/C4. Meta: Domain e Application ≥ 90%, Infrastructure ≥ 75%, App ≥ 50% | E | 0.1 | C1–C2 | em andamento | TA0 a TA7, S-ADB | — | — |
| S-ADB | Spike do tablet AP4 pelo cabo USB (E47 antecipado): abrir a transmissão no Moonlight, print, toque nos controles na tela, encerrar; **tela bloqueada**: o script desbloqueia com a senha guardada no Gerenciador de Credenciais do Windows (nunca no repositório, P11) e bloqueia de novo no fim; risco: opção extra de depuração da Xiaomi | — | 0.1 | C2 | feito | TA0 | — | — |
| E49 | Script que gera o rascunho das notas de versão a partir de `docs/progresso/diario.log` (o Claude só revisa; skill `sh-notas-release`) | E | 0.1 | — | feito | — | 0055 | — |
| E50 | Agrupar tarefas pequenas da mesma área num único PR (regra do plano, para gastar menos cota por PR) | E | 0.1 | — | a fazer | — | 0055 | — |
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

## Marco 0.2 — Transições (cerca de 11 ciclos; uma preview ao fim de cada bloco; versão estável `0.2.0`)

**Critério de pronto do `0.2.0`:** os blocos A a C com a preview testada no PC; L1 e L2 (UX1 e E37) são checks obrigatórios da CI; o overlay mede abaixo de 150 ms (UX3/UX4); sem bloqueante aberto; notas com os pré-requisitos (ADR 0051).

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S3 | Spike de risco dos launchers: testa o **Steam e o app Xbox** e monta o **modelo de previsão** dos demais (GOG, EA, Ubisoft, Epic e Battle.net; seção 34; fichas em `docs/matriz-launchers.md`) | — | 0.2 | Ciclo 0 | feito | — | — | — |
| S8 | Spike de risco da topologia de monitores, **parte com um monitor**: `output_name` do Sunshine recebe o `device_id`, que o app calcula sozinho (EDID + ID de instância, regra da libdisplaydevice; `docs/plano/s8-resultado.md`). A parte com vários monitores virou o S8b (0.4, decisão do João, adendo do ADR 0050). S1, S2 e UX-S1 feitos: #383, `docs/plano/s1-resultado.md`, nota no ADR 0034 | — | 0.2 | Ciclo 0 | feito | — | 0050 | — |
| E37 | **Testes de UI/UX (UX2):** modo `--ui-test` com dados falsos, harness do L2 (telas renderizadas fora da tela, nos dois temas e em 100%/150%) e referências das telas **atuais**, antes da remodelação (seção 24) | E | 0.2 | Bloco A | feito | UX-S1 | 0048 | — |
| E18 | Sunrise DS · temas e controles base (seção 10.3); as mudanças aparecem como diferenças visuais aprovadas pelo autor; **ícone do app e da bandeja, marca unificada, editor de perfil e o campo `curtain` do perfil (seção 38)**; corrigir as 3 exceções do L1 (`docs/progresso/problemas.log`, A7) | E | 0.2 | Bloco A | em andamento | E37 | 0033, 0060 | — |
| E12 | **Extensão do Playnite em C#** (antecipada: o Playnite 11 remove as extensões PowerShell). Avisos "jogo iniciando", "início cancelado" e "jogo parou" com origem, pasta, **caminho da capa** (seção 38.3) e PID; ajustes de sessão do Playnite com reversão; abrir o resgate pelo Playnite (M10, M11; ADR 0035) | E | 0.2 | Bloco A | feito | — | 0035 | — |
| E23 | **Cortina de transição**: conectar, iniciar, fechar e forçar fechamento sem o Windows aparecer; launcher pedindo atenção; início cancelado ou sem janela → "Voltar ao Playnite" (seção 11.1); **cartões com 4 fontes de capa e cache (seção 38.3)** | E | 0.2 | Bloco B | em andamento | E12, S1 | 0034, 0060 | — |
| E24 | **Launchers silenciosos**: detecção pelo próprio app e abertura silenciosa por launcher no início da sessão; fechamento gracioso e com atraso no fim; **só o Steam liga por padrão** (testado); os previstos (GOG, EA, Ubisoft, Epic, Battle.net) ficam desligados e etiquetados em Geral › Launchers; o app Xbox só tem a cortina (seções 11.1 e 34) | E | 0.2 | Bloco B | em andamento | S3 | 0034, 0057 | — |
| E25 | **Ambiente de sessão**: barra de tarefas oculta, janela de fundo preta do app, Não perturbe se o spike confirmar (seção 11.1) (**Could**: a parte "Não perturbe" sai primeiro se a capacidade apertar) | E | 0.2 | Bloco B | feito | — | 0034 | — |
| E19 | Sunrise DS · overlay no estilo do Guia do Xbox (seção 10.3); E19a visual, E19b abas LB/RB, chips e Início, E19c-1 Voltar ao Playnite, E19c-2 Fechar o jogo | E | 0.2 | Bloco C | feito | — | 0033, 0015, 0016, 0021 | — |
| E27 | Overlay Início com o jogo atual (capa vinda do E12, tempo de sessão) e avisos com ação ("RTSS fechado · A para abrir") | E | 0.2 | Bloco C | feito | E12 | — | — |
| UX3, UX4 | Fluxos e métricas de UX (L3/L4) com o overlay e a cortina; L1 e L2 viram checks obrigatórios antes da `0.2.0` (#442; a cortina fica coberta pelo L2 e por "reduzir animações", sem fluxo de ponta a ponta) | — | 0.2 | Bloco C | feito | E19, E23 | 0048 | — |
| E6 | Rotina de assinatura por versão e WDSI (SS3; a assinatura em si já começou no 0.1) (M20) | E | 0.2 | Bloco C | a fazer | — | 0047 | — |
| E47 | Teste automático da transmissão em celular e tablet Android pela depuração do Android (adb): abre o Moonlight, confere a conexão, guarda o log do Moonlight (logcat, dados ocultos; começa no S-ADB4) e encerra; requisito extra só neste teste, opcional (ideia I11) (spike antecipado no 0.1 como S-ADB, épico E48) | E | 0.2 | Bloco C | feito | T2 | — | — |
| I33 | Cartão "Aguardando conexão com o Controle…" no começo da transmissão (igual ao aviso de fechar o jogo, com círculo de 30 s), depois ícone de controle desconectado até o controle chegar; log `controller#2108` com os tempos; interruptor `session.controllerNotice` (ideia I33) | E | 0.2 | — | testado no PC | — | 0015 | — |

## Marco 0.3 — Confiança (cerca de 10 ciclos; versão estável `0.3.0`)

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S5 | Spike: Velopack × Trigger protegido e novo instalador `.msi` do Sunshine com o winget | — | 0.3 | Ciclo 0 | a fazer | — | 0028 | — |
| E4 | Velopack e atualização automática (Prep Commands apontam para o Trigger protegido, nunca para a pasta do Velopack); instalador e pacote de atualização assinados (SS2) | E | 0.3 | Bloco A · Instalação | a fazer | S5 | 0028 | — |
| T8 | Atualização automática da preview pelo canal de preview do Velopack (E42) | — | 0.3 | Bloco A | a fazer | E4 | 0028 | — |
| E21 | Dependências: detectar e instalar obrigatórias, recomendadas e opcionais, **só versões estáveis da lista aprovada** (seções 11 e 22) | E | 0.3 | Bloco A | a fazer | — | 0027, 0041 | — |
| E5 | Smart wizard: detectar, componentes, propor, aplicar com um UAC, verificar, vigiar, painel de saúde, Desfazer (M22); fixa `gamepad = x360` e um `gamepad_driver` que inclua o ViGEmBus; desliga as opções de monitor do Sunshine (`dd_*`); o painel de saúde alerta sobre fork ou pré-versão instalada (D17); **passo Monitores** que sempre pergunta o monitor de transmissão e o perfil, sem opção pré-marcada (seção 29; vai para o 0.4 com o E38, adendo do ADR 0050); a detecção de pré-requisitos só confere o que as dependências exigem e diz qual delas exige (P14) | E | 0.3 | Bloco A | a fazer | E4, E21 | 0027, 0042 | — |
| E40 | **Limite declarado nas telas** (seção 30.5): aviso no assistente (Detectar e Conclusão), cards nas telas Geral e Perfis e linha no aparelho novo, com link para o guia; **Must** pequeno (cerca de 0,3 ciclo, dentro da folga do marco) | E | 0.3 | Bloco A | a fazer | — | 0052 | — |
| E22 | Sunshine e Playnite **na instalação**: apps Playnite e Resgate no Sunshine; extensão instalada; tela cheia para o controle; Solaris opcional; guia de melhor experiência (seção 11) | E | 0.3 | Bloco A | a fazer | — | 0027 | — |
| E13 | Modo resgate pelo Moonlight (antecipado do antigo marco de Playnite); inclui o gatilho "Gerar pacote de diagnóstico" (ADR 0038, adiado do T9c) | E | 0.3 | Bloco B · Rede de segurança | a fazer | E22 | 0027 | — |
| E20 | Sunrise DS · telas novas (Saúde, Assistente, Resgate) já no padrão (seção 10.3); a tela da cortina entra com o E23, no 0.2 | E | 0.3 | Bloco B | a fazer | — | 0033 | — |
| E26 | Aparelho novo reconhecido: o overlay propõe o perfil na primeira conexão (**Could**) | E | 0.3 | Bloco B | a fazer | — | — | — |
| E7 | Higiene: M28 SafeHandle nos handles nativos (Trigger elevado primeiro); M34 `StringComparison` nos 4 `Contains`; M14 `catch (Exception)`; M15 injeção de dependência; M18 testes de interface com FlaUI; M24 memória ociosa (meta do ADR 0043) | E | 0.3 | Bloco B | a fazer | — | — | — |
| E36 | **Wiki para usuários** gerada de `docs/wiki/` pelo fluxo `wiki-sync` (seção 23) | E | 0.3 | Bloco B | a fazer | — | — | — |
| E52 | **Assistente de configuração: princípios** (ADR 0027, adendo de 2026-12-08): ler antes de escrever; mudar o mínimo (só os `dd_*` e os comandos do Trigger; encoder, bitrate e rede ficam como o usuário deixou); mostrar a diferença antes de aplicar; cópia de segurança e desfazer, inclusive ao desinstalar; vale para `sunshine.conf` e `apps.json`. Parte do E5 e do E22 | E | 0.3 | Bloco A | a fazer | E5, E22 | 0027 | — |
| E53 | **Estudo de formatos do Apollo e do Vibepollo** (`sunshine.conf` e apps), **sem código**: base para a importação por tradução (E54) | — | 0.3 | Bloco B | a fazer | — | 0027 | — |
| E54 | **A validar com usuários · Importar configuração de derivados por tradução com relatório:** importa encoder, bitrate, rede e apps (sem duplicar); não importa tela, resolução nem HDR; lista e ignora chaves só do fork; marca para revisão comandos de preparação que chamem ferramentas do fork; nunca importa pareamento, credenciais nem o arquivo de estado. Só lê arquivos (testável com arquivos de exemplo) | E | 0.3 | Bloco B | a fazer | E53 | 0027 | — |
| E55 | **A validar após o teste do João · Recomendar limites de FPS pela frequência e pelo VRR do monitor:** detectar a frequência e o VRR e sugerir limites que dividam a frequência quando não houver VRR (ADR 0024, adendo; teste do monitor de 180 Hz com FreeSync ligado × desligado em 60, 90 e 120). **Não implementar antes do teste** | E | 0.3 | Bloco B | a fazer | teste do João | 0024 | — |
| S-VALOR-AMD | Anotação: o João ajustou um valor do Sunshine em placa AMD e vai abrir o `sunshine.conf` para identificar qual; **valor ainda não registrado, não inventar** | — | 0.3 | Bloco B | a fazer | João | 0027 | — |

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
| S8b | Spike de risco da topologia de monitores com o **monitor virtual como segunda tela** (decisão do João, 2026-12-12): desligar monitor e trocar o principal sem gravar no Windows; volta sozinha após reinício e corte de energia em 20 de 20; ID estável do monitor virtual. Sem driver aprovado no S9, precisa de segunda tela física (o João decide) | — | 0.4 | — | a fazer | E8 | 0050 | — |
| E38 | **Vários monitores** (seção 29): monitor de transmissão por ID estável; resolução, HDR e FPS miram esse monitor; snapshot de topologia; perfis **Principal** e **Preservar**; cortina e fundo preto em todas as telas; Playnite e cursor no monitor de transmissão; escolha na tela Geral, perguntada na primeira sessão com mais de um monitor, sem opção pré-marcada | E | 0.4 | — | a fazer | E25, S8b | 0050 | — |
| E39 | **Perfil Exclusivo** (só o monitor de transmissão ligado e principal durante a sessão) e **Restaurar monitores** no modo resgate; movido para o 0.4 com o E38 (adendo do ADR 0050, 2026-12-12) (seção 29) | E | 0.4 | — | a fazer | E13, E38 | 0050 | — |
| E9 | **V2 e V3:** interface de provedor (**Nenhum** e **Driver**) e `VirtualDisplayModule` no snapshot (primeiro a aplicar, último a desfazer, monitor real conferido ao restaurar), **reaproveitando o snapshot de topologia do E38** | E | 0.4 | — | a fazer | E8, E38 | 0026, 0058 | — |
| E10 | **V4:** "Restaurar monitores" na bandeja, no overlay e no modo resgate; atalho de emergência | E | 0.4 | — | a fazer | E9 | — | — |
| E11 | **V5:** o assistente instala o driver aprovado (opcional), no método do Vibepollo: versão e SHA-256 fixados, conferência da assinatura e da versão, um único UAC, consentimento se houver certificado, reserva e desinstalação limpa | E | 0.4 | — | a fazer | E8 | 0058 | — |

Se o S9 não aprovar nenhum driver, o marco fecha com o E10 e o E28 e o monitor virtual continua "Planejado" (o PC continua exigindo monitor ligado). *Adendo de 2026-12-08 (ADR 0026):* o monitor virtual é **escolha do usuário, implantada sem prioridade**, depois da experiência sólida com monitor físico + RTSS; o S9 não será antecipado e o bloco não sai "por causa da cota". **Nenhuma fase com monitor virtual é liberada sem o E35 aprovado.**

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
| D22 | Windows · topologia de monitores | Troca de principal ou monitor desligado ficar gravado; numeração `DISPLAYn` muda; `output_name` sem ID estável em alguma versão | S8 (um monitor) e S8b (com o monitor virtual) antes do código; mudança sem gravar no Windows; snapshot de topologia; Restaurar monitores no resgate antes do Exclusivo | 0.2 · S8; 0.4 · S8b, E38, E39 |
| D23 | Requisitos e plataforma | O Sunshine sobe o requisito de hardware; o Windows muda numa build nova e quebra algo; ou o app passa a exigir algo a mais | P14 e ADR 0051; tabela do README conferida a cada versão aprovada; testar sempre na build mais recente e registrar a build nas notas; assistente diz quem exige | A5 e contínuo |
| D24 | Expectativa errada | O usuário acha que o app deixa cada jogo otimizado, ou o Claude passa a propor perfis por jogo ou "otimização automática" | ADR 0052: limite declarado no README, no guia, no assistente, em Geral, em Perfis e nas notas; regra no `CLAUDE.md`; pedidos nessa direção vão para "Sugestões" como fora do escopo | Adaptação (A1, A5, A6) e 0.3 (E40) |
| D25 | Cliente ou aparelho fraco visto como falha do app | TV e Fire TV Stick com latência nos comandos e imagem oscilando (observado pelo autor; causa não confirmada) | Bateria BT-A e BT-B; comparação com e sem o app (PF7); isolamento de causa (31.6); limite declarado (ADR 0052); portão da candidata só exige AP1 a AP4 | 0.1 · C1 a C6 |
| D26 | Cliente principal é da comunidade | O Moonlight Xbox (aparelho principal do autor) não é oficial, é beta e pode mudar; os combos com View podem conflitar com o Menu rápido dele | ADR 0053: testado e usado, sem promessa de suporte; problema só dele é "limite do cliente"; S4 estendido; matriz registra a versão do cliente em cada bateria | 0.1 · C1 |
| D27 | A cota acaba antes de a preview ser publicada | O fechamento não cabe na cota restante, ou a % não é informada e o Claude constrói até o fim | O ciclo fecha por objetivo (adendo do ADR 0055, 2026-12-08); se a cota for o limite, fechamento a partir de cerca de 92% (~8% reservados para publicar; valor a recalibrar com a medição real do próximo fechamento); o Claude pede a % a cada PR; se acabar antes, a publicação é a primeira tarefa da sexta ou o workflow manual no GitHub (seção 33.2) | Adaptação (A1, A10) |
| D16 | Processo com o Claude | Cota; verificação dos arquivos precisa de Python ou Node | Reserva de cota; verificação em Python e Node no `ARQUIVOS.md` | Adaptação |
| D18 | Queda de energia com monitor virtual ativo deixa o PC sem tela no login | Mudanças de tela persistidas pelo Windows; o app só restaura depois do login | R1 (C3); R2/E35 como porta do 0.4 (o Vibepollo faz igual: tarefa de restauração no boot); emergência manual no manual | 0.1 · C3; 0.4 |
| D20 | SignPath recusa ou demora; editor exibido é a fundação; reputação leva algumas versões | Aviso do SmartScreen continua | Inscrição no C1; desbloqueio no manual; WDSI; nada pago | 0.1 |
| D21 | Testes de UI instáveis no runner (sem desktop interativo, fontes) | Falsos alarmes | L2 fora da tela; runner e DPI fixos; tolerância; UX-S1; L3 local | 0.2 · Ciclo 0 |
| D19 | O orquestrador pesa no jogo ou na transmissão | Latência, FPS ou codificação piores | P13; orçamento; PF0 a PF5; recurso que estoura não entra | 0.1 |
| D17 | Fork ou pré-versão como dependência | Sugerir ou instalar fork, nightly ou beta | Regra no `CLAUDE.md`; lista de versões aprovadas só com estáveis; alerta no painel de saúde (ADR 0041) | Adaptação; E5 |
