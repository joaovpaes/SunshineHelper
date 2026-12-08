# E48c · Corte dos 61 roteiros "a automatizar" (decidido, 2026-12-08)

**Decidido:** o João aprovou o corte como está ("pode seguir", 2026-12-08). Aplicado no índice no PR #340:
grupo 1 → E48d, grupo 2 → E48e, E48f, E48g (f8 fica no S-ADB), grupo 3 → situação "melhoria contínua".

## Resultado da conferência (E48d, 2026-12-08)

Os 25 roteiros do grupo 1 passaram a **automatizado**; a linha "Destino" de cada um diz que teste cobre cada passo.
Além do `--ui-test` e do FlaUI, boa parte é coberta pelos testes de regra (`AdjustModelTests`, `ControlModelTests`,
`CloseGameServiceTests`, `OverlayFreezeFirstTests`, `ElevatedClose*Tests` e outros). O que sobrou:

| Sobra | Vai para |
|---|---|
| O app reaberto solta o jogo de administrador que ficou pausado (i2-pausa-admin-1, passo 3; P2) | E48e |
| Menu da bandeja: Marcar problema e Gerar pacote (t3, passos 1, 2 e 5; t9c-gatilhos, passo 1) | melhoria contínua |
| Detalhes de tela: Procurar, frase do Painel, lista vazia, "Não" do Excluir, perfil padrão ao reabrir, Gravar as teclas, Abrir o arquivo e a pasta, tela Log depois do pacote do overlay | melhoria contínua |
| Visual: barra azul, troca de tema com o app aberto, texto cortado | melhoria contínua até o E37 |
| Só se vê usando: aparência do overlay, foco em jogos reais, som, HDR, controle físico, anticheat, extensão num Playnite de verdade | `uso-do-dia-a-dia.md` (linhas novas: Foco do overlay, Extensão do Playnite) |

## O que se descobriu

As tarefas TA2 a TA6 já foram feitas e mescladas, e cada uma dizia "fecha os roteiros da área". Mas o índice
(`docs/testes/INDICE.md`) **não foi atualizado** depois delas: os 61 roteiros continuam marcados "a automatizar".
Ou seja, boa parte do trabalho já existe; falta conferir passo a passo e reclassificar.

Testes que já existem e cobrem esses roteiros:
- **Overlay** (`--ui-test` na CI, TA5a a TA5c): abre pelo combo, pega o foco, congela o jogo, fecha com B, descongela,
  devolve o foco, percorre todas as telas, faz o pacote, marca problema, aplica e salva perfil, linha q0, erro injetado.
- **Telas do app** (FlaUI, TA6a e TA6b): os 7 itens do menu, Perfis completo, Controle, Atalhos, Launcher, fechar jogo,
  Log com pacote, Geral (idioma e caminho do log).
- **Congelar e janelas** (TA2): `WindowsProcessPauserTests`, `WindowsGameProcessSearchTests`,
  `WindowsDesktopWindowListTests`, `FileSessionSnapshotStoreTests`.
- **Administrador** (TA3 e TA3b): `ElevatedClose*Tests`, `WindowsElevatedGameCloserTests`,
  `WindowsGameWindowControllerTests` e a tarefa real na CI (`scripts/ci-smoke-elevated-task.ps1`).

## Critério do corte

**Essencial para o 0.1** = o que, se quebrar, fere um pilar do marco: o overlay sem falhas (P1), o PC voltar ao
estado anterior (P2) e não segurar a transmissão (P3). **Melhoria contínua** = telas e opções secundárias, de risco
baixo, que o uso do dia a dia e o "Marcar problema" já pegam; ganham teste quando a área for mexida (regra de
`docs/regras/testes-automatizados.md`: "ao mexer em área que só tem roteiro, primeiro cobrir por teste").

## A proposta (61 roteiros em 3 grupos)

### Grupo 1 · Já coberto: conferir e marcar "automatizado" (25)
Trabalho: ler cada passo contra o teste; o passo que sobrar (se houver) vai para o grupo 2 ou 3.

