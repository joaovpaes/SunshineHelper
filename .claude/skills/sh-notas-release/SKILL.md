---
name: sh-notas-release
description: Regra de lançamento do SunshineHelper (ADR 0040). Use sempre que for publicar uma preview, uma candidata (rc) ou uma versão estável, escrever notas de versão, decidir se uma versão foi aprovada no teste, fazer correção urgente ou voltar a uma versão anterior. Não use para PRs comuns.
---

# Regra de lançamento · SunshineHelper

Princípio: **testar antes de promover**. Uma versão só sobe de degrau depois de passar no teste do degrau anterior.
Publicar uma preview antes do teste é o normal: ela é o veículo do teste.

## Degraus
| Degrau | Nome e etiqueta | Quando | Como publica |
|---|---|---|---|
| 1 | Pacote de PR (sem etiqueta) | Só em PR arriscado, se o usuário quiser testar antes de mesclar (rótulo `testar-pr`) | Artefato da CI por 7 dias; **não** é versão |
| 2 | Preview `vX.Y.0-preview.N` | **Fechamento do ciclo, quando o objetivo estiver pronto** | Pré-versão no GitHub; nunca marcada como a mais recente |
| 3 | Candidata `vX.Y.0-rc.N` | Todos os itens do marco feitos e a última preview aprovada | Pré-versão; só correções a partir daqui (nada novo) |
| 4 | Estável `vX.Y.0` | Candidata aprovada no teste de 15 min no AP4 | workflow `promover.yml` cria o rascunho; publicar o rascunho depois do "pode promover" |

Numeração:
- As previews continuam a sequência atual (0.1.0-preview.21, .22…) e recomeçam em 1 a cada marco
  (0.2.0-preview.1).
- Correção urgente de estável: `vX.Y.1`, `vX.Y.2`…
- **Nunca** republique um número já usado: correção sai no número seguinte.

## Fechamento do ciclo (quando o objetivo estiver pronto)
Quando o objetivo do ciclo estiver pronto, ou o usuário informar cerca de 92% da cota semanal (quando a cota for o limite), ou disser "fechar o ciclo": **sem PR novo do plano**. Ordem:
1. Terminar (ou parar em ponto seguro) o PR em andamento.
2. Gerar o rascunho com `python tools/gerar_rascunho_notas.py <etiqueta>` (lê o `diario.log` desde a etiqueta anterior; E49) e reescrever cada `TODO(E49)` (a lista de publicação barra notas com o marcador). Notas (`docs/releases/<etiqueta>.md`), com Resumo para o João, Pré-requisitos, Limites conhecidos e Aparelhos
   testados.
3. Criar a issue "Teste da <etiqueta>".
4. Rodar `python tools/checar_publicacao.py <etiqueta>` e mostrar o resultado. Na estável, o script exige a issue da última rc com "AP4 · BT-A e BT-B" e "Regressão de 15 min no AP4" marcados (Q7c).
5. Esperar o **"pode publicar"** e publicar.
6. Atualizar a seção Versões do `ESTADO.md` e escrever o aviso de sessão com a primeira mensagem da próxima sexta.
O que sobrar de cota vira correção pequena. Sem preview publicada não há o que testar; por isso publica-se **antes** de a
cota acabar, e não "na sexta".
**Se a cota acabar antes de publicar:** o fechamento vira a primeira tarefa da sexta 17h (o usuário testa a preview
anterior). Se as notas e a issue de teste já estavam na `main`, o usuário pode rodar o workflow manual de pré-versão no
GitHub (Actions › Run workflow); os nomes dos campos desse workflow **a confirmar** no PR A10.

## Lista de publicação (rode `python tools/checar_publicacao.py vX.Y.0-preview.N` e cole o resultado)
- [ ] Todos os PRs do ciclo mesclados; nenhum PR aberto para este número
- [ ] Último run da CI na `main` verde
- [ ] Notas em `docs/releases/<etiqueta>.md` no **formato do repositório** (copie `docs/releases/_modelo.md`):
      **`## English` primeiro, `## Português` depois**, o mesmo conteúdo nos dois, pelo menos 800 caracteres. O workflow
      `preview-release.yml` **recusa** a publicação se faltar uma língua, se a ordem estiver trocada ou se o texto for curto
- [ ] Notas com a seção **Pré-requisitos / Requirements** (modelo abaixo), com o Windows deste PC (versão e build)
- [ ] Notas com a linha **Limites conhecidos / Known limits** (modelo abaixo; ADR 0052)
- [ ] Notas com **Aparelhos testados nesta versão / Devices tested in this version** (da matriz; ADR 0053)
- [ ] Notas com **Jogos testados / Games tested** (por categoria JR1 a JR4, sem nomes) e a frase **Launchers testados / Launchers tested** (testados e previstos, ADR 0057)
- [ ] Issue "Teste da <etiqueta>" criada (modelo `teste-semana.yml`; candidata usa `teste-candidata.yml`) com uma
      caixa por roteiro do que mudou
