# Testes automatizados primeiro (decisão do João, 2026-12-07; pilar P10)

Abra este arquivo antes de planejar qualquer código novo que exija teste.

## Regra
- **Todo caso de uso tem teste automatizado** (unidade, integração ou, quando preciso, passo da CI no Windows).
  Para o João só vai o que **realmente não dá para prever nem automatizar** (aparelho de verdade, tela, HDR, som,
  controle, sensação de latência).
- **Código novo que exija teste traz, no mesmo PR, um estudo curto de automação** (seção "Automação" do PR, 3 a 6 linhas):
  1. o que precisa ser provado;
  2. como automatizar (tomada/falso, `FakeTimeProvider`, `TimerClock` quando há espera ou relógio, passo da CI no runner Windows, teste de arquitetura);
  3. o que **não** dá para automatizar e por quê (vira roteiro em `docs/testes/<id>.md` para o AP4);
  4. o que foi automatizado agora e o que fica como dívida (com ID no ROADMAP).
- Roteiro manual sem esse estudo não vale: o PR volta. Roteiro que o estudo mostrar ser automatizável vira teste, e o
  roteiro encolhe.
- Ao mexer em área que hoje só tem roteiro manual, o primeiro passo é ver se dá para cobri-la por teste (skill
  `sh-roteiro-teste` descreve o que sobra para o PC).

## Como aplicar
- O estudo entra na auto-revisão do PR (skill `sh-padroes-codigo`) e na lista "O que o usuário precisa fazer": se a
  lista tiver item que o estudo diria ser automatizável, está errado.
- Comportamento do Windows que só roda no PC continua exigindo prova no PC (P10), mas com o mínimo de passos para o João.

## Catraca de cobertura (TA7)
- A CI mede a cobertura de linhas de cada parte (Domain, Application, Infrastructure, Protocol, App) e compara com
  `scripts/coverage-baseline.json`. Cair mais de 0,3 ponto abaixo do valor gravado **reprova o PR**: código novo vem
  com teste.
- Quando a CI avisar que uma parte subiu 1 ponto ou mais, grave o novo valor (o medido na CI, não no PC: lá testes de
  administrador, de tela e de FlaUI pulam) no mesmo PR. Nunca baixe um valor sem explicar no corpo do PR.
- Mínimo fixo de 80% em Domain e Application continua (portão da fase 1, item 5).

## Falhou na CI: onde olhar (CI2, adendo do ADR 0036)
- Primeiro o "Resumo de erros" da execução. Depois `gh run download <run> -n evidencias` (job `rapido`:
  `evidencias-rapido`): `testes/` (TRX), `telas/` (foto do FlaUI), `ui-diff/`, `app/` (`app.log` e medições). Dura 7 dias.
- "TRAVOU OU DERRUBOU O PROCESSO" no resumo: o teste ficou 5 min calado ou o processo caiu com ele aberto.

## Teste instável: quarentena (CI1, adendo do ADR 0036)
- Falhou na CI sem relação com o PR: registre o problema (`fechar_pr.py problema`). Corrigir vem primeiro; a quarentena é
  para quando a causa não está provada, e **só com a concordância do João** (o teste deixa de travar PR).
- Pôr: no método, `[Trait("Category", "Quarantine")]` e `[Trait("Problem", "<ID>")]`, com o ID em aberto.
- Tirar: com 20 execuções verdes seguidas na `main` (`python tools/quarentena.py contar`; o fluxo semanal também mostra).
  Tire a marca e ponha o ID no `Fecha:` do mesmo PR.

## Teste completo no tablet (decisão do João, 2026-12-13)
- **Voltou a valer em 2026-12-22 (João):** ficou suspenso naquele dia, depois de abrir um jogo errado. Ele desistiu do roteiro à
  mão, com uma condição: **só abrir os jogos certos** (abaixo). Se ele pedir um roteiro à mão, vale o `tools/roteiro_tablet.py`.
- `tools/tablet_e2e.ps1` é longo: a lista padrão, cerca de 1h15 previstos; a `cortina` com 10 voltas, cerca de 1h45. Roda **só
  depois de uma preview publicada**, adaptado ao que a preview trouxe. Não faz parte de PR nem da CI.
