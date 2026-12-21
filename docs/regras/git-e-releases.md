# Git, correções no meio do ciclo e ideias (ADRs 0040, 0046, 0056)

Abra este arquivo ao criar ramo, commit, PR, mesclar, publicar versão, abrir correção bloqueante ou registrar ideia. Texto movido do `CLAUDE.md` sem mudar o sentido; o resumo está lá.

## Git (o usuário não sabe git: o Claude faz tudo e explica em português simples)
- Nunca push em `main` nem force-push. Ramo `tipo/id-descricao` (ex.: `feat/q2-freeze-before-show`), PR pequeno, squash.
- Commits e título do PR em inglês (Conventional Commits); corpo em português: O que mudou / Por quê / Como testar /
  Riscos / O que o usuário precisa fazer / Passagem de bastão. Citar ID do plano, ADR e pilares tocados.
- Só mesclar com CI verde **e** "pode mesclar" explícito. Não empilhar PRs; atualizar o ramo após outro merge.
- **Fila por bloco com "pode mesclar a fila" (ADR 0064):** o João aprova 3 a 5 itens do ROADMAP, de preferência da mesma área (E50); um PR pequeno por item, em sequência. A frase autoriza mesclar cada PR da fila com CI verde (squash), um por vez; o PR seguinte só abre a partir da `main` atualizada, depois do merge do anterior (continua proibido empilhar). **Perde a validade, e o Claude para e chama o João**, se: um item sair do escopo aprovado; a regra das 2 falhas disparar; ou o item envolver Elevated, Trigger ou privilégio de administrador, comportamento ou interface que o usuário vê, dependência ou licença nova, ligar interruptor, publicar, apagar ou mudar regra ou ADR. Durante a fila, chamar só para decisão de produto; decisão técnica dentro do escopo segue a recomendação e vai no resumo final (UM resumo: itens mesclados, decisões, o que testar, pendências). Perguntas com opções terminam com "Nenhuma: descrevo a minha necessidade". "pode publicar" e "pode apagar" continuam sempre separados e explícitos.
- **Mudança de processo vai dentro de PR de trabalho:** ajuste pequeno de regra, skill ou documentação não vira branch, PR e CI próprios. Anote em "Ajustes de processo pendentes" do `docs/ESTADO.md` (máx. 5 linhas) e leve no próximo PR de trabalho. PR só de documentação apenas para limpezas grandes, e só se o João pedir.
- Local primeiro, CI confirma: em sessão local (PC com SDK .NET 10), o hook roda `tools/verificar_rapido.ps1` antes de
  `git push`/`gh pr create` e bloqueia com os erros resumidos. Em sessão na nuvem (sem compilar), reler o código contra
  a skill `sh-armadilhas-compilador` antes do push e deixar o CI compilar.
- CI com erro: ler só o resumo do job (até 20 linhas), nunca o log inteiro. Saídas sempre curtas (`-v q`, erros apenas).
- Depois do "pode mesclar": `gh pr merge --auto --squash` e **continuar acompanhando** (Monitor em `gh pr view`/`gh pr checks`) até o estado ser MERGED; conflito ou check vermelho: resolver e acompanhar de novo. Só então dizer "mesclado".
- Dependências são do Dependabot (patch e minor mesclam sozinhos); só tratar major quando o usuário pedir.
- Versões (ADR 0040, skill `sh-notas-release`): testar antes de promover. Preview no **fechamento do ciclo**, só depois de
  `python tools/checar_publicacao.py <etiqueta>` e do "pode publicar"; candidata (rc) no fim do marco e estável do mesmo
  commit, só com "pode promover". Número nunca reaproveitado. Notas em `docs/releases/<etiqueta>.md` no formato do
  `_modelo.md` (**inglês primeiro, depois português**), com Requirements, Known limits, Devices tested e Games tested (modelo na skill).
  Depois de funcionalidade grande, conferir README e guia contra o código (PR de docs pequeno).
- Ações do GitHub fixadas por SHA; `permissions:` mínimo por job.

## Conferir antes de configurar
- Antes de criar ou ajustar qualquer coisa (configuração do GitHub, rótulos, modelos de issue, rulesets, hooks,
  `.claude/settings.json`, ambiente do PC), leia o estado atual com comandos só de leitura e mexa **só no que falta ou está
  diferente**. O que já estava certo vira uma linha "já estava pronto" no PR; nunca recriar nem duplicar. Os passos de
  configuração precisam ser idempotentes.


## Correções no meio do ciclo (ADR 0046)
- **Bloqueante:**
  1. guarde o PR atual como rascunho;
  2. abra uma correção pequena a partir da `main` (ID F-N), com teste que reproduz o problema;
  3. depois de mesclar, retome o PR guardado.
- **Importante:** primeira tarefa do próximo ciclo. **Menor:** fila.
- A correção sai do orçamento de construção (75%), sem reserva à parte (ADR 0055); bloqueante primeiro. Bloqueante achado na fase de teste é a primeira tarefa do próximo ciclo.
- No máximo 1 PR do plano e 1 de correção abertos ao mesmo tempo.


## Ideias (ADR 0056)
- Ideia nova, do usuário ou sua: registre na hora (`python tools/fechar_pr.py ideia "resumo" --origem usuario|claude|teste --marco X`) e siga a tarefa; não implemente e não deixe só em "Sugestões". Se contrariar um ADR ou pilar, cite qual no resumo.
- Triagem na abertura de cada ciclo: `fechar_pr.py ideias` e `gh issue list --label ideia --state open`; uma por vez, pergunte o destino (aceita → novo E ou M no ROADMAP com marco, via `ideia-status`; depois; descartada; fora-do-escopo). Nada é implementado sem a decisão do usuário.
- Defeito não é ideia: vai para `problema` (gravidade).
- Ideia implantada sai do `ideias.log` para `docs/historico/ideias-feitas.log` (adendo do ADR 0056).

