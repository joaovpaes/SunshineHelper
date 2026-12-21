---
name: sh-novo-adr
description: Como criar ou alterar um ADR (registro de decisão de arquitetura) do SunshineHelper. Use ao registrar uma decisão nova, escrever um adendo, substituir uma decisão antiga ou atualizar o índice docs/adr/README.md.
---

# ADR · SunshineHelper

Um ADR é a "ata" de uma decisão: o que foi decidido, por quê e o que foi descartado. Escrever ADR é decidir: **Opus ·
esforço médio**.

## Quando criar
- Muda contrato público, formato de arquivo, comportamento de sessão, privilégio ou segurança.
- Abre exceção a um pilar do `CLAUDE.md` ou a uma dependência.
- Escolhe entre caminhos que alguém vai querer reabrir depois.

Ajuste pequeno dentro de uma decisão já tomada vira **adendo**, não ADR novo.

## Passos
1. Consultar `docs/adr/README.md` para não repetir nem contrariar uma decisão sem dizer.
2. Copiar `docs/adr/0000-template.md` para `docs/adr/NNNN-titulo-curto-em-portugues.md` (quatro dígitos, minúsculas,
   hífens, sem acento).
3. Número: **0024 a 0060 estão reservados pelo plano da adaptação** (escritos no PR A6); use o número que o plano dá ao
   assunto. Decisão fora do plano: o próximo livre depois dos reservados. Nunca reaproveitar número.
4. Preencher: Status, Data (AAAA-MM-DD), Contexto, Decisão, Alternativas consideradas, Consequências. Em português.
5. Status: `proposta` até o usuário aceitar; `aceita`; `substituída por NNNN`. Nunca marcar `aceita` sem o usuário.
6. Acrescentar a linha na tabela de `docs/adr/README.md` (ADR · Decisão · Status · Data).
7. Se a decisão muda um pilar ou uma regra de tema, atualizar o `CLAUDE.md`, `.claude/rules/` ou `docs/regras/` no mesmo PR.

## Substituir
O ADR antigo recebe `substituída por NNNN` no Status (ou "…; <parte> substituída por NNNN"); o novo diz o que substitui.
O texto antigo não é apagado nem reescrito.

## Adendo
- Seção nova no próprio ADR, antes de "Riscos aceitos" ou "Alternativas": título com "Adendo (AAAA-MM-DD, aceito pelo
  autor): assunto" (exemplos: ADR 0017, seção 7; ADR 0022, seção 5).
- Traz: problema (com a evidência do log ou do teste), decisão, riscos e os PRs.
- Atualizar a linha do índice se o status ou o resumo mudar.

## Privacidade
Sem IP, MAC, `rikey`, `uniqueid` nem nome de usuário do Windows nos exemplos e trechos de log.