- **Só com autorização do João**: o Claude pede antes (cartão) e o roteiro ainda pergunta numa janela no PC (padrão
  "Não").
- **Cancelar:** segurar Ctrl + Shift + Q por 1 segundo (ou pedir no chat: o Claude cria `e2e-cancel` em
  `%TEMP%\sunshinehelper-tablet`). O roteiro encerra a sessão, devolve o PC e relata o que rodou.
- Na tela do PC aparece a caixa "Teste automatizado em execução" (`tools/tablet_status.ps1`): progresso, tempo, falhas e
  como cancelar. Não rouba o foco e não sai nas capturas. Sem o Claude: dois cliques em `tools/testar_tablet.cmd`.
- **Bloco `cortina` (E23, prova do ADR 0034):** fora da lista padrão; `-Only cortina` (ou `cortina-JR2`) `-Rounds 10`,
  cerca de 2,5 min por volta: conectar, abrir e fechar o jogo, com o `tools/tablet_front.ps1` olhando a tela umas 60 vezes
  por segundo. Reprova a volta se aparecer janela que não seja a cortina, o fundo preto, o Playnite ou o jogo, da resposta
  do início da sessão até o jogo fechar; menos de 50 ms (3 quadros) vira nota. Vigia que parou ou ficou mais de 0,5 s sem
  olhar também reprova. Três voltas seguidas com falha param aquele jogo. Rode antes com `-Rounds 1`.
- **Bloco `saida` (CE2, adendo do ADR 0034):** fora da lista padrão; `-Only saida`, cerca de 4 min, sem abrir jogo: o roteiro só finge o aviso
  de "jogo iniciando", e a cortina espera uma janela que não vem. Precisa do interruptor `transitions.curtainExit` ligado (os cinco do CE vêm ligados: só uma
  chave `false` no `settings.json` os desliga, e o bloco avisa) e, no caso da loja,
  da Steam aberta em segundo plano. Confere a saída aos 15 s, o B, a cortina que volta depois da loja e a volta sozinha aos 30 s.
- **Bloco `encerrar` (CE3, adendo do ADR 0068):** fora da lista padrão; `-Only encerrar`, cerca de 8 min, sem abrir jogo nem loja: o roteiro põe um
  programa de teste dentro do grupo da transmissão, como se o Playnite o tivesse aberto (ele se fecha sozinho em 4 min). Precisa do interruptor
  `closeGame.endLeftovers` ligado. Confere "Encerrar sessão" com programa sem janela e com janela (A e B na pergunta), a saída pelo Playnite com uma
  "loja" aberta e, com jogo aberto, que nada é fechado. Em todos, a transmissão tem de acabar sozinha.
- **Bloco `preso` (CE1, adendo 14 do ADR 0016):** fora da lista padrão; `-Only preso`, cerca de 8 min, com um "jogo" de mentira que o roteiro abre como se
  fosse o Playnite. Precisa do interruptor `closeGame.endStuck` ligado. Confere a pergunta da cortina aos 15 s (A e B), o jogo sem janela encerrado aos 45 s, o mesmo
  em "Encerrar sessão" e a pergunta quando a pessoa sai pelo menu do jogo e ele fica preso.
- **Bloco `antes` (CE4, adendo 9 do ADR 0021):** fora da lista padrão; `-Only antes`, cerca de 5 min, com um programa de mentira aberto antes da transmissão. Precisa
  do interruptor `overlay.endOpenedBefore` ligado. Só confirma uma pergunta depois de ler nela o nome do programa do teste: nos seus programas, a resposta é sempre B.
- **Bloco `desktop` (CE5, ADR 0070):** fora da lista padrão; `-Only desktop`, cerca de 5 min, sem abrir jogo; `-Only desktop-JR1` (3 min) é o modo com o jogo
  aberto, e `desktop-JR2` confere que jogo de administrador não abre o modo. Precisa do interruptor `overlay.desktopMode` ligado. Confere a barra, o fundo e o mouse na
  ida e na volta, o cartão clicado pelo tablet (toque, e controle no modo mouse do Moonlight), o Gerenciador de Tarefas e as saídas sozinhas (jogo, pausa e fim).