- [ ] Recurso novo atrás de interruptor, **desligado** (na candidata: no estado decidido para a estável)
- [ ] **Rotina por versão (E6, adendo do ADR 0047):** o script diz se o auxiliar de administrador mudou desde a versão anterior. Mudou:
      a issue de teste leva a caixa "Auxiliar de administrador: Remover e Permitir, JR2, sem exceção e sem alerta do Defender", marcada
      depois da prova com o arquivo da CI (a estável exige). Não mudou: nada, nem a caixa
- [ ] **Defender:** o script lê os alertas deste PC desde a versão anterior. Sem alerta, as notas não falam dele. Com alerta: reabrir
      D-DEFENDER-AUXILIAR, enviar o arquivo da CI ao WDSI e pôr "Known warning" / "Aviso conhecido" com o SHA-256, sem mandar desligar a proteção
- [ ] **Assinatura:** o pacote só sai se todos os programas estiverem sem assinatura ou todos com assinatura aceita
      (`scripts/ci-check-signature.ps1`); as notas dizem qual dos dois em "Code signing policy"
- [ ] Nenhum problema bloqueante aberto da versão anterior (ou justificativa no corpo)
Só publique depois do **"pode publicar"** do usuário. Candidata e estável exigem **"pode promover"**.

## Quando uma versão está aprovada
- Preview: todas as caixas da issue marcadas, nenhum problema **bloqueante** aberto, autoverificação dentro das metas.
- Candidata: o mesmo + regressão de 15 min no AP4 + matriz de compatibilidade atualizada. **Não se espera tempo de uso**
  (nem uma semana, nem relato): o único teste manual do autor é o teste livre de 15 min; relatos de uso ele envia quando
  quiser e **nenhuma issue fica presa a eles** (decisão de 2026-12-09).
Leia a issue com `python tools/ler_teste_semana.py <etiqueta>` (5 linhas); não peça prints.

## Gravidade de problema (rótulo na issue do problema)
| Gravidade | Exemplos | Efeito |
|---|---|---|
| `bloqueante` | Impede jogar; PC não restaura; transmissão cai ou não abre; perda de configuração | Impede promover; primeira tarefa do próximo ciclo |
| `importante` | Recurso novo falha mas o interruptor desliga | Desligar a chave; corrigir no próximo ciclo; não bloqueia |
| `menor` | Texto, alinhamento, cosmético | Quando der |

## Se o teste falhar
1. Recurso novo: orientar o usuário a desligar a chave em Geral › Recursos em teste.
2. Ainda ruim: orientar a reinstalar a versão aprovada anterior (página Releases; as três últimas previews e todas as
   estáveis ficam publicadas).
3. Registrar com `fechar_pr.py problema ...` e corrigir no número seguinte.

## Promoção para estável
- A estável sai **do mesmo commit** da candidata aprovada (a etiqueta aponta para ele). A CI recompila só para
  carimbar a versão e confere que o commit é o da candidata; nada novo entra.
- Ordem: notas `docs/releases/vX.Y.Z.md` mescladas na `main` → `checar_publicacao.py vX.Y.Z` → **"pode promover"** →
  `gh workflow run promover.yml -f candidate=vX.Y.Z-rc.N` → conferir o rascunho → `gh release edit vX.Y.Z --draft=false
  --latest` → conferir que `gh api repos/{owner}/{repo}/commits/vX.Y.Z --jq .sha` é o commit da candidata.
- Não há teste manual extra na estável: ela é o mesmo commit da candidata, já testada (15 min no AP4); o `promover.yml` confere o commit.
- Velopack (a partir do 0.2): preview e candidata no canal `preview`; estável no canal `stable`.

## Correção urgente (hotfix)
- Só para `bloqueante` numa estável.
- Ramo `release/X.Y`, criado a partir da etiqueta da estável.
- Correção mínima com teste; preview curta (`vX.Y.1-rc.1`) testada; depois a estável `vX.Y.1`.
- A mesma correção volta para a `main` num PR.

## Notas de versão (modelo)
O arquivo `docs/releases/<etiqueta>.md` é o texto da release no GitHub, **público**. Estrutura (a mesma nos dois idiomas,
**`## English` primeiro, depois `## Português`**), a partir do `_modelo.md` do repositório:
1. Resumo / Summary (uma ou duas frases: para quem é a versão e o mais importante que ela traz)
2. O que mudou / What changed (Novo, Melhorado, Corrigido: o que o usuário **vê ou nota**, não nomes de PR)
3. Como atualizar / How to update
4. **Pré-requisitos / Requirements** (obrigatório em toda preview, candidata e estável; ADR 0051)
5. **Limites conhecidos / Known limits** (obrigatório; ADR 0052; inclui o que ainda não funciona ou exige cuidado)
6. **Aparelhos testados nesta versão / Devices tested in this version** (obrigatório; ADR 0053)
6b. **Jogos testados / Games tested** (obrigatório; por categoria, **nunca o nome dos jogos**)
7. Como conferir o arquivo / How to check the file (SHA256)
O **"Resumo para o João"** (até 5 linhas sem jargão, pt-BR) **não vai nas notas**: vai para o corpo do PR das notas e para a
resposta ao usuário.

