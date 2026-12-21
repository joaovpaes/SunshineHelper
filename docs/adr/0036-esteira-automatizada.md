# 0036. Esteira automatizada: CI em dois níveis, auto-merge, Dependabot, release-please, hooks e scripts de bastão

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação (A8, A9, A10) e 0.1 · C6 (A11)
- Relacionados: 0039 (processo de código), 0040 (lançamento), 0046 (correções)

## Contexto

O autor não opera o GitHub e a cota do Claude é limitada. O que é mecânico (compilar, formatar, contar linhas,
atualizar ROADMAP e diário, mesclar) não deve gastar tokens.

## Decisão

**Princípio:** o que é mecânico fica com ferramentas determinísticas; o Claude decide e escreve código. Ações do GitHub
fixadas por SHA; `permissions` mínimo por job; gatilho `pull_request` (nunca `pull_request_target`).

- **CI em dois níveis (A8):** job `mudancas` (filtro de caminhos dentro do workflow, nunca `paths` no gatilho); job
  `rapido` (ubuntu, sempre roda: formatação, build e testes de Domain, Application e Protocol, aviso de PR grande sem
  falhar); job `windows` (`windows-2025` fixo, só quando o código muda: build completo, todos os testes, cobertura de
  80%, publish NativeAOT do Trigger e teste do binário elevado); resumo de erros em até 20 linhas; `pr-title` com
  Conventional Commits.
- **Auto-merge** com `gh pr merge --auto --squash`, só depois do "pode mesclar".
- **Claude Code local (A9):** `fechar_pr.py`, `verificar_rapido.ps1`, `conferir_ambiente.py` e hooks versionados em
  PowerShell (formatação após editar, bloqueio de push forçado e de push na `main`, verificação antes de `git push` e
  `gh pr create`, seção "Agora" no início da sessão).
- **Manutenção automática (A10):** Dependabot (patch e minor mesclam sozinhos), rótulos por área, categorias de notas,
  fluxo semanal só com resumo e artefato (PR aberto pelo `GITHUB_TOKEN` não dispara a CI), `ler_teste_semana.py`.
- **release-please (A11, 0.1 · C6):** só a estável, em rascunho; previews e candidatas pelo workflow de pré-versão.

## Adendo (2026-12-09, aceito pelo autor): sem release-please

**Problema:** o release-please marca a versão no commit do PR que ele mesmo abre, e a estável precisa sair do commit da
candidata (ADR 0040). O PR aberto pelo `GITHUB_TOKEN` também não dispara os checks obrigatórios (risco C8).

**Decisão:** o release-please sai do plano. A estável vem do fluxo `promover.yml` (adendo do ADR 0040), e a lista de
mudanças, do `tools/gerar_rascunho_notas.py` (E49). O risco C11 deixa de existir.

## Adendo (2026-12-21, aceito pelo autor): quarentena de teste instável (CI1)

**Problema:** um teste que falha às vezes, sem defeito provado, trava PRs que não têm relação com ele. O
`CI-OVERLAY-FREEZEFIRST-INSTAVEL` falhou 3 vezes na CI (PRs 454, 511 e 520) e nenhuma no PC.

**Decisão:**
- O teste recebe, no método, `[Trait("Category", "Quarantine")]` e `[Trait("Problem", "<ID>")]`. O ID precisa estar em
  aberto no `problemas.log` (substitui a "issue" do risco C4); o job `rapido` confere.
- Ele sai dos jobs `rapido` e `windows` e roda no job `quarentena`, que não é obrigatório: a falha vira aviso. O job só
  fica vermelho se o teste não chegou a rodar. Continua sem nova tentativa automática.
- Sai depois de 20 execuções verdes seguidas na `main` (`python tools/quarentena.py contar`, também no fluxo semanal):
  tira-se a marca e fecha-se o problema no mesmo PR. Uma falha zera a contagem.
- Entram agora os dois testes do `CI-OVERLAY-FREEZEFIRST-INSTAVEL`. Os testes de tela do FlaUI não têm quarentena.

**Risco:** enquanto durar, um defeito real nesses dois casos (fechar o overlay com a pausa em andamento) só gera aviso.
Os outros testes da classe e a volta depois de queda (E48e) seguem obrigatórios.

## Adendo (2026-12-21, aceito pelo autor): evidência em toda falha (CI2)

**Problema:** os projetos de teste gravavam o resultado no mesmo arquivo e só o último sobrava (execução
50880047323); `app.log` e medições não eram guardados; um teste travado só parava no limite do job, sem nome.

**Decisão:**
- Falhou, a CI guarda por 7 dias o artefato `evidencias` (no job `rapido`, `evidencias-rapido`): um TRX por projeto,
  foto da tela do teste de FlaUI que falhou, `ui-diff`, `app.log`, `perf-smoke.json` e `ui-test.json`.
- Teste calado por 5 min (3 no FlaUI) é encerrado; o nome dele, ou o do que derrubou o processo, abre o resumo de erros.
- **Sem cópia da memória** (`--blame-crash` fica fora): é pesada, e artefato de repositório público é público.
- `dotnet test` roda pelo `scripts/ci-test.sh`: o processo preso sobrevive e seguraria um `| tee` até o limite do job.

## Riscos aceitos

| # | Risco | Como o plano evita |
|---|---|---|
| C1 | Check obrigatório que não roda trava o PR | Filtro no `mudancas`, nunca `paths` no gatilho |
| C2 | Imagem do runner muda sozinha | `windows-2025` fixo; SDK pelo `global.json` |
| C3 | Verde no Linux, vermelho no Windows | `windows` roda tudo quando o código muda |
| C4 | Teste instável | Sem nova tentativa automática; quarentena com problema em aberto (adendo CI1) |
| C5 | GitHub Actions fora do ar | O dono é exceção do ruleset só em emergência; registro no diário |
| C6 | Ação de terceiros comprometida | SHA fixo, permissões mínimas, poucas ações |
| C7 | Atualização automática quebra comportamento | Só patch e minor; teste da semana; reverter e travar |
| C8 | PR do `GITHUB_TOKEN` não dispara a CI | Fluxos automáticos não abrem PR |
| C9 | FlaUI instável no runner | Poucos fluxos; runner próprio só fora de PR |
| C10 | Repositório privado | Mantê-lo público |
| C11 | Pré-versões no release-please | A11 só a partir do 0.1.0 |

## Alternativas consideradas

Fora do escopo: revisão automática por IA em todo PR (gasta a mesma assinatura; só por menção), Renovate, merge queue
e mutation testing a cada PR.

## Consequências

- `rapido`, `windows` e `pr-title` são obrigatórios no ruleset da `main`.
- A tabela "Scripts por PR" do `CLAUDE.md` diz desde quando cada script existe.
