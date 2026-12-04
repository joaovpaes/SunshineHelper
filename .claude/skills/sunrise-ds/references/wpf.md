# Implementação em WPF · Sunrise DS

## Arquivos
`tokens/Colors.Dark.xaml`, `tokens/Colors.Light.xaml` e `tokens/Metrics.xaml` substituem os de
`src/SunshineHelper.App/Themes/`. **As chaves existentes foram mantidas** (Color.Window, Color.Panel, Color.Accent,
Space.*, Radius.*, Font.*, FontSize.*, Motion.*); mudam valores e entram chaves novas. Por isso a migração é em etapas
sem quebrar telas.

| Chave antiga | Novo valor / significado | Observação |
|---|---|---|
| Color.Window | Bg | igual |
| Color.Band | SurfaceRaised | — |
| Color.Panel / PanelRaised | Surface / SurfaceRaised | — |
| Color.Accent | #107C10 (verde Xbox) | texto sobre Accent: `Brush.OnAccent` (branco) |
| Color.AccentStrong | AccentHover | — |
| Color.AccentTint / AccentFocus | AccentTint / Focus | — |
| Radius.Small/Medium/Large | 4 / 4 / 6 | +XSmall 2, XLarge 8, Pill |
| (novas) | Color.AccentText, Info, InfoTint, OkTint, WarnTint, DangerTint, Frozen, FrozenTint, SurfaceOverlay, LineStrong | — |
| (novas) | Space.5/10/16, Radius.XLarge/Pill, FontSize.TV.*, Shadow.* | — |

## Etapas sugeridas (épicos E18–E20 do plano)
1. **E18 Tokens:** trocar os três dicionários; texto sobre `Color.Accent` via `Brush.OnAccent`; `Controls.xaml` com
   botão de canto 4, foco = contorno 3 px `Brush.Focus` + escala 1,03, toggle, segmentado; fontes `Font.Display`
   (Bahnschrift) e `Font.Text` (Segoe UI). Prints claro/escuro no PR.
2. **E19 Overlay:** painel à esquerda no estilo do Guia do Xbox, abas com LB/RB, itens 48 px, escala TV, glifos do
   controle Xbox (ícones em `Icons.xaml`).
3. **E20 Novas telas no DS:** Saúde e assistente já nascem no Sunrise.

## Ícones em WPF
Preferir os SVGs do Fluent UI System Icons (MIT) convertidos em `Geometry` num `Icons.xaml`
(`<Geometry x:Key="Icon.Home">…</Geometry>` + `Path` com `Stroke`), garantindo funcionar no Windows 10.
Alternativa no Windows 11: fonte Segoe Fluent Icons.

## Tema
Seguir o tema do Windows (registro `AppsUseLightTheme`), com opção manual em Geral. Trocar os dicionários em tempo de
execução (`MergedDictionaries`).

## Alinhamento em WPF
- Referência de medidas: `web/sunrise.css` (mesmos números em XAML).
- Cabeçalho de card: `Grid` com colunas Auto · * · Auto e `VerticalAlignment="Top"`; título num `Border` de `MinHeight=36` com texto centralizado.
- Cards lado a lado: `UniformGrid` ou `Grid` com linhas `*`; rodapé do card na última linha (`DockPanel.Dock="Bottom"`).
- Ícone + texto: `StackPanel Orientation="Horizontal"` ou `Grid` com `VerticalAlignment="Center"` em todos os filhos;
  nunca `Run`/`InlineUIContainer` com glifo grande dentro de `TextBlock`.
- Glifo dentro de frase: `InlineUIContainer BaselineAlignment="Center"` com o glifo de 20 px, ou separar a frase num
  `WrapPanel` de itens centralizados.
- Ações à direita: coluna `Auto` no fim do `Grid`; rótulo de botão com `TextWrapping="NoWrap"`.
- Valores que mudam (ajustes): `MinWidth` fixo e `TextAlignment="Center"`.
