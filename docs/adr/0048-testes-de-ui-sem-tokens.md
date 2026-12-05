# 0048. Testes automatizados de UI/UX sem tokens (L1 a L4; aprovação visual pelo autor)

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: A7 e 0.2
- Relacionados: 0033 (Sunrise DS), 0036 (esteira), pilar P12

## Contexto

Conferir telas pedindo prints ao Claude gasta tokens e não é repetível. As regras visuais do Sunrise DS são
verificáveis por máquina.

## Decisão

As regras estão na skill `sunrise-ds` (`references/testes-ui.md`).

| ID | O quê | Quando |
|---|---|---|
| UX1 | L1 no job `rapido`: nenhum literal visual em XAML/C# (com linha de base), tokens e derivados sincronizados, contraste AA, grade de 4; galeria do design system gerada de `web/sunrise.css`, testada com Playwright (alinhamento ≤ 2 px, axe-core, foco, alvos) | Adaptação · A7 |
| UX-S1 | Estudo: renderização fora da tela no runner Windows, fonte Bahnschrift, desktop interativo para o L3 | 0.2 · Ciclo 0 |
| UX2 (E37) | Modo `--ui-test`; harness do L2 (telas e overlay renderizados com RenderTargetBitmap, dois temas, 100%/150%, regras lidas da árvore visual); referências das telas atuais antes do E18 | 0.2 · bloco A |
| UX3 | L3 (fluxos por teclado e combo simulado) e L4 (ações por tarefa em `docs/design/tarefas.yml`, overlay em < 150 ms); no runner se o UX-S1 aprovar, senão `tools/testar_ui.ps1` no PC no teste da semana | 0.2 · bloco C |
| UX4 | L1 e L2 obrigatórios no ruleset | Antes da 0.2.0 |

**Aprovação visual:** sem o rótulo `visual`, qualquer diferença de imagem reprova; com o rótulo, a CI gera artefato
com antes, depois e diferença, mais o resumo; o autor responde "pode aprovar visual" e o Claude roda
`tools/aceitar_visual.ps1` no mesmo PR. O Claude nunca abre as imagens: lê o resumo do job.

## Alternativas consideradas

- **Revisão por prints:** gasta tokens e depende de olho humano.
- **Serviço pago de comparação visual:** fora da regra de custo zero.

## Consequências

`tools/testar_ui.ps1` e `tools/aceitar_visual.ps1` existem a partir do E37 (tabela "Scripts por PR" do `CLAUDE.md`).
