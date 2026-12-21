---
name: sh-sessao
description: Protocolo de sessão do SunshineHelper. Use ao começar uma sessão, ao fim de cada PR, ao falar de pausa, cota ou sessão nova, ao escrever um pedido ao João (cartão de pedido, ADR 0059), o "Resumo para o João" ou a passagem de bastão no corpo do PR.
---

# Sessão · SunshineHelper

O resumo está no `CLAUDE.md` ("Sessão", "AVISO DE SESSÃO", "Como falar com o usuário"). Cota, ciclo e gatilhos do aviso:
`docs/regras/ciclo-e-cota.md`.

## Abertura
1. Aviso de modelo e esforço; aviso de sessão só se a sessão já teve outra tarefa.
2. Ler `docs/ESTADO.md` e dizer em uma frase onde parou.
3. Mostrar a lista "Aguardando o João" do `ESTADO.md` (até 5 linhas), se houver.
4. Localizar o ID no ROADMAP, consultar `docs/adr/README.md` e o MAPA; plano curto.

## Fim de cada PR
1. Corpo do PR completo (modelo abaixo).
2. `docs/ESTADO.md` atualizado (até 3,5 KB, conferido por `python tools/checar_docs.py`; excedente em `docs/historico/`) e, depois do merge, `python tools/fechar_pr.py
   mesclado N` (lê o campo `Fecha:` do PR; nenhuma linha de status à mão).
3. Ramo enviado e `git status` limpo.
4. Resposta ao João: resumo curto, **um** cartão e o aviso de sessão com a primeira mensagem pronta.
5. Cota: só quando o João informar (cartão **DADO** opcional); não pedir `/usage` por PR (adendo 3 do ADR 0055). Se informar, `fechar_pr.py ID feito --cota "..."`.

Antes de pedir 🆕, tudo salvo: itens 1 a 3 feitos e nada pendente no PC. Faltou algo: faça primeiro e diga.

## Status por script (sem ler os arquivos)
- Outro status: `python tools/fechar_pr.py ID STATUS --pr N --obs "..."` (atualiza o ROADMAP e o diário; `--cota` ou
  `--semana/--janela` só se o João informar).
- Travamento, CI falhando 2 vezes ou teste do PC falhando:
  `python tools/fechar_pr.py problema ID aberto N "resumo" --evidencia "..."`.
- Ideias: `fechar_pr.py ideia|ideias|ideia-status` (`docs/regras/git-e-releases.md`). Índices: `python tools/gerar_indices.py`.
- Relatório: fluxo semanal do GitHub ou `python tools/relatorio_progresso.py`.

## Aviso de sessão (ADR 0054)
O Claude diz **quando**; quem abre é o usuário. Nasce de eventos: PR concluído, pedido de pausa, assunto novo, sinais de
contexto pesado, pergunta do usuário. O Claude não vê o medidor de contexto nem o relógio; na dúvida, pedir `/context` (valor inicial de alerta: cerca de 150 mil tokens).

> **🆕 ABRIR SESSÃO NOVA** — Motivo: ... Tudo salvo (ESTADO.md, PR #N). **Como:** VS Code: Ctrl+Shift+P › Claude Code ›
> nova sessão (ou /clear); aba Code: </> › Criar (mesma pasta). **Modelo sugerido:** Sonnet · médio. **Primeira
> mensagem:** `Sessão do PR <ID>. Leia docs/ESTADO.md e docs/plano/briefings/PR_<ID>.md e siga o briefing à risca.`

Depois da adaptação, a primeira mensagem é `continue a partir do ESTADO.md; próximo: <ID>`.

> **🗜️ COMPACTAR ANTES DE PAUSAR** — Motivo: ... ESTADO.md atualizado. Digite /compact antes de sair.

> **✅ CONTINUAR NESTA SESSÃO** — Motivo: mesmo PR e mesmo dia.

"Continue aqui": continuar, avisar o custo em uma frase e registrar "sessão mantida a pedido" na passagem de bastão.
Nada de script que meça o contexto ou abra sessão sozinho.

## Cartão de pedido (ADR 0059)

> **📌 PEDIDO · AÇÃO** · Bloqueia: sim
> **Preciso:** (uma frase)
> **Onde:** PC · GitHub · VS Code · aparelho (AP1…)
> **Faça:** 1) … (deu certo se …) 2) … 3) …
> **Responda:** `feito` ou `erro: <o texto que apareceu>`

Os outros três tipos mudam só a primeira palavra e a última linha:

> **📌 PEDIDO · DECISÃO** · Bloqueia: sim · **Minha recomendação: A**
> **Responda:** `A`, `B` ou `pode seguir` (= A)

> **📌 PEDIDO · DADO** · Bloqueia: não
> **Responda:** `semana __%, janela __%` (ou `não sei`)

> **📌 PEDIDO · TESTE** · Bloqueia: não
> **Responda:** `AP3 ok; AP5 falhou no passo 2`