| Área | Roteiros | Teste que cobre |
|---|---|---|
| Overlay (9) | adr0015-pr-f-overlay-1, foco-overlay, adr0019-pr-i1-pausa-1, adr0018-pr-g3-perfis-1, adr0023-pr-m1-salvar-1, t3-marcar-problema, t9c-gatilhos-bandeja-overlay (parte do overlay), adr0020-pr-j3-overlay-1, adr0021-pr-k2-janelas-1 | `--ui-test` |
| Telas do app (10) | pr-9a-casca (menu), pr-9c-geral-1, pr-11b-perfis-1, pr-11b-perfis-2, pr-10b-launcher-1, adr0015-pr-e-tela-controle-1, adr0015-pr-h2-atalhos-app-1, adr0016-pr-d-fechar-3, t9c-pacote-tela-log, adr0022-pr-l2-botao-1 | FlaUI |
| Administrador (4) | adr0017-pr-d2a-elevado, adr0017-pr-p1-focus, adr0016-pr-d-fechar-1, adr0019-pr-i2-pausa-admin-1 | TA3 e TA3b |
| Congelar (2) | q2-congelar-antes, adr0021-adendo-pausa-janelas-1 | TA2 e `--ui-test` |

### Grupo 2 · Essencial para o 0.1: falta teste, entra antes da candidata (16)

| Pilar | Roteiros | Como |
|---|---|---|
| P2 · PC volta ao estado | pr-9b-bandeja-2 (restauração na abertura), f2-hdr-apos-reinicio (parte do arquivo), m25-tratador-global (passos 2 a 5: erro fatal no meio da transmissão desfaz) | snapshot pendente em disco → abrir o app → desfaz; erro injetado |
| P1/P2 · Congelar e pausar | adr0019-pr-i1-pausa-2, adr0019-pr-i1-pausa-3, q2-pausa-obrigatoria, q3-congelar-playnite, adr0021-adendo-pausa-janelas-2 | jogo e Playnite de mentira na CI |
| P1 · Jogo de administrador | adr0016-pr-d-fechar-2, adr0017-pr-p2-frente-1, adr0017-pr-p2-frente-2, adr0019-pr-i2-pausa-admin-2 | processo elevado no runner (TA3) |
| P1 · Overlay | adr0015-pr-f-overlay-2 (restaurar, fim e opções), q0-linha-abertura (passos 2 a 4) | `--ui-test` |
| P3 · Transmissão | f8-retomada-fechar-jogo | tablet pelo cabo (S-ADB), antes de cada preview |
| P1 · Regressão | preview15-regressao-3 (pausa e queda) | `--ui-test` |

Estimativa: 3 PRs (restauração; pausa e Playnite; administrador e overlay).

### Grupo 3 · Melhoria contínua: sai do 0.1 (20)
Ficam com a situação nova **"melhoria contínua"**: o roteiro continua no índice, não vai ao João e ganha teste quando a
área for mexida.

| Área | Roteiros |
|---|---|
| Atalhos | adr0015-pr-h1-atalhos-1, adr0015-pr-h1-atalhos-2, adr0015-pr-h2-atalhos-app-2 |
| Combos e tela Controle | adr0015-pr-e-tela-controle-2, adr0020-pr-j1-combos, adr0020-pr-j3-overlay-2, adr0020-pr-j3-overlay-3, adr0020-pr-j4-perfis-1, adr0020-pr-j4-perfis-2 |
| Ajustes e Salvar | adr0018-pr-g3-ajustes-1, adr0018-pr-g3-ajustes-2, adr0023-pr-m1-salvar-2, adr0023-pr-m1-salvar-3 |
| Janelas | adr0021-pr-k2-janelas-2 |
| Extensão do Playnite | adr0022-pr-l2-botao-2 |
| Telas do app | pr-9b-bandeja-1, pr-9c-geral-2, pr-10b-launcher-2 |
| Regressão antiga | preview15-regressao-1, preview15-regressao-2 |

## Resultado se aprovado

- 0 roteiros de passo a passo para o João (já era a regra; continua).
- O 0.1 fica com 25 conferências (grupo 1, um PR só de documentação e índice) e 16 testes novos (grupo 2, 3 PRs).
- 20 roteiros saem do caminho do 0.1 (grupo 3), sem sumir.
- `tools/gerar_indices.py` ganha a situação "melhoria contínua".
