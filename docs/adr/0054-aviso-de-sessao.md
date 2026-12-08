# 0054. Aviso de sessão: o Claude diz quando abrir sessão nova, compactar ou continuar, por eventos

- Status: aceita (decisão do autor, 2026-12-03)
- Data: 2026-12-03
- Marco: adaptação
- Relacionados: 0032 (memória em camadas), 0055 (ciclo e cota), 0059 (cartão de pedido)

## Contexto

Sessões longas gastam mais cota por mensagem e acumulam contradições. O Claude não abre nem fecha sessões e não vê o
medidor de contexto nem o relógio; o autor não sabe quando trocar.

## Decisão

- O `CLAUDE.md` ganha a seção "AVISO DE SESSÃO", com três blocos no estilo do aviso de modelo: **ABRIR SESSÃO NOVA**,
  **COMPACTAR ANTES DE PAUSAR** e **CONTINUAR NESTA SESSÃO**.
- **Quando:** sempre ao fim de cada PR e ao começar uma tarefa nova numa sessão que já teve outra; por gatilho (pausa,
  cota a 85%, sinais de contexto pesado); e quando o autor perguntar.
- **O bloco de sessão nova traz tudo pronto:** o motivo, o que já está salvo, como abrir (no VS Code, nova sessão ou
  `/clear`; na aba Code, `</> › Criar`, mesma pasta), o **modelo sugerido** e a **primeira mensagem para colar** (na
  adaptação: `Sessão do PR <ID>. Leia docs/ESTADO.md e docs/plano/briefings/PR_<ID>.md e siga o briefing à risca.`;
  depois: `continue a partir do ESTADO.md; próximo: <ID>`).
- **Antes de pedir sessão nova** o Claude deixa tudo salvo: `fechar_pr.py`, `ESTADO.md` (até cerca de 3 KB), passagem
  de bastão no PR, ramo enviado e `git status` limpo.
- **Recusa:** "continue aqui" é aceito, com uma frase de aviso de custo e o registro "sessão mantida a pedido".
- **Valor inicial do `/context`:** cerca de 150 mil tokens, **a calibrar** com o CQ1 (ccusage). Não é um número oficial.

## Alternativas consideradas

- **Script que mede o contexto ou abre sessão sozinho:** fora do escopo.
- **Sessão única por dia:** gasta mais cota por mensagem no fim do dia.

## Consequências

- O manual (partes 6.3, 7.1, 16.8 e 9) mostra o aviso e o que responder; a skill `sh-sessao` o descreve.
- **Revisão:** só com novo ADR e decisão do autor, depois de medir o consumo por PR com e sem o aviso (CQ1).

## Adendo (2026-12-08, decisão do autor): gatilho de fechamento por objetivo

O gatilho "cota a 85%" passa a ser "objetivo do ciclo pronto ou cota a ~92%" (quando a cota for o limite; reserva de ~8%, provisória), conforme o adendo do ADR 0055. O resto do ADR fica como está.
