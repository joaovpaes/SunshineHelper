# Testes automatizados de UI/UX · Sunrise DS v2.3

Toda regra do design system que pode ser medida é conferida por máquina, na CI, sem gastar tokens. O Claude só lê o
resumo do job (até 20 linhas). Regras que dependem de gosto (beleza, clareza) são aprovadas pelo autor olhando imagens.

## Níveis
| Nível | Onde roda | O que confere | Quando falha |
|---|---|---|---|
| L1 · Tokens | Job `rapido` (Linux) | Nenhum valor visual literal em XAML/C# (cor, tamanho, raio, fonte, duração fora das chaves); `tokens.json` e derivados (`tokens.css`, `*.xaml`) sincronizados; contraste AA de todos os pares texto/fundo dos tokens nos dois temas; espaçamentos múltiplos de 4 e raios da escala | Literal novo, derivado desatualizado, contraste abaixo de 4,5:1 (texto) ou 3:1 (ícone, texto grande) |
| L1 · Galeria | Job `rapido` (Playwright, Linux) | Página gerada de `web/sunrise.css` com todos os componentes nos dois temas: alinhamento (centro de ícone, glifo, tecla e chip a no máximo 2 px do texto), acessibilidade (axe-core), foco visível, alvos mínimos | Qualquer regra violada |
| L2 · Telas renderizadas | Job `windows` (sem desktop interativo) | Cada tela e o overlay renderizados fora da tela (RenderTargetBitmap) com dados falsos, nos dois temas e em 100% e 150% de DPI: comparação com a imagem de referência (tolerância), e regras lidas da árvore visual: alinhamento, alvo mínimo (44 px; 48 px no overlay), fonte mínima de 18 px no overlay, texto cortado (também com pseudo-idioma 40% mais longo), nome acessível e ordem de foco | Imagem diferente da referência sem aprovação, ou regra violada |
| L3 · Fluxos | Job `windows` se o desktop do runner for confiável (estudo UX-S1); senão, script local no PC do autor no teste da semana | Navegação real por teclado e combo do controle simulado: abrir o overlay, trocar de perfil, voltar; tempo de abrir o overlay | Fluxo quebrado ou tempo acima do orçamento |
| L4 · Métricas de UX | Junto com o L3 | Ações por tarefa (arquivo `docs/design/tarefas.yml`, ex.: "trocar de perfil pelo overlay ≤ 3 ações"); overlay em menos de 150 ms (P13); "reduzir animações" respeitado | Meta da tarefa excedida |

## Imagens de referência (aprovação visual sem tokens)
- As referências ficam em `tests/ui/referencias/<tela>-<tema>-<dpi>.png`.
- Mudança visual intencional: o PR recebe o rótulo `visual`; a CI gera um artefato com antes, depois e a diferença de
  cada tela que mudou, e um resumo ("3 telas mudaram").
- O autor olha as imagens e responde "pode aprovar visual"; só então o Claude roda `tools/aceitar_visual.ps1`, que
  troca as referências no mesmo PR. Sem o rótulo, qualquer diferença reprova.
- Estabilidade: runner fixo (`windows-2025`), DPI fixo, janela de tamanho fixo, animações desligadas no modo de teste
  (`--ui-test`), áreas dinâmicas (relógio, versão) mascaradas, tolerância pequena de pixels.

## Regras da árvore visual e linha de base (E37c)
- `tests/ui/regras-baseline.json` guarda quantas violações cada tela tem hoje, por regra (`Tela|targets`, `names`, `clipped`,
  `clipped-long` = com todo texto 40% maior, `focus`; no overlay também `font` e `targets` de 48 px). Contagem acima da
  linha de base reprova; a E18 e a E19 só podem baixá-la. `tools/aceitar_visual.ps1` grava o menor valor.

## Modo de teste do app
`SunshineHelper.exe --ui-test` abre com dados falsos e determinísticos (aparelhos, perfis, jogo, log), sem tocar no PC
(nenhum módulo de ambiente aplica nada), relógio fixo e animações desligadas. É a base de L2, L3 e L4.

## Regras para quem escreve UI
- Toda tela nova entra com: ViewModel com dados falsos no modo de teste, referência visual aprovada e tarefa no
  `tarefas.yml` se for um fluxo.
- Toda regra nova do design system que puder ser medida ganha uma checagem em L1 ou L2 no mesmo PR.
- O Claude não abre imagens de teste: lê o resumo do job. Quem aprova visual é o autor.
