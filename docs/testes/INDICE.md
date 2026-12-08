# Índice de testes

Gerado por `python tools/gerar_indices.py`: não edite à mão. Matriz por jogo:
[matriz-compatibilidade.md](matriz-compatibilidade.md). O que só se vê usando:
[uso-do-dia-a-dia.md](uso-do-dia-a-dia.md).

Situação: **pendente** e **a confirmar** são do João; **a automatizar** vira teste no PR do Destino (épico E48);
**melhoria contínua** fica fora do 0.1 e ganha teste quando a área for mexida (E48c); **dia a dia** sai do passo a passo e vai para a lista de uso; **arquivado** já foi provado ou superado.

| Roteiro | ID ou PR | Versão | Situação | Destino |
|---|---|---|---|---|
| [Leitor do controle (XInput): combo no log](adr0015-pr-b-controle-1.md) | PR B do ADR 0015 | — | arquivado | lógica do leitor coberta por teste; o controle físico vai ao uso do dia a dia |
| [Leitor do controle: limites e custo](adr0015-pr-b-controle-2.md) | PR B do ADR 0015 | — | arquivado | lógica do leitor coberta por teste; o controle físico vai ao uso do dia a dia |
| [Tela Controle: gravar os combos](adr0015-pr-e-tela-controle-1.md) | PR E do ADR 0015 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Tela Controle: tempo, padrão e idiomas](adr0015-pr-e-tela-controle-2.md) | PR E do ADR 0015 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Janela do overlay: abrir e fechar](adr0015-pr-f-overlay-1.md) | PR F do ADR 0015 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Janela do overlay: restaurar, fim e opções](adr0015-pr-f-overlay-2.md) | PR F do ADR 0015 | — | a automatizar | E48g |
| [Atalhos no overlay](adr0015-pr-h1-atalhos-1.md) | PR H1 do ADR 0015 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Atalhos no overlay: limites e lista própria](adr0015-pr-h1-atalhos-2.md) | PR H1 do ADR 0015 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Tela Atalhos no app: lista, adicionar e gravar](adr0015-pr-h2-atalhos-app-1.md) | PR H2 do ADR 0015 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Tela Atalhos no app: editar, ordem e restaurar](adr0015-pr-h2-atalhos-app-2.md) | PR H2 do ADR 0015 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Fechar o jogo pelo controle: fecha e protege o launcher](adr0016-pr-d-fechar-1.md) | PR D do ADR 0016 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA3 e TA3b) e passar a "automatizado" |
| [Fechar o jogo pelo controle: confirmação e proteções](adr0016-pr-d-fechar-2.md) | PR D do ADR 0016 | — | a automatizar | E48g |
| [Fechar o jogo pelo controle: opções e administrador](adr0016-pr-d-fechar-3.md) | PR D do ADR 0016 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Modo elevated-close do auxiliar, chamado à mão](adr0017-pr-d2a-elevado.md) | PR D2a do ADR 0017 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA3 e TA3b) e passar a "automatizado" |
| [Permitir fechar jogos de administrador (tela Geral)](adr0017-pr-d2b-permissao-1.md) | PR D2b do ADR 0017 | — | testado no PC | — |
| [Remover a permissão](adr0017-pr-d2b-permissao-2.md) | PR D2b do ADR 0017 | — | testado no PC | — |
| [O combo fecha jogos de administrador](adr0017-pr-d2c-combo-1.md) | PR D2c do ADR 0017 | — | automatizado | TA3 e TA3b: `ElevatedCloseChainTests` (regras do auxiliar), `scripts/ci-smoke-elevated-task.ps1` (tarefa real: instalar, disparar, recusa 17, remover) e `CloseGameServiceTests` (frases do combo, segunda segurada, permissão removida); sobra só ver o jogo de administrador fechar de verdade, em `uso-do-dia-a-dia.md` (Jogo de administrador) |
| [Jogo comum continua igual](adr0017-pr-d2c-combo-2.md) | PR D2c do ADR 0017 | — | automatizado | TA3 e TA3b: `ElevatedCloseChainTests` (regras do auxiliar), `scripts/ci-smoke-elevated-task.ps1` (tarefa real: instalar, disparar, recusa 17, remover) e `CloseGameServiceTests` (frases do combo, segunda segurada, permissão removida); sobra só ver o jogo de administrador fechar de verdade, em `uso-do-dia-a-dia.md` (Jogo de administrador) |
| [A tarefa de administrador ganha a operação focus](adr0017-pr-p1-focus.md) | PR P1 do adendo do ADR 0017 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA3 e TA3b) e passar a "automatizado" |
| [O overlay pega a frente sobre um jogo de administrador](adr0017-pr-p2-frente-1.md) | PR P2 do adendo do ADR 0017 | — | a automatizar | E48g |
| [Jogo comum não usa a tarefa](adr0017-pr-p2-frente-2.md) | PR P2 do adendo do ADR 0017 | — | a automatizar | E48g |
| [Ajustes no overlay](adr0018-pr-g3-ajustes-1.md) | PR G3 do ADR 0018 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Perfis e Ajustes: falhas e restauração](adr0018-pr-g3-ajustes-2.md) | PR G3 do ADR 0018 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Perfis no overlay](adr0018-pr-g3-perfis-1.md) | PR G3 do ADR 0018 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Pausar o jogo com o overlay aberto](adr0019-pr-i1-pausa-1.md) | PR I1 do ADR 0019 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Pausa: launcher, fim e fechar o jogo](adr0019-pr-i1-pausa-2.md) | PR I1 do ADR 0019 | — | a automatizar | E48f |
| [Pausa: queda, limite e opção desmarcada](adr0019-pr-i1-pausa-3.md) | PR I1 do ADR 0019 | — | a automatizar | E48f |
| [Pausar jogos de administrador](adr0019-pr-i2-pausa-admin-1.md) | PR I2 do ADR 0019 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA3 e TA3b) e passar a "automatizado" |
| [Pausa de administrador: fora do Sunshine e fechar](adr0019-pr-i2-pausa-admin-2.md) | PR I2 do ADR 0019 | — | a automatizar | E48g |
| [LT e RT no combo](adr0019-pr-i3-gatilhos.md) | PR I3 do ADR 0019 | — | dia a dia | combo pego dentro do jogo e no Playnite (uso-do-dia-a-dia.md) |
| [Combos por perfil pelo settings.json](adr0020-pr-j1-combos.md) | PR J1 do ADR 0020 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Tela Controle no overlay: ver e gravar](adr0020-pr-j3-overlay-1.md) | PR J3 do ADR 0020 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Tela Controle no overlay: recusas e combo do overlay](adr0020-pr-j3-overlay-2.md) | PR J3 do ADR 0020 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Tela Controle no overlay: padrão, pausa e queda](adr0020-pr-j3-overlay-3.md) | PR J3 do ADR 0020 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Combos por perfil na tela Perfis](adr0020-pr-j4-perfis-1.md) | PR J4 do ADR 0020 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Combos por perfil: overlay, salvar e transmissão](adr0020-pr-j4-perfis-2.md) | PR J4 do ADR 0020 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Pausa mantida e foco com o overlay aberto](adr0021-adendo-pausa-janelas-1.md) | adendo do ADR 0021 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA2 e --ui-test) e passar a "automatizado" |
| [Janelas: quando o Windows recusa o foco](adr0021-adendo-pausa-janelas-2.md) | adendo do ADR 0021 | — | a automatizar | E48f |
| [Tela Janelas do overlay](adr0021-pr-k2-janelas-1.md) | PR K2 do ADR 0021 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Janelas: launcher, jogo e privacidade](adr0021-pr-k2-janelas-2.md) | PR K2 do ADR 0021 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [A extensão silencia a música do Playnite durante o jogo](adr0022-adendo-musica.md) | adendo do ADR 0022 | extensão 0.2.0 | arquivado | a extensão 0.3.0 tirou o código de música (adendo 6 do ADR 0022) |
| [Nome do jogo pela extensão do Playnite](adr0022-pr-l1-nome-1.md) | PR L1 do ADR 0022 | — | arquivado | extensão em uso diário desde a preview.22 |
| [Extensão sem erros no Playnite](adr0022-pr-l1-nome-2.md) | PR L1 do ADR 0022 | — | arquivado | extensão em uso diário desde a preview.22 |
| [Botão da extensão do Playnite na tela Geral](adr0022-pr-l2-botao-1.md) | PR L2 do ADR 0022 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Extensão: portátil, remover e pasta alheia](adr0022-pr-l2-botao-2.md) | PR L2 do ADR 0022 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Salvar no perfil pelo overlay](adr0023-pr-m1-salvar-1.md) | PR M1 do ADR 0023 | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Salvar no perfil: Original, Sem limite e tela aberta](adr0023-pr-m1-salvar-2.md) | PR M1 do ADR 0023 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Salvar no perfil: sem perfil e inglês](adr0023-pr-m1-salvar-3.md) | PR M1 do ADR 0023 | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Aviso de nível de log](aviso-nivel-log.md) | aviso de nível de log | — | automatizado | TA1: `SunshineLogSamplerTests` (lê o log) e `SunshineLogLevelCheckTests` (decide o nível); a frase no Painel entra nos testes de tela da TA6 |
| [BT-A · Sessão (cerca de 15 min por aparelho)](bt-a-sessao.md) | BT-A (ADR 0053) | — | dia a dia | latência e fluidez (uso-do-dia-a-dia.md) |
| [BT-B · Medidas e comparação (cerca de 10 min por aparelho)](bt-b-medidas.md) | BT-B (ADR 0053) | — | dia a dia | latência e fluidez (uso-do-dia-a-dia.md) |
| [Música do Playnite não volta na troca de tela (contorno e extensão 0.3.0)](d-musica-tela.md) | D-MUSICA-TELA (adendo 6 do ADR 0022) | extensão 0.3.0 | testado no PC | — |
| [Porteiro: fechar o Playnite encerra a transmissão](d-stream-nao-para.md) | D-STREAM-NAO-PARA | v0.1.0-preview.24 | testado no PC | — |
| [Diagnóstico do jogo de administrador e do foco](diagnostico-admin-foco.md) | diagnóstico de 2026-11-30 | — | arquivado | evidência já colhida (diagnóstico de 2026-11-30) |
| [HDR devolvido depois de uma queda de energia](f2-hdr-apos-reinicio.md) | F-2 | v0.1.0-preview.21 | a automatizar | E48e (parte do arquivo) |
| [HDR e resolução trocados juntos ficam na resolução da transmissão](f3-hdr-e-resolucao.md) | F-3 | v0.1.0-preview.21 | dia a dia | HDR visto na tela (uso-do-dia-a-dia.md) |
| [Pacote de diagnóstico não mostra o número da conta Steam](f4-steam-id.md) | F-4 | v0.1.0-preview.22 | testado no PC | — |
| [Registro de quem passa pela frente (evidência do D-MUSICA-TELA)](f5-front-trace.md) | F-5 | v0.1.0-preview.22 | testado no PC | — |
| [Permissão de administrador antiga pede para reinstalar](f6b-migracao-tarefa.md) | F-6b | v0.1.0-preview.23 | testado no PC | — |
| [Aviso de Trigger sumido](f6c-trigger-sumido.md) | F-6c | v0.1.0-preview.23 | testado no PC | — |
| [Porteiro reabre o Playnite já aberto](f7-porteiro-reabre-playnite.md) | F-7 | — | automatizado | TA4b: `scripts/ci-smoke-launchwait.ps1` com o Playnite de mentira `tests/tools/FakePlaynite` (reabre com a chave ligada, ao fechar a transmissão termina, jogo, modo comum e chave desligada não fecham nada); sobra só ver o Playnite de verdade salvar ao sair e voltar em tela cheia no tablet, em `uso-do-dia-a-dia.md` (Playnite reaberto pelo porteiro) |
| [Retomada mantém o início da transmissão (fechar o jogo)](f8-retomada-fechar-jogo.md) | F-8 | — | a automatizar | S-ADB |
| [Foco firme do overlay](foco-overlay.md) | depois da preview.7 | depois da preview.7 | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Tratador global de exceções: erro na tela e erro fatal no meio da transmissão](m25-tratador-global.md) | M25 | v0.1.0-preview.21 | a automatizar | E48e: passos 2 a 5 (a TA5c já cobre o passo 1) |
| [Overlay igual depois das tomadas (PC2a-1)](pc2a-overlay-tomadas.md) | PC2a | v0.1.0-preview.22 | testado no PC | — |
| [Pendências da rodada de 2026-11-23](pendencias-2026-11-23.md) | PR 12d, PR 56 | preview.2 | arquivado | superado pelas rodadas seguintes |
| [Linha de base de performance durante uma sessão](pf0-linha-de-base.md) | PF0 | v0.1.0-preview.20 | testado no PC | — |
| [Launcher: campos e fechamento](pr-10b-launcher-1.md) | PR 10b | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Launcher: transmissão e calibração do atraso](pr-10b-launcher-2.md) | PR 10b | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Tela Perfis: criar e validar](pr-11b-perfis-1.md) | PR 11b | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Tela Perfis: editar, excluir e ponta a ponta](pr-11b-perfis-2.md) | PR 11b | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Módulo de vídeo: resolução (PrimaryDisplayModule)](pr-5a-video.md) | PR 5a | — | automatizado | TA2b: `ResolutionSwitchTests` (troca e volta da resolução sem mudar a taxa, na CI); sobra só olhar a imagem e o logoff, em `uso-do-dia-a-dia.md` (Imagem e HDR) |
| [Módulo de HDR (HdrModule): ligar, desligar e voltar](pr-5b-hdr-1.md) | PR 5b | — | dia a dia | HDR visto na tela (uso-do-dia-a-dia.md) |
| [Módulo de HDR: comparação e monitor sem HDR](pr-5b-hdr-2.md) | PR 5b | — | dia a dia | HDR visto na tela (uso-do-dia-a-dia.md) |
| [Módulo de FPS via RTSS: aplicar e voltar](pr-6-fps-1.md) | PR 6 | — | automatizado | TA2b: `RtssFakeProfileTests` (RTSS falso em arquivo: capturar, aplicar, sem limite, reverter); sobra só o OSD e "sem reabrir" no RTSS real, em `uso-do-dia-a-dia.md` (Fluidez) |
| [Módulo de FPS via RTSS: casos de falha](pr-6-fps-2.md) | PR 6 | — | automatizado | TA2b: `RtssFakeProfileTests` (sem permissão, RTSS não instalado, RTSS sumido na volta) |
| [Auxiliar de gatilho e canal (pipe)](pr-7-canal-1.md) | PR 7 | — | testado no PC | — |
| [Auxiliar publicado em NativeAOT](pr-7-canal-2.md) | PR 7 | — | automatizado | TA4: `scripts/ci-smoke-published.ps1` (Trigger publicado sai 0 e dentro do orçamento) |
| [Casca da interface: janela, temas e idiomas](pr-9a-casca.md) | PR 9a | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [App ligado e bandeja](pr-9b-bandeja-1.md) | PR 9b | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Canal de verdade e restauração na abertura](pr-9b-bandeja-2.md) | PR 9b | — | a automatizar | E48e |
| [Tela Geral: idioma e caminho do log](pr-9c-geral-1.md) | PR 9c | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Tela Geral: arquivo salvo e leitor de verdade](pr-9c-geral-2.md) | PR 9c | — | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Preview.15: abrir, perfil do celular e overlay](preview15-regressao-1.md) | preview.15 (PRs J1, J3, J4) | preview.15 | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Preview.15: gravação pelo overlay](preview15-regressao-2.md) | preview.15 (PR J3) | preview.15 | melhoria contínua | fora do 0.1 (E48c): ganha teste quando a área for mexida |
| [Preview.15: pausa, tela Controle e regressão](preview15-regressao-3.md) | preview.15 (PRs J3, J4) | preview.15 | a automatizar | E48g |
| [Linha de diagnóstico por abertura do overlay](q0-linha-abertura.md) | Q0 | v0.1.0-preview.21 | a automatizar | E48g: passos 2 a 4 (a TA5c já cobre o passo 1) |
| [Congelar o jogo antes de mostrar o overlay](q2-congelar-antes.md) | Q2b | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (TA2 e --ui-test) e passar a "automatizado" |
| [Pausa obrigatória e exceções](q2-pausa-obrigatoria.md) | Q2c | — | a automatizar | E48f |
| [Congelar o Playnite junto com o jogo](q3-congelar-playnite.md) | Q3b | — | a automatizar | E48f |
| [Silenciar o Playnite enquanto o jogo roda](q4-silenciar-playnite.md) | Q4b | — | dia a dia | som (uso-do-dia-a-dia.md) |
| [S4 · Controles no celular: botões, traseiros, vibração e resposta (cerca de 15 min)](s4-controles-1.md) | S4 (ADR 0042, 0053) | v0.1.0-preview.21 | testado no PC | — |
| [S4 · Controles no Xbox e no notebook: caminho do controle e combos com View](s4-controles-2.md) | S4 estendido (ADR 0053) | — | dia a dia | controle físico (uso-do-dia-a-dia.md) |
| [Marcar problema (bandeja e overlay)](t3-marcar-problema.md) | T3b | — | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado" |
| [Pacote de diagnóstico v2 pela linha de comando](t9a-diagnose-comando.md) | T9a | v0.1.0-preview.21 | automatizado | TA4: `scripts/ci-smoke-published.ps1` (`--diagnose`: caminho, seções, privacidade, tamanho, `--horas`) |
| [Pacote de diagnóstico v2: Playnite e estado](t9b-diagnose-playnite.md) | T9b | v0.1.0-preview.21 | automatizado | TA4b: `scripts/ci-smoke-published.ps1` (seção 4) com uma pasta de Playnite de mentira, evento do Windows e `paused.json`; a privacidade também tem teste de unidade (`DiagnosticPackageScenarioTests`) |
| [Pacote de diagnóstico v2: última sessão e eventos do Windows](t9b-diagnose-sessao-eventos.md) | T9b | v0.1.0-preview.21 | automatizado | TA4b: `scripts/ci-smoke-published.ps1` (seção 4) (cabeçalho da última sessão e linha `Windows event logs`, com um evento do Application escrito na hora); a janela de 2 min antes e 10 min depois e `--horas` têm teste de unidade (`LastSessionAndWindowsEventsTests`) e o passo 3 do TA4 |
| [Pacote de diagnóstico v2: telas, GPU, controle e programas](t9b-diagnose-sistema.md) | T9b | v0.1.0-preview.21 | automatizado | TA4b: `scripts/ci-smoke-published.ps1` (seção 4) confere as linhas do XInput, do ViGEmBus e dos processos e que nada falhou ao ler; os valores de tela, HDR e placa de vídeo só se comparam com o Windows no PC, em `uso-do-dia-a-dia.md` (Pacote de diagnóstico) |
| [Pacote de diagnóstico v2: pela bandeja e pelo overlay](t9c-gatilhos-bandeja-overlay.md) | T9c | v0.1.0-preview.21 | a automatizar | E48d: conferir cada passo contra o teste que já existe (--ui-test (parte do overlay)) e passar a "automatizado" |
| [Pacote de diagnóstico v2: botão na tela Log](t9c-pacote-tela-log.md) | T9c | v0.1.0-preview.21 | a automatizar | E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado" |
| [Pacote de diagnóstico v2: aceite nos três cenários](t9d-aceite-cenarios.md) | T9d | v0.1.0-preview.21 | automatizado | TA4b: `scripts/ci-smoke-published.ps1` (seção 4) e `DiagnosticPackageScenarioTests` (os três cenários com os dados falsos, o erro no Resumo e o limite de 200 KB) |
