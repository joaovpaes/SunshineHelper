# Revisão de cobertura de testes (2026-12-07)

Pedido do João: cobertura automatizada alta; só chega a ele o que não dá para automatizar (entrada que só o jogo
detecta, o que só o olho ou o ouvido percebem). Isso vira **uso do dia a dia**, relatado pelo "Marcar problema" (T3).
Regra base: `docs/regras/testes-automatizados.md`.

## 1. Onde estamos (medido nesta data, `dotnet test` com coverlet, linhas)

| Projeto | Testes | Cobertura | Leitura |
|---|---|---|---|
| Application | 858 | **92%** | Bom. Buraco maior: `OverlaySession` (68%, 264 linhas sem teste) |
| Domain | 296 | **80%** | Buracos fáceis: `SettingsValidator` 39%, `ProfileForm` 0%, `SunshineLogLevelCheck` 0% |
| Infrastructure | 150 | **54%** | Adaptadores do Windows: resolução 5%, HDR 7%, RTSS 1%, snapshot em arquivo 0%, lista de janelas 0% |
| App (WPF) | 67* | **0%** | Telas, overlay, `AppHost` e bandeja: ~3.200 linhas sem nenhum teste |
| Elevated, Trigger, LaunchWait | 76 / 0 / 0 | fora da medição | Trigger e porteiro sem teste próprio |

\* testes de arquitetura e recursos; não executam o código do App.

