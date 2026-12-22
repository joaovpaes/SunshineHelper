# 0057. Cobertura de teste: launchers testados (Steam, app Xbox) e previstos por modelo; anticheat e multiplayer online adiados

- Status: aceita (decisão do autor, 2026-12-03)
- Data: 2026-12-03
- Marco: adaptação e 0.2 (S3, E24)
- Relacionados: 0025 (escopo Playnite), 0034 (transições), 0029 (nunca congelar anticheat), 0037 (jogos de referência)

## Contexto

O autor só consegue testar com os jogos que tem; o produto é para o público amplo.

## Decisão

- **Decisão 1 · launchers testados:** Steam e app Xbox (categoria "loja da Microsoft", Xbox Play Anywhere). **Previstos,
  não testados:** GOG Galaxy, EA app, Ubisoft Connect, Epic Games Launcher e Battle.net.
- **Decisão 2 · abertura silenciosa:** ligada por padrão **só no Steam** (único com parâmetro testado). Os previstos
  ficam **desligados**, com a etiqueta "previsto, não testado" (tela Geral › Launchers); o usuário pode ligar por conta
  própria. O app Xbox não tem parâmetro: só a cortina. A cortina cobre todos.
- **Decisão 3 · modelo de previsão (seção 34.3 do plano):** uma ficha por launcher, uma regra de classe e uma validação
  por dados reais (linha `launcher:` do log). O resultado é **previsão**: nunca é descrito como "suportado" nem como
  "testado".
- **Decisão 4 · anticheat e multiplayer online:** **adiados**; sem jogo de referência, sem teste e sem declaração de
  suporte. O app **mantém** a proteção que já existe ("nunca congelar processo de anticheat conhecido", aviso "jogo não
  pausado"). **Retomada (confirmada pelo autor em 2026-12-03): reavaliar no marco 1.0 (Pública)**, ou antes se um
  usuário pedir. Até lá, nada muda.

## Adendo (2026-12-22, pedido pelo autor): mais seis lojas previstas (E24d)

- **Pedido:** o autor pediu Riot, CD Projekt RED e Rockstar na tela Geral › Launchers e deixou acrescentar outras famosas.
- **Decisão 5 · lista:** entram como **previstos, não testados** o Riot Client, o REDlauncher (CD Projekt RED), o Rockstar
  Games Launcher, o Amazon Games, o app do itch.io e o HoYoPlay. Fichas e fontes em `docs/matriz-launchers.md`. Nada muda
  nos padrões: só o Steam abre em silêncio de fábrica, e nenhum previsto é descrito como "suportado".
- **Decisão 6 · itch.io:** é o único novo com parâmetro, e o único previsto com fonte **oficial** para abrir (`--hidden`) e
  para sair (`--shutdown`). Se a pessoa ligar, o app abre e, 5 min depois do fim, pede a saída, como no Steam. Com um jogo
  aberto, é o próprio itch que pergunta à pessoa antes de fechar.
- **Decisão 7 · loja que espera o "Jogar":** o Riot Client (FAQ oficial, 2026) e o REDlauncher só começam o jogo depois de
  um clique na janela deles. Minimizar deixaria a pessoa 20 s sem saber o que falta. Ao **abrir um jogo**, a cortina faz a
  pergunta **A/B** na hora, com a frase "aperte Jogar na janela que vai aparecer", e não minimiza. Com **B**, ou fora da
  abertura de um jogo, vale a regra das outras lojas.
- **Decisão 8 · nome que jogos também usam:** o programa da Rockstar se chama `Launcher.exe`. Um nome desses só conta como
  loja se o programa roda da pasta que a própria loja gravou no registro (só leitura). Sem a pasta, ou com o programa como
  administrador, ele não é tratado como loja: melhor deixar uma loja à mostra do que minimizar um jogo.
- **Ficaram de fora:** Wargaming Game Center (já fica na bandeja por conta própria), Humble App e launchers de um jogo só
  (Minecraft, Paradox). Entram pelo mesmo modelo, se alguém pedir.
- **Riscos:** nomes de processo de quem o autor não tem (Riot, Amazon, itch.io, HoYoPlay) vêm de fontes públicas; se um
  estiver errado, a loja fica como hoje, sem ser reconhecida. O Vanguard, anticheat da Riot, não é tocado (decisão 4).

## Alternativas consideradas

- **Declarar suporte a todos os launchers:** sem teste, seria promessa falsa.
- **Teste automatizado de launcher que o autor não tem:** fora do escopo.

## Consequências

- Critério de saída do 0.2 só com os 4 jogos de referência; riscos D8 e D10 reescritos.
- As notas de versão dizem quais launchers foram testados e quais são previstos e que jogos online com anticheat não
  foram testados; o README diz o mesmo em uma frase.
- **Fora do escopo:** perfil por launcher para o usuário configurar.
- **Revisão:** novo ADR, com decisão do autor ou com dado real que refute uma previsão.
