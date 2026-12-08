# 0064. Fila por bloco com autorização única de merge

- Status: aceita
- Data: 2026-12-08
- Relacionados: 0040 (lançamento), 0046 (correções), 0055 (ciclo), 0059 (cartões); E50 (agrupar tarefas da mesma área)

## Contexto

A regra "só mesclar com CI verde e `pode mesclar` explícito" e a regra de **não empilhar PRs** (a CI só roda em PR com
base `main`) exigem uma aprovação por PR. Para itens pequenos da mesma área isso gera muitas idas e vindas pelo celular.

## Decisão

- O autor aprova uma **fila de 3 a 5 itens do ROADMAP**, de preferência da mesma área (E50). O Claude faz um PR pequeno por
  item, em sequência.
- "**pode mesclar a fila**" autoriza mesclar cada PR da fila com CI verde (squash), **um de cada vez**. O PR seguinte só abre
  a partir da `main` atualizada, depois do merge do anterior. **Isto ajusta, sem revogar, a regra de não empilhar PRs.**
- A autorização **perde a validade**, e o Claude para e chama o autor, se: um item sair do escopo aprovado; a regra das 2
  falhas disparar; ou o item envolver Elevated, Trigger ou privilégio de administrador, comportamento ou interface que o
  usuário vê, dependência ou licença nova, ligar interruptor, publicar, apagar ou mudar regra ou ADR.
- Durante a fila, só chamar para decisão de produto. Decisão técnica dentro do escopo: seguir a recomendação e registrar no
  resumo. Perguntas com opções terminam com "Nenhuma: descrevo a minha necessidade" (registrar quando for escolhida).
- No fim, **um** resumo: itens mesclados (PR e uma linha), decisões técnicas, o que ficou para testar, pendências.
- "pode publicar" e "pode apagar" continuam sempre separados e explícitos.

## Alternativas consideradas

- **Um "pode mesclar" por PR (regra anterior):** seguro, mas lento no celular para itens pequenos.
- **Empilhar PRs:** a CI não roda em PR com base diferente de `main`.

## Consequências

`CLAUDE.md` (Git), `docs/regras/git-e-releases.md` e as skills `sh-sessao` e `sh-armadilhas-compilador` citam a regra.
