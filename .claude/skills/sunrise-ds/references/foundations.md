# Fundamentos · Sunrise DS v2.3 (linguagem Xbox Series)

## Cor (semântica)
| Token | Escuro | Claro | Uso |
|---|---|---|---|
| Bg | #0F0F10 | #F2F2F2 | Fundo |
| Surface | #1B1B1D | #FFFFFF | Blocos, cards, barra lateral |
| SurfaceRaised | #26262A | #E9E9EB | Campos, item focado, segmentado |
| SurfaceOverlay | rgba(22,22,24,.94) | rgba(250,250,250,.95) | Overlay (estilo Guia do Xbox) com desfoque |
| Line / LineStrong | #2E2E33 / #45454C | #D6D6D9 / #BDBDC2 | Divisórias e bordas decorativas |
| ControlStroke | #74747C | #85858B | Contorno de controles que precisam ser vistos (campo, toggle desligado, checkbox, passo do assistente): ≥ 3:1 (WCAG 1.4.11) |
| Text / TextDim / TextMute | #FFFFFF / #B4B4BA / #97979F | #111111 / #4D4D4D / #616161 | Texto (todos ≥ 4,5:1 também sobre SurfaceRaised) |
| Accent (verde Xbox) | #107C10 | #107C10 | Ação principal, seleção (preenchimento, texto branco 5,4:1) |
| AccentHover | #0E6B0E | #0E6B0E | Hover / pressionado |
| AccentText | #6CCB5F | #0E6B0E | Verde como texto ou ícone (≥ 4,5:1 sobre todas as superfícies) |
| AccentTint | verde 24% | #E3F1E3 | Fundo de item atual |
| Focus | #FFFFFF | #000000 | Contorno de foco (3 px) |
| Info | #56ABF1 | #0B5FA8 | Transmissão, informação |
| Ok | #6CCB5F | #0E6B0E | Sucesso, restaurado |
| Warn | #FFD600 | #7A5E00 | Atenção (amarelo Xbox) |
| OnWarn | #1A1206 | #FFFFFF | Texto sobre Warn (badge) |
| Danger | #FF7D7D | #C50F1F | Destrutivo |
| Frozen | #8FD3FF | #0E6AA0 | Jogo congelado |
| Pad (glifos) | botão #1E1E20; A #6CCB5F · B #FF5E5E · X #4FA8F0 · Y #FFD600 | iguais | Glifos do controle (o controle é físico: não muda com o tema) |

## Tipografia (fontes do dashboard do Xbox Series)
Títulos: **Bahnschrift** SemiBold (fallback Segoe UI Semibold). Texto: **Segoe UI**. Código: Cascadia Mono.
| Token | Tamanho/altura | Fonte | Uso |
|---|---|---|---|
| Caption | 12/16 | Segoe UI | Rótulos (maiúsculas +6% nos tiles) |
| Body | 14/22 | Segoe UI | Texto |
| Subtitle | 16/22 600 | Segoe UI | Títulos de linha |
| Title | 22/28 600 | Bahnschrift | Títulos de bloco |
| Heading | 32/40 600 | Bahnschrift | Título de página |
| Display | 44/52 600 | Bahnschrift | Destaques |
| TV.Body / TV.Item / TV.Title | 18/26 · 20/28 · 30/38 | Segoe UI / Bahnschrift | Overlay (distância de TV) |

## Espaçamento (grade de 4 px, respiro amplo)
Escala `Space.*`: 4 · 8 · 12 · 16 · 20 · 24 · 32 · 40 · 48 · 64.
Padrões: página 48; card 32 interno; entre cards e seções 24; cabeçalho de card → conteúdo 24; título de página →
conteúdo 32; linha de lista 16 vertical; ícone ↔ texto 16; overlay 32 lateral, itens com 8 entre si.

## Forma (cantos quase retos)
`XS` 1 (checkbox, tecla, botão do toggle) · `SM` 2 (botão, chip, toggle, item do overlay, ícone) · `MD` 2 (campo, segmentado) · `LG` 3 (card,
tile, janela) · `XL` 4 (hero, modal, assistente) · `Pill` só para glifos do controle e pontos de estado.

## Foco e seleção
Foco = contorno sólido de 3 px (`Focus`) + escala 1,03 + fundo `SurfaceRaised`; o ícone do item focado vira bloco verde.
Selecionado (não focado) = `AccentTint` + barra verde de 3 px. Abas do overlay: aba ativa com sublinhado verde.

## Elevação
Plana como no Xbox: profundidade pelo tom da superfície; sombras só em janela, modal e overlay (`Shadow.3`).

## Movimento
`Fast` 120 ms (foco, pressão) · `Base` 200 ms (troca de estado) · `Slow` 320 ms (cortina) · `Overlay` 600 ms (entrada e saída do overlay pela esquerda; em teste, João, 2026-12-14).
Curva `cubic-bezier(.2,0,0,1)`. Com "reduzir animações": 0 ms e sem escala.

## Ícones (Fluent UI System Icons · MIT · contorno 24 px)
| Conceito | Ícone | Conceito | Ícone |
|---|---|---|---|
| Painel | home | Perfis | options (sliders) |
| Dispositivos | devices / phone / tv / handheld | Controle | xbox-controller |
| Atalhos | keyboard | Saúde | heart-pulse |
| Geral | settings | Log | text-bullet-list |
| Resolução | desktop | HDR | brightness-high / half-circle |
| Limite de FPS | gauge | Congelado | snowflake / pause |
| Restaurar | arrow-counterclockwise (com relógio) | Janelas | window-multiple |
| Proteção / administrador | shield-checkmark | Silenciar | speaker-mute |
| Playnite / biblioteca | library | Assistente | wand |
| Monitor virtual | desktop tracejado | Fechar jogo | power |
| Mouse | cursor | TV Stick (cartão do perfil) | usb-stick |
Glifos do controle Xbox: círculo escuro de 28 px (44 px grande; 20 px dentro de texto, 22 px dentro de botão) com letra colorida: A, B, X, Y. Neutros: View (dois retângulos), Menu (três linhas), LB/RB (forma de gatilho, 22 px de altura), LS/RS (círculo com anel interno), direcional (cruz). Na interface usar os nomes Xbox: View (Select), Menu (Start), LS (L3), RS (R3).
