# 0053. Aparelhos de referência (AP1 a AP6) e política de clientes (esclarece o 0041)

- Status: aceita (decisão do autor, 2026-12-03)
- Data: 2026-12-03
- Marco: adaptação e 0.1
- Relacionados: 0041 (dependências), 0052 (ajuste por jogo), 0037 (testes)

## Contexto

O autor transmite para vários aparelhos, entre eles o Moonlight Xbox, que é da comunidade. O ADR 0041 pede só projetos
originais e estáveis, o que deixava dúvida sobre os clientes.

## Decisão

- **Decisão 1 · aparelhos de referência:** AP1 a AP6 formam a matriz de compatibilidade por aparelho
  (`docs/matriz-dispositivos.md`). A bateria roda **em todo ciclo no AP1 e em um aparelho rotativo**, e em todos na
  candidata.
- **Decisão 2 · política de clientes.** O SunshineHelper **não instala nem depende do cliente**. O ADR 0041 vale para o
  que o app **instala no PC**. Para clientes:

| Tipo | Exemplos | Tratamento |
|---|---|---|
| **Oficial** (moonlight-stream) | PC, Android (inclui Google TV e Fire OS), iOS e Apple TV, ChromeOS, Embedded | Suportado: problema reproduzível é tratado |
| **Da comunidade, usado pelo autor** | **Moonlight Xbox** (TheElixZammuto/moonlight-xbox, UWP, GPL-3.0, beta na Microsoft Store) | **Testado e usado** (AP1), **sem promessa de suporte**: problema que só acontece nesse cliente é registrado como **"limite do cliente"** e não é corrigido pelo projeto |
| **Fork do cliente** | Artemis e outros | Fora do escopo |

- **Decisão 3 · critério de leitura:** um problema é **do app** quando o **mesmo aparelho, no mesmo jogo e no mesmo
  lugar, fica melhor sem o SunshineHelper** (Prep Command desligado, com a mesma resolução, HDR e limite de FPS ajustados
  à mão). Se fica **igual com e sem o app**, é **limite do aparelho, do cliente, da rede ou do jogo** (ADR 0052).

## Adendo (2026-12-05, aceito pelo autor): testes rápidos no celular, demais aparelhos no teste prático

**Problema:** testar no Xbox e no notebook durante a construção do ciclo é pouco prático.

**Decisão (substitui a frequência da Decisão 1; o resto fica):**

- **Durante a construção (enquanto há cota do Claude):** os testes são **só no AP2** (celular, sem DeX). Só o AP2 vira
  caixa obrigatória na issue "Teste da <etiqueta>".
- **Fase de teste (depois que a cota acaba, até a sexta):** teste prático, no uso do dia a dia, no AP1 e no aparelho
  rotativo (C1 AP3 · C2 nenhum além do AP2 · C3 AP4 · C4 AP2 em DeX · C5 AP5, com diagnóstico). O que for visto vai nas
  observações da issue ou numa issue de problema; não trava a aprovação da preview, salvo problema `bloqueante`.
- **Candidata:** sem mudança (todos os aparelhos; mesmo portão).

**Riscos:** um defeito que só aparece no Xbox ou no notebook é achado mais tarde. Bloqueante achado na fase de teste é a
primeira tarefa do ciclo seguinte (ADR 0046). As notas continuam listando só o que foi realmente testado.

## Adendo 2 (2026-12-06, aceito pelo autor): um só aparelho de teste, o AP4 (tablet Redmi)

**Problema:** testar em vários aparelhos, mesmo em rodízio, é caro demais para o autor (preparar, parear, jogar, anotar).

**Decisão (substitui a frequência da Decisão 1 e o adendo de 2026-12-05; o resto fica):**

- **O teste padrão é todo no AP4** (tablet Redmi): construção, teste prático e candidata. Ele equilibra desempenho e
  compatibilidade: o que funciona nele provavelmente funciona nos outros com qualidade. O AP4 vira a única caixa
  obrigatória da issue "Teste da <etiqueta>" e o único portão da candidata (BT-A e BT-B sem problema `bloqueante`).
- **Os outros aparelhos (AP1, AP2, AP3, AP5, AP6) viram uso do dia a dia**: saem do plano, do rodízio e dos portões. O
  autor os usa normalmente e vai complementando a matriz (`docs/matriz-dispositivos.md`) quando notar algo; problema
  visto neles vira issue de problema, como qualquer outro. Não se pede teste neles.
- **Notas de versão:** "Aparelhos testados" lista só o AP4, e o que o autor tiver de fato observado nos outros, com a
  marca "uso do dia a dia". Nunca escrever "testado" para um aparelho que só foi usado.
- A Decisão 3 (critério de leitura) e a política de clientes (Decisão 2) não mudam.

**Riscos:** um defeito que só aparece em outro aparelho (por exemplo o cliente da comunidade no Xbox, as TVs com
latência já observada, ou DeX) é achado mais tarde, no uso. Aceito pelo autor. Bloqueante visto no uso entra pela
regra do ADR 0046. O modelo e o controle do AP4 continuam "a confirmar" na matriz.

## Alternativas consideradas

- **Só clientes oficiais:** deixaria de fora o aparelho principal do autor.
- **Suporte pleno ao Moonlight Xbox:** problemas do cliente não são corrigíveis pelo app.

## Consequências

As notas de versão listam "Aparelhos testados nesta versão"; README e `docs/ajuste-por-jogo.md` apontam para
`docs/matriz-dispositivos.md`; a tabela de responsabilidades do ADR 0041 cita esta política.
