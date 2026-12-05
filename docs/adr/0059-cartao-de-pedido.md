# 0059. Cartão de pedido: um por mensagem, no fim, quatro tipos com resposta fixa; palavras exatas para mesclar, publicar e apagar; "Aguardando o João"

- Status: aceita (decisão do autor, 2026-12-04)
- Data: 2026-12-04
- Marco: adaptação
- Relacionados: 0054 (aviso de sessão), 0040 (pode publicar, pode promover)

## Contexto

O autor não é programador nem opera o GitHub. Pedidos espalhados no meio de respostas longas eram perdidos ou
respondidos de forma ambígua ("ok" aprovava mais do que devia).

## Decisão

- **Decisão 1 · um cartão por mensagem, no fim.** Antes dele, no máximo cinco linhas: **feito** e **falta**. Depois
  dele, nada. Com mais de um assunto, o mais bloqueante vai no cartão; os outros vão para **Aguardando o João** no
  `ESTADO.md` (no máximo cinco linhas: ID · o quê · tipo · bloqueia?).
- **Decisão 2 · quatro tipos, cada um com a sua resposta:**

| Tipo | Quando | O autor responde |
|---|---|---|
| **AÇÃO** | Algo a fazer no PC, no GitHub ou no VS Code | `feito` ou `erro: <o texto que apareceu>` (nunca print) |
| **DECISÃO** | Há duas saídas e o autor escolhe | `A`, `B` ou `pode seguir` (= a recomendação do Claude, sempre marcada); `explique` pede a mesma coisa mais simples |
| **DADO** | Falta um número ou uma informação | No formato mostrado, por exemplo `semana 62%, janela 40%`; sem saber: `não sei` (o campo fica "a confirmar") |
| **TESTE** | Jogar ou testar | `AP3 ok; AP5 falhou no passo 2` (ou `testei: 7 ok, 1 falha`, com checklist) |

- **Decisão 3 · a forma do cartão:** tipo e se **bloqueia**; o que o Claude precisa em uma frase; **onde** (PC, GitHub,
  VS Code ou aparelho); até três passos, cada um com "deu certo se…"; e a resposta esperada.
- **Decisão 4 · palavras exatas para o que não tem volta.** "ok" e "pode seguir" aprovam **só** o que está no cartão.
  Mesclar, publicar e apagar exigem **pode mesclar**, **pode publicar** e **pode apagar**.
- **Decisão 5 · sem resposta, sem insistência.** O Claude não repete o pedido: segue o que não depende do autor e deixa
  o pedido em "Aguardando o João"; na abertura de cada sessão nova, mostra essa lista em até cinco linhas.
- **Decisão 6 · pedido grande vira checklist.** Mais de três passos viram um arquivo ou uma issue; o cartão só aponta e
  pede `testei: N ok, M falhas`.
- **Decisão 7 · permissões do Claude Code.** Antes de uma sequência de pedidos de permissão, o Claude diz em uma linha
  o que vai pedir e se é seguro permitir. Pedido de permissão não é cartão.
- **Decisão 8 · linguagem.** Frases curtas; um termo técnico por vez, com uma comparação do dia a dia na primeira vez;
  nomes exatos de botões, menus e pastas; nunca "talvez você possa": "faça isto". Nunca pedir print nem comando de git.

## Alternativas consideradas

- **Script que gera os cartões:** fora do escopo.
- **Pedidos livres no texto:** era o que causava perdas e aprovações ambíguas.

## Consequências

- O `CLAUDE.md` tem a seção "Como falar com o usuário"; os avisos de modelo e de sessão só ganham a linha **Onde**.
- **Revisão:** só com novo ADR e depois de duas semanas de uso, com a pergunta "algum cartão foi difícil de entender?".
