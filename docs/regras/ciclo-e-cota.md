# Ciclo, cota e sessões (ADRs 0049, 0054, 0055)

Abra este arquivo ao fechar um PR, ao falar de cota ou de sessão, e no fechamento do ciclo. O resumo está no `CLAUDE.md`.

## Ciclo e cota
- A cota reinicia toda sexta às 17h; chat, Desktop e Claude Code dividem a mesma cota.
- Ciclo (ADR 0055): **construção** (vários PRs por dia, conforme as janelas de 5 h liberam) → **fechamento** (notas, issue de teste e **preview publicada quando o objetivo estiver pronto**) → **teste** (o usuário usa no dia a dia).
- **O ciclo fecha por objetivo** (adendo do ADR 0055, 2026-12-08): o usuário define no começo do ciclo o que entra; pronto o objetivo, o ciclo fecha mesmo que sobre cota, e a sobra fica de folga para correções do uso no dia a dia. Se a **cota for o limite**, a reserva de fechamento é de **~8%** (fechamento a partir de ~92%, antes ~15% e ~85%). A recalibração fica sem prazo (adendo 3 do ADR 0055: a medição por PR foi encerrada).
- Você **não vê** a cota (`/usage` é do usuário). **Estudo de cota por PR encerrado** (adendo 3 do ADR 0055, 2026-12-08): não peça `/usage` no início nem no fim de cada PR e não rode `fechar_pr.py inicio`. A cota só é registrada quando o João informar: `fechar_pr.py ID feito --pr N --cota "..."` (ou `--semana S --janela J`, opcionais). A medição do `fechar_pr.py` fica como recurso opcional; o `cota.log` foi apagado em 2026-12-20 (o histórico está no git). O fechamento a partir de ~92% da semana só vale quando o João avisar que a cota está perto do limite (ou objetivo pronto, ou "fechar o ciclo"): sem PR novo; faça o fechamento (skill `sh-notas-release`); o que sobrar vira correção pequena.
- Janela de 5 h ≠ fim do ciclo: em PR com mais de uma etapa, ao fim de cada etapa: commit, push do ramo e `fechar_pr.py ID "em andamento" --obs "etapa N de M; ramo X; próximo: Y"`. Sessão nova com item "em andamento": ESTADO, `git log` do ramo e `tail -1 docs/progresso/diario.log` (única exceção à regra de não ler o diário).
- **Resumo da semana (João, 2026-12-20):** no último PR antes do fechamento (sexta, 17h), gere
  `docs/plano/briefings/resumo_semana_AAAA-MM-DD.md` (fora do git, até 1 página): PRs fechados e o item do ROADMAP de cada um;
  divisão aproximada entre produto (código do app) e processo (docs, CI, bancada); o que entrou e saiu do plano; sinais de fora
  (downloads por versão, issues e relatos de terceiros, ou "nenhum"); situação de NB1, NB4 e RV1 a RV5; mudanças vistas no
  Sunshine, Moonlight e Playnite (U1). Sem issue nem PR por causa dele: a análise é do Copilot, fora do projeto.
- Opus só para decidir; Sonnet · médio implementa. `/clear` entre tarefas, `/compact` em sessão longa, poucos MCPs ligados.
- **Sessões curtas (padrão do usuário, com o porquê):** uma sessão nova por PR e uma a cada sexta. Continuar na mesma
  conversa é permitido (mesmo PR, mesmo dia), mas conversa longa custa mais: o histórico é reenviado a cada mensagem, o
  cache esfria em cerca de uma hora e o contexto grande piora a qualidade.
  - **Quando abrir sessão nova, compactar ou continuar:** é o AVISO DE SESSÃO (seção do `CLAUDE.md`): ao fim de cada PR, ao
    começar uma tarefa e quando um gatilho dispara. Se o usuário disser que vai pausar mais de uma hora no meio de um PR,
    atualize o `ESTADO.md` e avise para usar `/compact` antes.
  - **Não usar o recurso Projetos (beta) da aba Code**, threads ou sessões em paralelo, nem agentes em nuvem para o
    trabalho do plano: gastam a cota mais rápido por desenho, rodam na nuvem por padrão e abrem PRs em paralelo, contra a
    ordem fixa do plano. Uma sessão local por vez; na nuvem, só documentação, sem compilar, a pedido do João. Subagente para tarefa muito verbosa (contexto próprio, só o resultado
    volta) continua permitido. Se o usuário pedir Projetos, explique em 2 linhas e proponha testar numa semana separada
    antes de decidir (a cota só conta se o João informar).

## Gatilhos do aviso de sessão (complemento da seção "AVISO DE SESSÃO" do `CLAUDE.md`)
- O usuário diz que vai pausar ou parar: 🗜️ se o PR está no meio; 🆕 se concluído.
- O usuário informa cerca de 92% da semana, o objetivo do ciclo está pronto, ou diz "fechar o ciclo": faça o fechamento (skill `sh-notas-release`) e depois 🆕.
- Sinais de contexto pesado → 🆕 no fim da etapa (🗜️ se estiver no meio): já houve `/compact`; mais de um PR na sessão;
  cerca de 40 trocas ou muitas saídas longas (build, testes, diffs); releitura do mesmo arquivo grande; contradição com
  decisão anterior ou repetição de erro já corrigido; `/context` acima de cerca de 150 mil tokens (valor inicial, a
  calibrar com o CQ1).
