# UX-S1 · renderização fora da tela (resultado)

Estudo do Ciclo 0 do marco 0.2 (ADR 0048). Pergunta: o runner `windows-2025` desenha as telas do app fora da tela,
sempre igual, para o L2 do E37 comparar imagens?

**Prova:** `tests/SunshineHelper.App.Tests/Rendering/OffscreenRenderingTests.cs` (6 testes, rodam no passo `Test` da CI).

| Pergunta | Teste | Resultado no PC (Windows 11) | Resultado no runner |
|---|---|---|---|
| Bahnschrift e Segoe UI existem? | `Fonts_of_the_design_are_installed` | ok | ver o PR (CI) |
| A mesma tela dá os mesmos bytes duas vezes? | `The_same_screen_gives_the_same_bytes_twice` | ok | ver o PR (CI) |
| Os dois temas desenham imagens diferentes (96 e 144 dpi)? | `The_two_themes_draw_different_pictures` | ok | ver o PR (CI) |
| 150% gera imagem 1,5x maior? | `The_150_percent_picture_is_one_and_a_half_times_larger` | ok | ver o PR (CI) |
| Uma janela real do app desenha sem ser mostrada? | `A_real_window_of_the_app_draws_something_without_being_shown` | ok | ver o PR (CI) |

## O que isto libera para o E37
- Se tudo passar no runner: o L2 pode comparar imagens (RenderTargetBitmap, sem mostrar janela e sem tocar no
  jogo). O modo `--ui-test` do E37 só precisa dar dados falsos à `MainWindow`, que hoje exige o `AppHost`.
- Se a fonte faltar no runner: o L2 não compara texto da Bahnschrift; as referências seriam geradas só com Segoe UI
  até o E18 (decisão a registrar aqui).
- **Fora do estudo:** o L3 (teclado e combo reais) precisa de desktop interativo; o FlaUI da TA6 já roda no runner,
  o que indica que há desktop, mas a prova do L3 é do bloco C (UX3).

## Limite
O estudo desenha o `CloseGameAlertWindow` e um painel com os estilos reais do app. A `MainWindow` e o overlay
entram no E37, com dados falsos.

## UX3 (2026-12-12)
O L3 roda no runner: `--ui-test` abre o overlay pelo combo do controle simulado e confere o tempo de abertura
(mediana abaixo de 150 ms), e o FlaUI navega pelo teclado. O L4 são `docs/design/tarefas.yml` e a checagem de
"reduzir animações". Não foi preciso `tools/testar_ui.ps1`.