- **Bloco `copia` (ADR 0017, seção 9):** fora da lista padrão; `-Only copia-JR2`, cerca de 4 min, com o jogo de administrador. Só vale na **primeira
  transmissão do dia**, com o Playnite fechado e a cópia de segurança automática dele ligada: ele faz a cópia, abre outro dele mesmo e sai. Confere que o
  overlay congela, solta e fecha o jogo aberto pelo segundo Playnite. Sem cópia a fazer, reprova sem abrir nada. Do Playnite, só lê.
- **Só abre o jogo certo (D-E2E-JOGO-ERRADO):** o `jr-map.json` guarda a posição e o `id` de cada jogo no Playnite. Três travas:
  - **Caso 00, sempre o primeiro:** acha na lista todos os jogos da rodada, sem abrir nenhum. Faltou um, o teste acaba ali. Só o bloco `copia` vem
    antes, porque o caso 00 gastaria a primeira transmissão do dia; as outras duas travas valem nele.
    `-Only jogos` roda só o caso 00 (cerca de 4 min).
  - **Antes do A:** o jogo selecionado tem de ser aquele `id`, pela hora que o Playnite escreveu no log; o roteiro sai dele, volta e
    confere de novo. Se a lista mudou, procura até 10 posições adiante; sem achar, não abre nada.
  - **Depois do A, e no fim de todo caso:** se o Playnite iniciou outro jogo, o teste inteiro para.
  - **Lista em fileira (D-E2E-VISTA-GRADE):** o B na lista troca a fileira do Playnite pela grade, onde "direita" não passa do
    fim da linha. O roteiro põe em fileira no começo de cada transmissão e devolve a vista que a pessoa usa.
- **Resoluções e quadros (D-E2E-RESOLUCOES, pedido do João, 2026-12-22):** nos casos 06, 07 e 08 o roteiro escolhe cada valor da
  aba Ajustar pelo lugar dele na lista: 1280x720, 1600x900, 1920x1080, 2560x1440, 3840x2160 e a do próprio tablet; 30, 60, 90 e
  120 quadros. A do tablet (2000x1200) a tela do PC não aceita: o app tem de avisar, devolver a tela e manter o resto. Aviso em
  qualquer outra troca reprova. O jogo fica pausado com o overlay aberto: ele só vê a resolução do perfil, ao voltar.
- **Caso que espera silêncio** (nada abre, ninguém ouve) só entra com a contraprova no tablet: com o defeito provocado, ele tem de
  reprovar. Em 2026-12-23 um caso assim passou na rodada e não pegava nada (D-E2E-ACORDAR-PLAYNITE).
- **Pacote da execução (EV1, EV2, EV6):** `%TEMP%\sunshinehelper-tablet\e2e-<data>-<hora>`. Comece pelo `summary.md` (até
  3 KB): contagem, métricas e o que é falha nova, persistente ou consertada contra a execução anterior deste PC. As
  métricas (também em `results.json`, campo `metrics`) saem dos `app.log` dos casos: abertura do overlay (`open-ms`; 1ª
  da sessão e seguintes; jogo comum e administrador; mediana e p95) e quadros > 100 ms por tela, com as trocas de tela e
  as trocas de resolução ou HDR à parte (linha `frames by screen` que o app escreve ao fechar o overlay). A troca de
  resolução ou HDR para todas as janelas por até ~1 s: é do Windows, não do overlay (PV3, medido em 2026-12-21). Desde o REF4 o
  `open-ms` não conta a espera pela resposta do Windows ao pedido de foco, porque a janela já está desenhada; na linha de base de
  2026-12-23 ele conta (`wait-ms` da linha `focus steps`: cerca de 50 ms em 1 de cada 3 pedidos). Para comparar as duas, desconte
  o `wait-ms` da antiga. Depois o `results.json` (casos,
  resultado, tempos, commit do roteiro, versão e commit do app, casos que não rodaram); depois `cases/<id>/` só do caso que
  falhou: `app.log`, `moonlight.log` e fotos. Caso que passou não guarda foto, salvo a que só uma pessoa pode julgar.
  Formato interno, pode mudar. O pacote fica no PC: o `app.log` pode ter nome de jogo.
