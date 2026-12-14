---
name: sunrise-ds
description: Design system Sunrise v2 na linguagem visual do Xbox Series (núcleo reutilizável + perfil do produto). Use ao criar ou alterar qualquer interface do SunshineHelper (telas WPF, overlay pelo controle, assistente, avisos, textos de UI) ou ao iniciar o visual de um projeto novo a partir deste núcleo. Não use para lógica sem interface.
---

# Sunrise DS · v2.3.0

Design system na **linguagem visual do Xbox Series**: fundo quase preto, blocos com cantos discretos, verde Xbox para ação, foco com contorno sólido, Bahnschrift nos títulos e Segoe UI no texto, glifos do controle Xbox. Tema claro e escuro sobre **tokens compartilhados**. O núcleo é genérico e
reaproveitável; o que é próprio de cada produto fica em `profiles/<produto>.md`.

## Quando carregar o quê (progressive disclosure)
| Tarefa | Ler |
|---|---|
| Qualquer UI, **ícone e marca** | este arquivo + `profiles/sunshinehelper.md` |
| Cor, tipografia, espaçamento, raio, sombra, movimento, ícones | `references/foundations.md` |
| Botão, chip, card, tile, lista, toggle, segmentado, callout, modal, aviso, stepper, **cortina de transição**, **alinhamento** | `references/components.md` |
| Overlay pelo controle, **transições sem Windows e cartões da cortina**, **editor de perfil**, assistente, estados (vazio, erro, carregando), textos | `references/patterns.md` |
| Implementar em WPF / migrar `Themes/*.xaml` | `references/wpf.md` + `tokens/*.xaml` |
| Documentos em PDF (planos, manuais, catálogos de telas) | `references/documents.md` |
| Testes automatizados de UI/UX (níveis L1 a L4, referências visuais, modo `--ui-test`) | `references/testes-ui.md` |
| Projeto novo | `references/reuse.md` |
| Implementação de referência dos componentes (medidas exatas em CSS) | `web/sunrise.css` (consultar só a regra do componente em questão) |
| Referência visual | **PDF de telas = objetivo visual** (`C:\Projetos\plano\SunshineHelper_Telas_Prototipo.pdf`, fora do repositório; não copiar para ele). Conferir antes de desenhar; não inferir design: na dúvida, perguntar ao autor |

## Regras invioláveis
1. **Só tokens.** Nunca cor, tamanho, raio ou duração soltos no código. Faltou token: propor no PR e acrescentar em
   `tokens/tokens.json` (fonte da verdade) e nos derivados (`tokens.css`, `*.xaml`).
2. **Tokens semânticos, não primitivos:** usar `Color.Accent`, `Color.Ok`, `Color.Frozen`… nunca o hexadecimal.
3. **Dois temas sempre.** Toda tela é conferida em claro e escuro; o tema segue o Windows por padrão.
4. **Contraste WCAG AA:** texto 4,5:1 sobre **todas** as superfícies em que aparece (inclusive `SurfaceRaised` e tints); texto grande, ícones e contorno de controles 3:1 (contorno usa `ControlStroke`, não `LineStrong`). O verde Xbox (`Accent` #107C10) é **preenchimento**
   com texto branco; como texto sobre fundo escuro usa-se `AccentText` (#6CCB5F).
5. **Grade de 4 px e respiro amplo:** página 48 px, card 32 px interno, 24 px entre cards e seções, linha de lista 16 px.
6. **Foco no estilo Xbox:** contorno sólido de 3 px (`Focus`: branco no escuro, preto no claro) e aumento de 3%; tudo
   funciona por teclado e o overlay por controle.
7. **Movimento curto e com propósito** (120/200/320 ms; overlay 600 ms; curva `0.2,0,0,1`); respeitar "reduzir animações". **Fluidez é requisito** (João, 2026-12-12): animar na taxa de atualização da tela (mínimo 60), sem teto de quadros, só enquanto aparece.
8. **Formas:** cantos quase retos (1–4 px), inclusive nos toggles; pill só em glifos e pontos. **Ícones:** Fluent UI System Icons (MIT),
   contorno 24 px; **glifos do controle Xbox:** botão escuro redondo com letra colorida (A verde, B vermelho, X azul,
   Y amarelo), View, Menu, LB/RB, LS/RS e direcional. Nomes Xbox na interface (View, Menu, LS, RS).
9. **Texto curto, em português simples,** voz ativa, sem jargão; ação no botão ("Restaurar", não "OK").
10. **Distância de TV no overlay:** escala `TV.*` (mínimo 18 px) e alvo de 48 px.
11. **Fontes:** Bahnschrift (títulos) e Segoe UI (texto), as do dashboard do Xbox Series; ambas vêm com o Windows 10/11.
12. **Fonte única:** o protótipo do autor é gerado a partir de `tokens/` e `web/sunrise.css`; qualquer ajuste visual é
    feito nesses arquivos (e nas referências), nunca só no protótipo. Em WPF, as medidas de `web/sunrise.css` são a referência.
13. **Alinhamento:** todo conteúdo em linha (ícone, glifo, tecla, chip, texto) é centralizado verticalmente num
    contêiner flexível; nunca solto no meio do texto. Glifo do controle dentro de frase ou botão usa o tamanho pequeno
    (20 px em texto; 22 px em botão). Regras completas em `references/components.md` › Alinhamento.

## Checklist do PR de UI
- [ ] Só tokens (nenhum literal de cor/tamanho/duração)
- [ ] Claro e escuro conferidos (print dos dois no PR)
- [ ] Contraste AA; foco visível; navegação por teclado/controle
- [ ] Estados: normal, foco, desabilitado, carregando, vazio, erro
- [ ] Textos nos arquivos de idioma (pt-BR e en)
- [ ] Erro e aviso que um leigo entende, sem código nem nome interno (`docs/regras/mensagens-ao-usuario.md`)
- [ ] Ícones da tabela oficial; glifos do controle Xbox corretos (nomes View, Menu, LS, RS)
- [ ] Checagens automáticas de UI verdes (L1 e L2); mudança visual com rótulo `visual` e aprovação do autor
- [ ] Cantos e espaçamentos da escala (respiro: card 32, entre blocos 24, página 48)
- [ ] Alinhamento conferido: ícones, glifos, teclas e chips centralizados com o texto; ações alinhadas à direita; nada quebrando linha em botão