**Correção (TA1, mesmo dia):** somando todas as suítes e tirando o código gerado (Regex e CsWin32 em `obj\`), o
Domain já estava em 99% (`ProfileForm` 100%; faltavam 6 linhas do `SettingsValidator` e 1 do `SunshineLogLevelCheck`),
o Application em 93% e o Infrastructure em 52%. O relatório da CI passou a medir assim (`scripts/check-coverage.ps1`).

A CI já roda tudo num Windows de verdade (`windows-2025`, como administrador) e já mede a performance (`--perf-smoke`,
PF3). **Isso é o que mais destrava:** quase tudo que hoje é roteiro manual de "abrir, clicar, conferir arquivo,
congelar processo, tarefa de administrador" pode rodar lá.

## 2. Os roteiros pendentes (75 de 103) em três grupos

**A. Automatizável (vira teste; o roteiro sai).**

| Área | Roteiros | Como automatizar |
|---|---|---|
| Pacote de diagnóstico | t9a, t9b (3), t9c (2), t9d | `--diagnose` na CI com logs de exemplo; portão de privacidade já existe |
| Administrador | adr0017 d2a, d2c, p1, p2; adr0019 i2 (2); adr0016 d (3) | Runner é administrador: processo de teste elevado; fechar, focar, congelar; instalar e remover a tarefa |
| Congelar e pausar | adr0019 i1 (3), q2 (2), q3, adr0021 adendo (2) | Processo "jogo" e "Playnite" de mentira; conferir suspensão e retomada |
| Canal, Trigger, porteiro | pr-7 canal-2, f7 | Publicar NativeAOT na CI, chamar contra o app: sai 0 e no orçamento (P3) |
| Restauração | pr-9b-2, f2 (parte do arquivo), m25 | Snapshot pendente em disco → abrir o app → desfaz; erro injetado → log |
| RTSS (arquivo) | pr-6 (2) | Perfil do RTSS de exemplo em pasta temporária: aplicar e voltar o arquivo |
| Resolução | pr-5a | Runner tem placa de vídeo virtual: trocar e voltar (a provar; se falhar, vai ao grupo C) |
| Telas do app | pr-9a, pr-9c (2), pr-10b (2), pr-11b (2), adr0015 e, h2 (4), adr0020 j1, j4 (2), adr0022 l2 (2), aviso-nivel-log | Interface automatizada (FlaUI) com IDs de automação: abrir, preencher, salvar, conferir o `settings.json` |
| Overlay | adr0015 f, h1 (4), adr0018 g3 (3), adr0020 j3 (3), adr0021 k2 (2), adr0023 m1 (3), q0, t3, foco-overlay, preview15 (3) | Modo `--ui-test` com controle falso e janela de "jogo" falsa: abrir pelo combo, foco em 100/300 ms, congela, ações, fecha, descongela |

**B. Já provados ou superados (arquivar).** adr0022 adendo música (extensão 0.3.0 tirou o código), adr0022 l1 (2)
(extensão em uso diário), pendencias-2026-11-23, diagnostico-admin-foco (evidência já colhida), adr0015 b (2) (leitor do
controle: lógica testada; o físico vai ao grupo C).

**C. Só humano (uso do dia a dia, sem roteiro passo a passo).** HDR visto na tela (pr-5b, f2, f3), o limite do RTSS
deixar o jogo liso, botões físicos, traseiros e vibração (S4), combo pego dentro do jogo e jogo de tela cheia exclusiva
(JR1 a JR4), som (q4, d-musica), latência e fluidez (PF7, BT-A, BT-B), aparência do overlay sobre o jogo. Para isso,
uma **lista curta do que observar** (uma página) e o "Marcar problema" quando algo sair errado.

## 3. Tablet conectado (adb) — vale a pena? **Sim, como spike antes do código (antecipar o E47).**

O que dá: o PC manda o tablet (cabo USB, depuração ligada) abrir o Moonlight numa transmissão, tirar print da tela do
tablet (o Claude lê a imagem), tocar nos controles na tela do Moonlight (vira controle Xbox no PC) e encerrar. Com isso
o Claude roda sozinho, numa sessão local, o teste de ponta a ponta: conecta → aplica o perfil → overlay abre e aparece
→ fecha → PC volta ao estado anterior (confere o `app.log`).

O que não dá: controle físico, HDR percebido, som, sensação de latência, jogos reais com anticheat.

**Tela bloqueada (senha por causa das crianças):** com o cabo, o adb funciona com o tablet bloqueado, mas o Android
não deixa abrir o Moonlight nem tocar por cima da tela de bloqueio. O script acorda o tablet, digita a senha e, no fim,
bloqueia de novo. A senha fica no Gerenciador de Credenciais do Windows (protegido pelo login), nunca no repositório nem
em log (P11). Só o primeiro uso pede o tablet desbloqueado ("Sempre permitir deste computador").

Riscos a provar no spike: combo de dois botões ao mesmo tempo pela tela de toque; o Moonlight aceitar o comando de abrir
a transmissão; a depuração continuar ligada depois de reiniciar o tablet. Requisito extra só no ambiente de teste
(adb), nada no app (P14). Custo para o João: uma vez ligar a depuração e deixar o cabo.

## 4. Plano aprovado pelo João em 2026-12-07 (épico E48, marco 0.1, antes do C3/C4)

| ID | PR | Fecha roteiros |
|---|---|---|
| TA0 | Reclassificar os roteiros (situação nova "automatizado" e "arquivado" no índice), lista "uso do dia a dia", skill `sh-roteiro-teste` revista | grupo B; aponta A para TA1–TA6 |
| TA1 | Relatório de cobertura na CI (sem barrar ainda) + Domain: `SettingsValidator`, `ProfileForm`, `SunshineLogLevelCheck`; os 2 testes que falham com a tarefa instalada | aviso-nivel-log |
| TA2 | Infrastructure no runner: snapshot em arquivo, RTSS (arquivo), resolução, congelar processo de mentira, lista de janelas | pr-5a, pr-6, i1, q2, q3 |
| TA3 | Administrador no runner: tarefa, fechar, focar e congelar processo elevado | d2a, d2c, p1, p2, i2, d |
| TA4 | Trigger NativeAOT e porteiro na CI (sai 0, orçamento) + `--diagnose` com logs de exemplo | pr-7, f7, t9 |
| TA5 | `--ui-test`: controle falso e jogo falso; overlay de ponta a ponta na CI (parte do E37 antecipada) | overlay, q0, t3, m25 |
| TA6 | FlaUI: telas do app (Geral, Perfis, Controle, Atalhos, Launcher, Log) com IDs de automação (M18 antecipado) | telas do app |
| TA7 | Cobertura vira portão: não pode cair (catraca) | — |
| S-ADB | Spike do tablet (E47 antecipado); se passar, vira o teste de ponta a ponta antes de cada preview | parte do grupo C |

Meta ao fim: Domain e Application ≥ 90%, Infrastructure ≥ 75%, App ≥ 50%, e nenhum roteiro manual pendente que não
seja do grupo C. Depois, o ROADMAP segue no C3/C4 (M29, M30 e Q5 casam com este épico: tempo falso e controle testável).
