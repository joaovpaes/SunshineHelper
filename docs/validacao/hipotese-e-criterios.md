# Hipótese e critérios de validação

Objetivo: validar com testadores a premissa do ADR 0065 (objetivo 2), **antes** de investir mais nela. Este arquivo é
definido **antes da pesquisa**; os números de corte são do João.

## Hipótese (uma frase)

Quem transmite com Moonlight usa soluções improvisadas para controlar o PC pelo controle, e elas deixam o PC
desconfigurado (resolução, HDR, monitor, áudio), obrigando a ir até a máquina.

## Perguntas de entrevista

Sempre sobre o que a pessoa **já fez**, nunca "você usaria?".

1. Como você transmite hoje (Sunshine, Moonlight, aparelho, rede)?
2. Quando o jogo trava ou você quer sair dele, o que você faz sem levantar do sofá?
3. **Depois de transmitir, você já teve que ir ao PC para arrumar algo?** O quê? Quantas vezes no último mês?
4. Já ficou com resolução, HDR, monitor ou áudio errados no PC depois da sessão? Como arrumou?
5. Que atalhos, scripts, programas de acesso remoto ou outros apps você usa para controlar o PC durante a transmissão?
6. **Onde o PC fica em relação a onde você joga? O monitor ligado incomoda?**
7. Já tentou monitor virtual, plugue falso ou outro jeito de não ter a tela ligada? O que aconteceu?
8. O que você já tentou e abandonou?

## Tabela de decisão

Definida **antes** da pesquisa. Números de corte: **a definir pelo João**.

| Resultado | Critério (corte) | O que fazer |
|---|---|---|
| **Validado** | a definir pelo João | Manter o objetivo 2 como diferencial; priorizar os três problemas do overlay; usar os relatos no README e nas notas de versão |
| **Nicho** | a definir pelo João | Manter o recurso, sem prometer para todos; mostrar como opcional; manter o objetivo 1 como prioridade |
| **Não validado** | a definir pelo João | Rever o escopo (ADR 0065): o objetivo 1 e a experiência com monitor físico passam a ser o centro; registrar adendo datado com os relatos |

## Como registrar

Cada relato vira uma issue ou discussão (modelos em `modelos-de-issue.md`); a revisão do escopo cita os relatos que a
motivaram. Roteiro para testadores de fora: `roteiro-de-teste-em-ingles.md`.
