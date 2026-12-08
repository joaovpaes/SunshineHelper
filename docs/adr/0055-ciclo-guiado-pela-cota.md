# 0055. Ciclo guiado pela cota (construção, fechamento, teste), janela de 5 horas e limite de falhas flexível

- Status: aceita (decisão do autor, 2026-12-03; valores a calibrar com o CQ1)
- Data: 2026-12-03
- Marco: adaptação
- Relacionados: 0040 (lançamento), 0046 (correções), 0054 (aviso de sessão), 0056 (ideias)

## Contexto

O trabalho do Claude é limitado pela cota semanal (reinicia toda sexta às 17h) e pela janela de 5 horas. O ciclo
anterior era por calendário e deixava a preview para depois de a cota acabar.

## Decisão

**O ciclo é a semana da cota (de uma sexta 17h à seguinte):**

| Fase | Começa quando | O que acontece | Quem gasta cota |
|---|---|---|---|
| Abertura (cerca de 10%) | Sexta 17h, a cota reinicia | Ler o `ESTADO.md` e o resultado do teste; triagem de ideias; escolher as issues do ciclo | Claude |
| Construção (cerca de 75%) | Logo depois | Vários PRs por dia, uma sessão por PR; correções (ADR 0046) e ideias aceitas entram aqui | Claude |
| Fechamento (cerca de 15%) | O autor informa cerca de 85% da semana ou diz "fechar o ciclo" | Terminar o PR em andamento; notas; issue de teste; `checar_publicacao.py`; "pode publicar"; `ESTADO.md`; publicar antes de a cota acabar. O que sobrar vira correção pequena, nunca PR novo do plano | Claude |
| Teste | A cota semanal acabou | O autor usa a preview, roda as baterias, marca problemas e abre issues pelo celular | Ninguém |

- **Sem reserva parada:** os 15% finais são o orçamento do fechamento; a correção sai dos 75% de construção, bloqueante
  primeiro (a regra antiga de "cerca de 20%" somava mais de 100%).
- **O Claude não vê a cota:** no fim de cada PR pede "digite /usage e me diga a % da semana e a da janela de 5 horas" e
  grava com `fechar_pr.py --cota`; sem valor novo, usa o último do `ESTADO.md` e pergunta antes de PR grande.
- **Se a cota acabar antes de publicar:** o fechamento vira a primeira tarefa da sexta 17h; ou, com notas e issue já na
  `main`, o autor roda o workflow manual (Actions › Preview release › Run workflow › campo "Tag of the preview").
- **Janela de 5 horas não é o fim do ciclo:** em PR com mais de uma etapa, ao fim de cada etapa: commit, push e
  `fechar_pr.py ID "em andamento" --obs "etapa N de M; ramo X; próximo: Y"`; na sessão nova, ler o `ESTADO.md`, o
  `git log` do ramo e só a última linha do `diario.log`.
- **Teste de hora (CQ2):** nos dias úteis das 13h às 19h (Brasília), preferir tarefas leves; manter só se o ccusage
  mostrar ganho.
- **Bloqueante achado na fase de teste:** primeira tarefa do próximo ciclo; enquanto isso, interruptor desligado ou
  preview anterior.

**Limite de falhas (substitui a regra "Diagnóstico antes de correção" anterior):**
- **Padrão:** depois de **2 falhas** no mesmo problema, parar, dizer em uma frase o que tentou e recomendar o diagnóstico
  externo (o Microsoft 365 Copilot do autor). O aviso de troca de modelo continua.
- **Exceção, só a pedido do autor** ("continue tentando"): seguir sem pedir de novo; cada tentativa muda de abordagem,
  vira uma linha (`fechar_pr.py problema ...`) e, a cada 2 tentativas, uma linha de situação. Vale só para aquele
  problema. Parar se resolver, se o autor mandar, se o fechamento começar ou se a janela acabar.

## Alternativas consideradas

- **Ciclo por calendário fixo:** a preview saía depois de a cota acabar.
- **Reserva de cota para correções:** fica parada e soma mais de 100%.

## Consequências

`docs/regras/ciclo-e-cota.md` traz o detalhe; o `CLAUDE.md` resume em "Cota".

## Adendo (2026-12-08, decisão do autor): o ciclo fecha por objetivo

**Decisão (substitui o gatilho de fechamento "últimos ~15%" e o "~85%"; o resto fica):**
- No começo do ciclo o autor define o que entra. Quando o objetivo estiver pronto, o ciclo **fecha mesmo que sobre cota**
  (notas, issue de teste e preview). A cota que sobra fica de folga para correções vindas do uso no dia a dia.
- Quando a **cota for o limite** (o objetivo não cabe), a reserva de fechamento cai de ~15% para **~8%**: fechamento a
  partir de cerca de **92%** da semana.
- O valor de ~8% é provisório: será **recalibrado com a medição real do próximo fechamento** (cota antes e depois,
  gravada com `fechar_pr.py --cota`). Ponto de partida medido: TA7 (#332) fechou com semana 60% e janela 1% (2026-12-08).
- Registrados no ROADMAP como "a fazer", sem implementar: **E49** (script que gera o rascunho das notas de versão a
  partir do `docs/progresso/diario.log`) e **E50** (agrupar tarefas pequenas da mesma área num único PR).

## Adendo 2 (2026-12-08): medição de cota por PR

**Decisão:** o `diario.log` guarda só a cota "depois", em % inteiro da semana e sem modelo; não basta, porque 1 ponto da
semana equivale a ~8 pontos da janela de 5 h. Passa a valer a medição por PR:
- `docs/progresso/cota.log` (só acréscimo): data, hora, ciclo, ID, PR, **modelo** (sonnet, opus, haiku), **esforço**
  (baixo, medio, alto), **tipo** (codigo, correcao, investigacao, testes, docs, release), semana e janela **antes e
  depois**, reinício da janela, custo da janela e observação. Dado que falta é gravado como "?", nunca inventado.
- No início do PR: `fechar_pr.py inicio` (pendente em `docs/progresso/.cota-pendente.json`, fora do git). No fim:
  `fechar_pr.py ID feito --semana S --janela J`. O formato do `diario.log` não muda.
- O `relatorio_progresso.py` traz a seção "Custo por PR" (por modelo+esforço e por tipo).
- **Recalibração:** os ~8% de reserva de fechamento e a escolha entre Sonnet e Opus usam esses dados depois de 2 a 3
  semanas de medição.

## Adendo 3 (2026-12-08, decisão do autor): fim da medição por PR

**Decisão (os adendos anteriores ficam como estão):**
- O estudo de cota por PR foi encerrado: o objetivo (aprender a escolher modelo e esforço) foi atingido. O Claude **não pede mais `/usage`** no início nem no fim de cada PR e não roda `fechar_pr.py inicio`.
- A cota só é registrada quando o autor informar (`--cota`, ou `--semana/--janela`, opcionais).
- O **adendo 2 vira recurso opcional**: `fechar_pr.py` e `docs/progresso/cota.log` continuam no repositório; o `cota.log` fica como registro histórico (a linha do #336).
- O ciclo continua fechando por objetivo. O fechamento a partir de ~92% só vale quando o autor avisar que a cota está perto do limite.
- A **recalibração dos ~8%** fica sem prazo.
