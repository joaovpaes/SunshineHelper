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
| Ocioso | CPU / memória | < 0,2% / < 350 MB (adendo 4; eram 120 MB) |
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

## Adendo (2026-12-19, aceito pelo autor): o pacote publicado sem compactação, e medido pela CI

**Problema:** o app parado chegou a 518 MB no PC do autor (orçamento: 120 MB). A versão publicada usava
`EnableCompressionInSingleFile`, que descompacta o programa inteiro na memória. Com um medidor temporário (janelas reais,
três sessões simuladas, 2560x1440): 305 MB com a compactação, 210 MB sem ela. A CI não via, porque media a compilação
comum, e não o arquivo publicado.

**Decisão:** publicar sem essa opção e fazer o teste de consumo da CI (PF3) medir o app publicado com as mesmas opções
do pacote.

**Riscos e limites:** o `SunshineHelper.exe` passa de cerca de 72 para 167 MB no disco; o ZIP fica igual (cerca de 66 MB).
O orçamento de 120 MB **ainda não é cumprido depois de uma sessão**: ao desenhar janelas, o WPF reserva de 80 a 130 MB
da placa de vídeo e não devolve. Desenhar sem a placa baixa para cerca de 125 MB, mas a saída do overlay cai para 30
quadros por segundo: descartado. O restante, até os 518 MB, segue em investigação (PF0 no `problemas.log`).

## Adendo 2 (2026-12-19, aceito pelo autor): `TieredPGO` desligado

**Problema:** sem a compactação, o medidor ainda fica em cerca de 215 MB depois de uma sessão (tabela em
`docs/desempenho/linha-de-base.md`). O `TieredPGO` do .NET guarda dados de uso para otimizar o código enquanto o app roda.

**Decisão:** desligar essa opção no `SunshineHelper.App.csproj`. No medidor, em três comparações, a memória caiu de 9 a
15 MB; a abertura do overlay e os quadros por segundo ficaram iguais, dentro da variação entre rodadas.

**Limites:** vale ao iniciar o programa, então não há interruptor de recurso. O orçamento de 120 MB depois de uma sessão
**continua sem ser cumprido**; o limite será revisto com o número do app real na próxima preview. Descartados por pouco
ganho: coletor econômico, sem segundo plano e com geração 0 menor (0 a 11 MB).

## Adendo 3 (2026-12-19, aceito pelo autor): o consumo ocioso é medido em ciclos

**Problema:** o teste da CI (PF3) falhava de vez em quando sem mudança no app. O Windows cobra o tempo de processador de
um programa em passos de 15,6 ms; em 45 s num computador de 4 núcleos, o limite de 0,2% são cerca de 23 passos, e a média
de 78 execuções foi de 14,8. Um ou dois passos a mais, por sorte, reprovavam (2 falhas, 0,208% e 0,217%).

**Decisão:** o teste conta ciclos do processador (`QueryProcessCycleTime`) e os converte em tempo por uma calibração feita
antes da medição. O número antigo continua no resultado (`timerCpuPercent`), só para comparar. O limite de 0,2% não muda.

**Limites:** num PC do autor, por 3 minutos, a variação entre leituras caiu de 7,8 para 0,7 ms, mas os ciclos somaram mais
uso (186 contra 94 ms): o número novo pode ser maior que o antigo. A linha de custo das sessões (`cost sample`) segue no
contador antigo.

## Adendo 4 (2026-12-20, aceito pelo autor): limite de memória ocioso sobe para 350 MB

**Problema:** o limite de 120 MB não é cumprido depois de uma transmissão, mesmo com os adendos 1 e 2. A única leitura da
`v0.2.0-preview.6` depois de transmitir foi de 281 MB (teste no tablet, 2 transmissões). Sem transmissão, 116 a 122 MB.

**Decisão:** o limite do app ocioso passa a 350 MB, para não travar o marco 0.2. O autor revê o número em outro marco.

**O que não muda:** o teste de fumaça da CI (PF3) mede o app publicado e recém-aberto, sem transmissão (cerca de 94 MB),
e continua em 120 MB (`PerfBudget.IdleMemoryMb`). Com 350 MB ele deixaria passar, por exemplo, a volta da compactação.

**Limites:** falta a leitura depois de um dia de uso com transmissões. O pico de 342 MB durante o teste fica perto do
limite, mas o limite vale para o app parado.

## Alternativas consideradas

- **Medir só quando alguém reclamar:** o custo aparece tarde e é difícil de atribuir.
- **Manter o contador antigo e medir por 3 minutos:** o acaso pesa menos, mas cada verificação demora 2 minutos a mais.

## Consequências

- `docs/regras/desempenho-e-dados.md` traz o orçamento; o modelo de PR pede "custo em sessão medido" na auto-revisão.
- Rótulo `perf` para estouros.
