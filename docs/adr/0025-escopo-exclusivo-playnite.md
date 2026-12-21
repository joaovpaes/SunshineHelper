# 0025. Escopo exclusivo Playnite

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1
- Relacionados: 0008 (módulo do launcher), 0022 (extensão do Playnite), 0035 (extensão em C#), pilar P7

## Contexto

O plano anterior previa vários launchers como interface de console (Playnite e outros). Manter vários dobra telas,
testes e casos de borda, e impede usar o que só o Playnite oferece (extensões, modo tela cheia, eventos de jogo).

## Decisão

- O **Playnite é o único launcher** do SunshineHelper (P7). O suporte a vários launchers como interface de console sai
  do plano.
- A **extensão do Playnite é o canal principal** de informação sobre o jogo (nome, início, fim, alvo do overlay).
- O código **pode usar recursos exclusivos do Playnite** (SDK, modo tela cheia, eventos), sem camada genérica para
  outros launchers.
- Lojas como Steam e app Xbox continuam existindo **por trás** do Playnite (ADR 0057); elas não são interface.

## Adendo (2026-12-21, revisão 40): jogos como itens no Moonlight ficam fora (MK5)

**Problema:** existem exportadores que criam um item no Moonlight para cada jogo. A pergunta volta de tempos em tempos.

**Decisão:** o app não exporta jogos para o Moonlight. A entrada continua sendo o Playnite.

**Por quê:** a lista vira só um menu de lançamento, sem interação durante a sessão, que é onde está o valor do app
(overlay, troca de jogo, volta ao Playnite). Fazer direito exigiria virar também um cliente, com compatibilidade grande
demais para o projeto.

**O que não muda:** os itens próprios do app no Sunshine (Playnite e, no 0.3, Resgate; ADR 0027). Quem já usa um
exportador pode continuar; o app não o remove nem dá suporte a ele.

**Revisão:** só se o projeto mudar de natureza.

## Alternativas consideradas

- **Vários launchers com uma camada comum:** mais código e testes para um ganho que o autor não usa.
- **Sem launcher (só apps do Sunshine):** perde a experiência de console e os eventos do jogo.

## Consequências

- O ADR 0008 continua valendo: ele fecha os processos que o usuário lista, sem assumir launcher.
- A extensão evolui para C# (ADR 0035, planejada) e passa a enviar os avisos de jogo.
- README e guias dizem que o Playnite é obrigatório (instalado pelo assistente no 0.3, ADR 0027).
