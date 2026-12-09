# 0037. Testes manuais medidos pelo app: autoverificação, simulador, marcar problema, teste da semana como issue

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação (A4, A10) e 0.1 (C1, C2, C5)
- Relacionados: 0038 (pacote de diagnóstico), 0040 (lançamento), 0053 (aparelhos), 0057 (cobertura)

## Contexto

O teste no PC dependia de o autor descrever o que viu e mandar prints. Muito do que se testa à mão vira número no log.

## Decisão

**Regra de ouro:** o PC **mede** e o autor só **joga e confirma**. Teste manual só para o que nenhuma ferramenta mede
(sensação, áudio, imagem na TV). Todo critério que vira número no log sai do checklist e entra na autoverificação.

| # | Melhoria | Como funciona | Quando |
|---|---|---|---|
| T9 | Pacote de diagnóstico v2 | Um arquivo de texto com os logs do app e das dependências (ADR 0038) | 0.1 · C1 |
| T1 | Autoverificação | O app registra cada critério medível e grava `relatorio-sessao.md` com contagens no fim da sessão | 0.1 · C2 |
| T2 | Simulador de sessão | `tools/simular_sessao.ps1` define `SUNSHINE_CLIENT_*` e chama o Trigger start e end | 0.1 · C2 |
| T3 | Marcar problema | Atalho na bandeja e combo no overlay guardam 2 min de log, captura e jogo atual e acrescentam a linha no `problemas.log` | 0.1 · C5 |
| T4 | Teste da semana como issue | Modelo `teste-semana.yml`; caixas só para o que mudou; o autor marca pelo celular | A4; A10 |
| T5 | Resultado sem digitar | `tools/ler_teste_semana.py` (5 linhas) e `fechar_pr.py ... "testado no PC"` | A10 |
| T6 | Roteiro curto | Até 5 passos Dado/Quando/Então, com a linha de log esperada | A4 |
| T7 | Jogos de referência | Kit fixo JR1 a JR4 (sem launcher normal, sem launcher administrador, loja da Microsoft, Steam); nomes só na conversa | 0.1 · C1 |
| T8 | Atualização automática da preview | Canal de preview do Velopack | 0.3 · E4 |

**Ritual semanal:** no fechamento do ciclo o Claude abre a issue da preview; na fase de teste o autor joga e marca as
caixas, usa "Marcar problema" e as issues "Problema" e "Ideia"; na sexta 17h seguinte o Claude lê a issue e o
`relatorio-sessao.md`, marca "testado no PC", abre problemas e faz a triagem das ideias.

## Alternativas consideradas

- **Checklists longos à mão:** cansam e não medem tempo nem foco.
- **Prints:** gastam tokens e não têm hora nem contexto.

## Consequências

- `gerar_indices.py --check` valida que cada roteiro tem de 1 a 5 passos.
- O diagnóstico passa a depender do pacote (ADR 0038), não de prints.

## Adendo (2026-12-09): a matriz de compatibilidade sai do log (Q7a)

**Problema:** a matriz por jogo era preenchida à mão e ficou quase toda "a confirmar", embora o app já registre a cada
abertura do overlay se o jogo pausou e se o overlay ficou na frente (T1, Q0).

**Decisão:**

- `tools/gerar_matriz.py` gera `docs/testes/matriz-compatibilidade.md` a partir de `docs/testes/matriz-resultados.csv`,
  que fica no repositório porque o log do app é apagado com o tempo. A CI confere se a tabela está em dia.
- **Medido** (comando `colher`): pausa e frente, por versão publicada, aparelho e jogo, só dentro de uma transmissão.
  **Relatado** (comando `anotar`): som e pior problema, que nenhuma ferramenta mede. Sem registro, "a confirmar".
- **Nenhum nome de jogo no repositório:** a correspondência programa → JR e perfil → AP fica só no PC do autor
  (`matriz-local.json`); o script só aceita IDs no CSV, e a CI recusa o resto.
- O portão da candidata olha só o AP4 (adendo 2 do ADR 0053). Os outros aparelhos entram como uso do dia a dia.

**Consequência:** versões de teste (`dev`, builds locais) não entram na matriz, mesmo que tenham sido provadas no PC.
