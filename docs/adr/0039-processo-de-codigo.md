# 0039. Processo de código: receitas e exemplos de referência, teste antes do código, interruptor de recurso, PR pequeno, auto-revisão e métricas por PR

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação (A1, A3, A5, A8, A9, A10) e 0.1 (C2 a C4)
- Relacionados: 0036 (esteira), 0040 (lançamento), pilar P10

## Contexto

Cada sessão do Claude começa do zero e tende a reinventar a forma do código. PRs grandes e mudanças de comportamento
sem chave dificultam revisar e voltar atrás.

## Decisão

| # | O quê | Onde e quando | Critério de aceite |
|---|---|---|---|
| PC1 | Receitas por tipo de peça + exemplos de referência | Skill `sh-padroes-codigo` no A1; coluna "Exemplo de referência" do MAPA no A3 | Skill com verificação OK; MAPA com a coluna |
| PC5 | Auto-revisão antes do PR | Skill no A1; modelo de PR no A5 | Modelo de PR com a seção "Auto-revisão" |
| PC4 | Aviso de PR grande (> ~400 linhas fora de `tests/`) | Job `rapido` no A8 | PR de 450 linhas mostra o aviso e **não** falha |
| M | Métricas por PR (linhas, falhas da CI, reversão) | `fechar_pr.py` no A9; relatório no A10 | `fechar_pr.py ... --pr N` grava as três colunas; o relatório mostra MATURIDADE POR CICLO |
| PC2 | Teste antes do código | 0.1 · C2 (caracterização do overlay antes do Q1) e C4 (Q2 e Q5) | O Q1 só move código depois dos testes de caracterização verdes |
| N | Supressões de aviso conferidas | 0.1 · C3 | As 3 supressões existentes justificadas ou removidas |
| PC3 | Interruptor de recurso | 0.1 · C4, antes do Q2; reaproveitado no Q3 e no 0.2 | Chave desligada = comportamento idêntico; ligar e desligar sem reiniciar o app |

- **Interruptor no 0.1:** grupo simples "Recursos em teste" na tela Geral **atual** (sem remodelação), dependente das
  configurações seguras do Q6 (C3). Desligado na primeira preview.

## Adendo (2026-12-21, aceito pelo autor): três grupos de interruptores na tela Geral (PV0b)

- **Problema:** com o PV0, quase todo interruptor de lançamento já veio ligado de fábrica; a lista "Recursos em teste"
  ficou com 34 chaves, misturando o que ainda está em teste, preferências que ficam e ferramentas de diagnóstico.
- **Decisão (João, ROADMAP PV0b):** cada chave tem um grupo em `FeatureCatalog` (`FeatureGroup`), e a tela Geral mostra:
  - **Recursos:** preferências permanentes da pessoa (silenciar o Playnite, abrir as lojas em silêncio, esconder o mouse,
    ocultar a barra, tela preta). Tipo `permanente` em `docs/interruptores.md`; nunca removidas por limpeza.
  - **Recursos em teste:** só chave de lançamento que ainda não passou no aparelho; vem desligada; o cartão some quando
    vazio.
  - **Debug:** `diagnostics.markProblem` e `diagnostics.eventIds`, também `permanente`.
  - Chave de lançamento já provada vem ligada e **sai da tela**; continua no `settings.json` até o PV13 removê-la com o
    caminho antigo.
- **Garantia:** testes conferem os grupos, que "em teste" vem desligada e "provada" vem ligada, e que o tipo do registro
  bate com o grupo.
- **Risco aceito:** até o PV13, desligar uma chave provada só pelo `settings.json`. PR do PV0b.

## Alternativas consideradas

- **Só revisão humana:** o autor não é programador.
- **Bloquear PR grande:** o aviso basta; dividir fica a critério do plano.

## Consequências

- O `CLAUDE.md` (seção "Código") resume PC1 a PC5.
- Sem exemplo bom para uma receita, o MAPA diz "a definir" e o primeiro PR que a seguir vira o exemplo.
