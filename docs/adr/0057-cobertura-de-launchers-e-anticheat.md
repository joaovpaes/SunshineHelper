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

## Alternativas consideradas

- **Declarar suporte a todos os launchers:** sem teste, seria promessa falsa.
- **Teste automatizado de launcher que o autor não tem:** fora do escopo.

## Consequências

- Critério de saída do 0.2 só com os 4 jogos de referência; riscos D8 e D10 reescritos.
- As notas de versão dizem quais launchers foram testados e quais são previstos e que jogos online com anticheat não
  foram testados; o README diz o mesmo em uma frase.
- **Fora do escopo:** perfil por launcher para o usuário configurar.
- **Revisão:** novo ADR, com decisão do autor ou com dado real que refute uma previsão.
