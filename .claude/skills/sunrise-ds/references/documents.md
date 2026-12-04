# Documentos (PDF) · Sunrise DS v2.3

Padrão para planos, manuais e catálogos de telas gerados para o projeto. Usa os mesmos tokens das telas: as cores são
exatamente as de `tokens/`.

## Página
- A4 **paisagem** (leitura em tela widescreen); margens de 2 cm nas laterais, 1,6 cm em cima e 1,9 cm embaixo.
- **Capa e aberturas de parte no tema escuro:** fundo `Bg` #0F0F10, faixa verde de 0,35 cm à esquerda e marca no topo
  (sol branco num bloco verde de cantos 4).
- **Páginas de conteúdo no tema claro:** fundo `Bg` #F2F2F2 e faixa verde de 0,18 cm no topo.
- **Rodapé:** marca pequena, título do documento e número da página em `TextMute`, com uma linha `Line` acima.
- **Catálogo de telas:** todo no tema escuro, com navegação (Anterior, Índice, Próxima) em botões de cantos 4.

## Tipografia (pontos)
| Uso | Tamanho/entrelinha | Fonte |
|---|---|---|
| Título da capa | 42/48 | Display (Bahnschrift; fallback Segoe UI Bold) |
| Título de parte | 34/40 | Display |
| Seção (H1) | 20/26 | Display |
| Subseção (H2) | 13/18, cor `Accent` | Display |
| Texto | 10,5/16 | Segoe UI |
| Tabela | 9/13 | Segoe UI |
| Legenda e rodapé | 8–8,5 | Segoe UI, `TextMute` |
| Código | 9/13 | Mono do token (`Cascadia Mono` › `Consolas` › monoespaçada do sistema) |

## Blocos
- **Tabela:**
  - cabeçalho com fundo `Accent` (verde Xbox) e texto branco;
  - linhas alternadas `Surface`/`Bg` e divisória horizontal `Line`;
  - borda externa `Line` e cantos 4;
  - sem grade vertical; respiro de 5 × 8.
- **Destaque (callout):** fundo `InfoTint`, `WarnTint` ou `AccentTint`, com barra de 3 à esquerda na cor do estado.
- **Passo numerado:** número branco num quadrado `Accent` de cantos 4.
- **Código:** bloco `Surface` escuro (#1B1B1D) com texto branco e cantos 4.
- **Figura:** diagrama ou captura dentro de um bloco `Surface` com borda `Line` e cantos 4. Legenda centralizada, com
  numeração automática.
- **Diagramas:**
  - só ângulos retos, até 9 nós e 12 setas, no máximo 2 destaques;
  - paleta: `Accent` para foco e fluxo principal, `Info` para origem e leitura, superfícies neutras;
  - legenda em faixa.

## Conferência
Antes de entregar, conferir que todas as cores de fundo, traço e texto pertencem a `tokens/` e que as fontes são
Segoe UI (e Bahnschrift no Windows) mais a mono do token. Uma checagem automática que extrai as cores do PDF e as
compara com a paleta resolve isso em segundos.
