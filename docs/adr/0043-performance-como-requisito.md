# 0043. Performance como requisito: orçamento de custo, medição automática, teste de fumaça na CI e relatório

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação e 0.1 (PF0 a PF6)
- Relacionados: 0037 (autoverificação), 0040 (candidata só dentro do orçamento), pilar P13

## Contexto

O jogo e a transmissão já exigem muito do PC: se o orquestrador aumentar latência ou derrubar FPS, o projeto perde o
sentido.

## Decisão

**Orçamento** (pilar P13; recurso que estoura não entra):

| Momento | Métrica | Orçamento |
|---|---|---|
| Ocioso | CPU / memória | < 0,2% / < 120 MB |
| Sessão, overlay fechado | CPU / GPU do app | < 0,5% (pico < 2%) / 0% |
| Sessão | Controle | Thread própria, 16 ms, sem alocação por leitura |
| Sessão | Log | Assíncrono, em lote |
| Abrir o overlay | Combo → janela visível | < 150 ms |
| Início | Aplicar perfil | < 10 s (teto 55 s) |
| Monitorar processos | Consultas | Por evento; consulta periódica só a cada ≥ 2 s |

**Medição sem gastar cota:** PF0 (C1) linha de base; PF2 (C2) custo de cada sessão no relatório; PF3 (C3) teste de
fumaça na CI; PF4 e PF5 (C6) microbenchmarks semanais e seção PERFORMANCE no relatório; PF6 issues `perf` para o que
passar do orçamento.

A candidata (rc) só é promovida com a performance dentro do orçamento.

## Alternativas consideradas

- **Medir só quando alguém reclamar:** o custo aparece tarde e é difícil de atribuir.

## Consequências

- `docs/regras/desempenho-e-dados.md` traz o orçamento; o modelo de PR pede "custo em sessão medido" na auto-revisão.
- Rótulo `perf` para estouros.