### Seção de pré-requisitos (copiar e preencher)
- **Sistema / OS:** Windows 11 x64, versão e build mais recentes. Desenvolvido e testado em
  **Windows 11 <DisplayVersion> (build <CurrentBuild>.<UBR>)**: leia de
  `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` neste PC (o `checar_publicacao.py` confere).
  Windows 10, builds antigas do Windows 11 e Arm64 não são suportados.
- **Hardware / Hardware:** os requisitos mínimos do Sunshine na versão aprovada (placa de vídeo, processador,
  memória, rede), copiados da tabela do README; link para a documentação oficial do Sunshine.
- **Dependências / Dependencies:** versões aprovadas (lista do ADR 0041) de Sunshine, Moonlight, Playnite, ViGEmBus e
  RTSS.
- Uma linha final: "o SunshineHelper não exige nada além disso; o runtime do .NET vem no instalador".
Em pt-BR e em inglês, com os mesmos dados. Se o README mudou de requisito nesta versão, diga isso no Resumo.

### Linha de limites conhecidos (copiar; acrescente os limites específicos da versão, se houver)
- **pt-BR:** "O ajuste fino de cada jogo, aparelho, Moonlight e Sunshine é com você: o SunshineHelper cuida do PC e da
  sessão, não configura os jogos. Veja `docs/ajuste-por-jogo.md`."
- **en:** "Per-game and per-device tuning (game, Moonlight and Sunshine settings) is up to you: SunshineHelper looks
  after the PC and the session and does not configure games. See `docs/ajuste-por-jogo.md`."

### Linha de aparelhos testados (da `docs/matriz-dispositivos.md`; nunca invente resultado)
- Liste cada aparelho (AP1 a AP6) **realmente testado nesta versão**, com a cor do resultado e o cliente Moonlight com a
  versão; aparelho não testado aparece como "não testado nesta versão".
- **pt-BR:** "Aparelhos testados nesta versão: AP1 (Xbox, Moonlight Xbox da comunidade, verde), AP3 (notebook, verde)…
  Resultados observados pelo autor; não são garantia."
- **en:** "Devices tested in this version: AP1 (Xbox, community Moonlight Xbox, green), AP3 (laptop, green)… Results
  observed by the author; not a guarantee."

## Como publicar (workflow que já existe)
- O workflow é `.github/workflows/preview-release.yml` ("Preview release"). Só roda à mão (`workflow_dispatch`), com **um**
  campo: `tag` ("Tag of the preview, e.g. v0.1.0-preview.1"). Ele só aceita o formato `vX.Y.Z-preview.N` (o A10 acrescenta
  `-rc.N`). Antes de compilar, confere as notas; depois compila, gera `SHA256SUMS.txt` e cria a release **como
  pré-versão**.
- Com o "pode publicar": `gh workflow run preview-release.yml -f tag=<etiqueta>` e `gh run watch`; depois
  `gh release view <etiqueta>`.
- **Plano B (a cota do Claude acabou):** o usuário faz no GitHub: aba **Actions** › **Preview release** › **Run workflow**
  (ramo `main`) › campo **Tag of the preview** › digita a etiqueta › **Run workflow**. Exige as notas já **mescladas na
  `main`**, nos dois idiomas.
- Um PR que mexe em `docs/releases/**` ou no workflow já dispara um **build de teste** (sem criar release).

### Linha de jogos testados (da `docs/matriz-dispositivos.md`; nunca o nome dos jogos)
- Use os IDs e as categorias: JR1 (sem launcher, usuário normal), JR2 (sem launcher, administrador), JR3 (loja da
  Microsoft, Xbox Play Anywhere) e JR4 (Steam); diga quais foram testados **nesta** versão.
- **Launchers (ADR 0057):** testados = **Steam** e **app Xbox**. Previstos, **sem teste** = GOG Galaxy, EA app, Ubisoft
  Connect, Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay. **Nunca escreva "suportado"** para um previsto.
- **Anticheat e multiplayer online:** adiados; diga "jogos online com anticheat: não testados".
- **pt-BR:** "Jogos testados: JR1 (sem launcher), JR2 (sem launcher, administrador), JR4 (Steam). Launchers testados: Steam
  e app Xbox. Previstos, sem teste: GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher,
  Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay. Jogos online com anticheat:
  não testados."
- **en:** "Games tested: JR1 (no launcher), JR2 (no launcher, administrator), JR4 (Steam). Launchers tested: Steam and the
  Xbox app. Predicted, untested: GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher,
  Rockstar Games Launcher, Amazon Games, itch.io and HoYoPlay. Online games with anti-cheat:
  not tested."