| Tipo | Quando | O João responde |
|---|---|---|
| **AÇÃO** | Preciso que ele faça algo no PC, no GitHub ou no VS Code | `feito` ou `erro: <o texto>` (nunca print) |
| **DECISÃO** | Há duas saídas | `A`, `B` ou `pode seguir` (= a recomendação, sempre marcada); `explique` pede a mesma coisa mais simples |
| **DADO** | Falta um número ou informação | No formato do cartão; sem saber: `não sei` (fica "a confirmar") |
| **TESTE** | Jogar ou testar | `AP3 ok; AP5 falhou no passo 2` ou `testei: 7 ok, 1 falha` |

Regras:
- Um cartão por mensagem, no **fim**; antes dele, no máximo 5 linhas (feito · falta); depois, nada.
- Vários assuntos: o mais bloqueante no cartão; os outros em **Aguardando o João** no `ESTADO.md` (máx. 5 linhas:
  ID · o quê · tipo · bloqueia?).
- "ok" e "pode seguir" aprovam só o que está no cartão. Mesclar, publicar e apagar exigem **pode mesclar**, **pode
  publicar** e **pode apagar** (promover versão: **pode promover**).
- Fila por bloco (ADR 0064): só chamar o João para decisão de produto ou nos casos em que a autorização perde a validade; decisão técnica dentro do escopo segue a recomendação e vai no resumo. Perguntas com opções terminam com "Nenhuma: descrevo a minha necessidade" (registrar quando ele escolher). No fim, UM resumo: itens mesclados (PR e uma linha), decisões técnicas, o que ficou para testar, pendências.
- Sem resposta: não repetir; seguir o que não depende dele.
- Mais de 3 passos: arquivo ou issue com checklist; o cartão aponta e pede `testei: N ok, M falhas`.
- Antes de uma sequência de pedidos de permissão do Claude Code: uma linha com o que vai pedir e se é seguro. Pedido de
  permissão não é cartão.
- Linguagem: frases curtas; um termo técnico por vez, com comparação do dia a dia na primeira vez; nomes exatos de
  botões, menus e pastas; "faça isto", nunca "talvez você possa"; nunca pedir print nem comando de git.

| Aviso | Quando | O João responde |
|---|---|---|
| 🔀 TROCAR AGORA | O nível do modelo muda (primeira coisa da resposta) | `troquei` |
| 🆕 ABRIR SESSÃO NOVA | Fim de cada PR e gatilhos | Abre a sessão e cola a primeira mensagem |
| 🗜️ COMPACTAR ANTES DE PAUSAR | Ele vai parar | `/compact` e para |
| ✅ CONTINUAR NESTA SESSÃO | Mesmo PR e mesmo dia | Nada |
| Cota | Só quando o João informar | Cartão **DADO** opcional: `semana 62%, janela 40%` |
| Fila por bloco | O João aprova 3 a 5 itens do ROADMAP (ADR 0064) | `pode mesclar a fila`; um PR por vez, a partir da `main` atualizada |
| Plano apresentado | Antes de mexer | Cartão **DECISÃO**: `pode seguir` |
| PR aberto | Depois do resumo | `pode mesclar` (ou `pode mesclar a fila`) |
| Fechamento do ciclo | Objetivo pronto ou cota perto de 92% | `pode publicar` |
| Teste da semana | Depois da publicação | Cartão **TESTE** |
| 2 falhas | O Claude para | Cartão **DECISÃO**: `A` (pacote de diagnóstico para a ferramenta externa) ou `B` (continue tentando) |

## Corpo do PR (em português)

```markdown
## Resumo para o João
(até 5 linhas sem jargão: o que mudou, por quê, o que testar, risco)

## O que mudou
## Por quê
## Como testar
## Riscos
## O que o usuário precisa fazer
(passo a passo com onde clicar e "deu certo se…", ou "nada")

## Conformidade
(só na adaptação: cada item da seção implementada, com feito / não se aplica (motivo) / pendente (motivo))

## Passagem de bastão
- Feito:
- Decisões:
- Pendente:
- Próximo passo:
- Arquivos tocados:
- Roteiro:
```

Preencher `**Fecha:** <IDs>` ou `**Fecha:** nada` (só IDs e vírgulas; o `fechar_pr.py mesclado` lê). Citar ID do plano, ADR e pilares tocados. Se o João recusou troca de modelo ou pediu um nível específico, registrar aqui.

## Lembretes que valem desde antes da adaptação
- O GitHub não deixa o Claude editar uma release já publicada: o texto novo vai pronto e o João edita pelo lápis.
- A revisão do README e do `docs/preview-como-usar.md` contra o código (depois de funcionalidade grande) pode ficar com
  um subagente que só lê e devolve o que está desatualizado.
- O relatório de diagnóstico é redigido, mas o João deve ler o arquivo antes de compartilhar (`docs/diagnostico.md`).
