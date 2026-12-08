# Ciclo, cota e sessões (ADRs 0049, 0054, 0055)

Abra este arquivo ao fechar um PR, ao falar de cota ou de sessão, e no fechamento do ciclo. O resumo está no `CLAUDE.md`.

## Ciclo e cota
- A cota reinicia toda sexta às 17h; chat, Desktop e Claude Code dividem a mesma cota.
- Ciclo (ADR 0055): **construção** (vários PRs por dia, conforme as janelas de 5 h liberam) → **fechamento** (notas, issue de teste e **preview publicada antes de a cota acabar**) → **teste** (o usuário usa no dia a dia).
- **O ciclo fecha por objetivo** (adendo do ADR 0055, 2026-12-08): o usuário define no começo do ciclo o que entra; pronto o objetivo, o ciclo fecha mesmo que sobre cota, e a sobra fica de folga para correções do uso no dia a dia. Se a **cota for o limite**, a reserva de fechamento é de **~8%** (fechamento a partir de ~92%, antes ~15% e ~85%). O valor será recalibrado com a medição por PR do `cota.log` (adendo 2 do ADR 0055), depois de 2 a 3 semanas de dados.
- Você **não vê** a cota (`/usage` é do usuário). **No INÍCIO de cada PR** peça "digite /usage e me diga a % da semana e da janela de 5 h, e qual modelo e esforço estão selecionados" e rode `fechar_pr.py inicio ID --modelo M --esforco E --tipo T --semana S --janela J`. **No FIM**, peça o /usage de novo e feche com `fechar_pr.py ID feito --pr N --semana S --janela J` (`--reinicio sim` se a janela de 5 h reiniciou no meio; `--cota` antigo ainda é aceito). A linha completa vai para `docs/progresso/cota.log` (modelo, esforço, tipo, semana e janela antes e depois, custo da janela; só acréscimo); a medição pendente fica em `docs/progresso/.cota-pendente.json` (fora do git). A janela é a medida precisa (1 ponto da semana ~ 8 da janela). Com ~92% da semana (ou objetivo pronto, ou "fechar o ciclo"): sem PR novo; faça o fechamento (skill `sh-notas-release`); o que sobrar vira correção pequena.
- Janela de 5 h ≠ fim do ciclo: em PR com mais de uma etapa, ao fim de cada etapa: commit, push do ramo e `fechar_pr.py ID "em andamento" --obs "etapa N de M; ramo X; próximo: Y"`. Sessão nova com item "em andamento": ESTADO, `git log` do ramo e `tail -1 docs/progresso/diario.log` (única exceção à regra de não ler o diário).
- Opus só para decidir; Sonnet · médio implementa. `/clear` entre tarefas, `/compact` em sessão longa, poucos MCPs ligados.
- **Sessões curtas (padrão do usuário, com o porquê):** uma sessão nova por PR e uma a cada sexta. Continuar na mesma
  conversa é permitido (mesmo PR, mesmo dia), mas conversa longa custa mais: o histórico é reenviado a cada mensagem, o
  cache esfria em cerca de uma hora e o contexto grande piora a qualidade.
  - **Quando abrir sessão nova, compactar ou continuar:** é o AVISO DE SESSÃO (seção do `CLAUDE.md`): ao fim de cada PR, ao
    começar uma tarefa e quando um gatilho dispara. Se o usuário disser que vai pausar mais de uma hora no meio de um PR,
    atualize o `ESTADO.md` e avise para usar `/compact` antes.
  - **Não usar o recurso Projetos (beta) da aba Code**, threads ou sessões em paralelo, nem agentes em nuvem para o
    trabalho do plano: gastam a cota mais rápido por desenho, rodam na nuvem por padrão e abrem PRs em paralelo, contra a
    ordem fixa do plano. Uma sessão local por vez. Subagente para tarefa muito verbosa (contexto próprio, só o resultado
    volta) continua permitido. Se o usuário pedir Projetos, explique em 2 linhas e proponha medir com `/usage` numa
    semana separada antes de decidir.

## Gatilhos do aviso de sessão (complemento da seção "AVISO DE SESSÃO" do `CLAUDE.md`)
- O usuário diz que vai pausar ou parar: 🗜️ se o PR está no meio; 🆕 se concluído.
- O usuário informa cerca de 92% da semana, o objetivo do ciclo está pronto, ou diz "fechar o ciclo": faça o fechamento (skill `sh-notas-release`) e depois 🆕.
- Sinais de contexto pesado → 🆕 no fim da etapa (🗜️ se estiver no meio): já houve `/compact`; mais de um PR na sessão;
  cerca de 40 trocas ou muitas saídas longas (build, testes, diffs); releitura do mesmo arquivo grande; contradição com
  decisão anterior ou repetição de erro já corrigido; `/context` acima de cerca de 150 mil tokens (valor inicial, a
  calibrar com o CQ1).
