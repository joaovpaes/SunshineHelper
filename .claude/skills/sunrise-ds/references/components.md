# Componentes · Sunrise DS v2.3 (linguagem Xbox Series)

| Componente | Anatomia e medidas | Variantes | Regras |
|---|---|---|---|
| Botão | altura 44 (sm 36); padding 24 (sm 16); raio SM (2); ícone 20 + 8 de gap | primary (verde Xbox, texto branco), secondary (SurfaceRaised + LineStrong), ghost (AccentText), danger (DangerTint/Danger) | Um primary por área; verbo de ação; pressão escala .98 |
| Chip | altura 28; padding 10; raio SM (2); ícone 14 | neutro, ok, warn, danger, info, frozen, accent | Estado curto (1–2 palavras); nunca clicável sem parecer botão |
| Badge | 20 × 20 mín.; Warn com texto escuro | — | Contagem na navegação |
| Card / bloco | Surface; Line 1 px; raio LG (3); padding 32; plano | card, hero (raio XL, gradiente verde Xbox) | Cabeçalho: título Title + subtítulo TextDim + ação à direita |
| Tile (métrica) | ícone 40 em tint; rótulo Caption maiúsculo; valor 20/26 semibold; dica Caption | por cor de estado | 4 por linha em desktop |
| Linha de lista | ícone de estado 32 (raio SM, tint); título 600; detalhe Caption; ações à direita | ok, warn, danger, info, mute | Divisória Line entre linhas, não em volta |
| Navegação lateral | item 44 alto, raio MD (2), ícone 20; atual: AccentTint + barra 3 px verde; foco: contorno 3 px | com badge | Recolhe só para ícones abaixo de 1100 px |
| Toggle | 44 × 24, raio SM; botão quadrado 18, raio XS | ligado = Accent; desabilitado 55% | Rótulo sempre ao lado; texto comprido quebra a linha, nunca corta, e a chave fica centralizada; obrigatório mostra chip "Obrigatório" |
| Segmentado | SurfaceRaised; raio MD; opção 7×14 raio XS; selecionada Surface | — | 2 a 4 opções mutuamente exclusivas (ex.: Seguir o cliente / Fixar / Não mexer) |
| Callout | raio MD; padding 16; ícone 24 | info, warn | Título em negrito + frase; ação à direita |
| Modal | raio XL (4); padding 40; Shadow.3; fundo com véu 55% | confirmação, alerta | Título em pergunta; ação explícita ("Restaurar", "Cancelar") |
| Aviso flutuante (toast) | 480 de largura; `Surface` opaco (a janela não desfoca o que está atrás); padding 20; título TV.Item, frase TV.Body; ícone 24; barra de progresso 8; círculo 32 | progresso de combo, espera do controle | Não rouba foco nem clique; texto comprido quebra, nunca corta |
| Stepper | círculo 28; barra 2 px; feito = Ok com check; atual = verde com contorno Focus | — | Até 5 passos com nome curto |
| Diff (antes/depois) | grade 5 colunas; antes riscado TextMute mono; depois Ok mono | — | Uma linha por valor alterado |
| Log | mono 13/20; colunas hora, nível, área, mensagem | INFO Info, WARN Warn, ERRO Danger | Área em AccentText para leitura rápida |
| Item do overlay | ícone 48 (raio SM); padding 16×20; raio SM; 8 entre itens; foco = contorno 3 px Focus + SurfaceRaised + escala 1,03; ícone vira bloco verde | normal, danger, desabilitado | Texto TV.Item + descrição 15 px |
| Glifo do controle | círculo escuro 28 (grande 44; pequeno 20 em texto, 22 em botão) com letra colorida; LB/RB forma de gatilho; LS/RS com anel; View, Menu e direcional com ícone | A, B, X, Y, LB, RB, LS, RS, View, Menu, direcional | Rodapé do overlay: LB RB Abas, depois A, X, Y, B |
| Abas do overlay | ícones 24 em células de 48; aba ativa SurfaceRaised + sublinhado verde 3 px; LB e RB nas pontas | — | 5 abas: Início, Perfis, Ajustes, Janelas, Atalhos |
| Cortina de transição | Tela cheia acima de tudo; fundo `Bg` com brilho verde no canto (AccentTint); marca no topo; bloco central com capa do jogo 168 (raio LG), origem em maiúsculas (AccentText), título TV.Title, frase TV.Body, barra de progresso indeterminada e lista de passos (ícone 24: vazio, girando, check Ok); aviso de atenção no rodapé (borda Warn de 4 à esquerda, glifos A e B à direita); padding 64 | conectar, iniciar jogo, fechar jogo, launcher pedindo atenção | Entra antes de qualquer janela mudar; sai só com foco confirmado no destino; fade de 320 ms; nunca fecha janelas, só minimiza launchers |
| Escolha de monitor | Card de opção (`prof`) com miniatura de monitor 64 × 40 (TV 76 × 40), sem pé, borda ControlStroke 2 px, raio SM, número grande em Display 20 bold; selecionado = borda Accent + AccentTint; linha de detalhe Caption TextDim; chips no rodapé | monitor, TV; grupo "Monitor de transmissão" (2 colunas) e grupo "Durante a sessão" (3 colunas) | Nenhuma opção pré-marcada (ADR 0050): Continuar só habilita com as duas escolhas; botão "Identificar telas" mostra o número em cada tela; fica dentro do passo Propor (o stepper continua com até 5 passos) |

## Alinhamento (obrigatório)
| Situação | Regra |
|---|---|
| Ícone + texto (botão, chip, item de menu, linha) | Contêiner flexível com centralização vertical; gap 8 (botão, chip) ou 16 (linha, item). Ícone 20 px no botão, 14 no chip |
| Glifo do controle dentro de uma frase | Envolver o trecho num grupo de glifos (`glyphs`): flexível, centralizado, gap 6, sem quebra de linha. Glifo pequeno (20 px). Nunca glifo de 28 px solto em texto de 12–14 px |
| Glifo dentro de botão | Glifo de 22 px, gap 4 entre glifos, grupo antes do rótulo; altura do botão não muda |
| Tecla de teclado (`kbd`) | Caixa de 22 px de altura, conteúdo centralizado, alinhada ao meio da linha |
| Linha de aviso com glifos (toast) | A linha é flexível, centralizada, quebra só entre grupos; altura mínima 24 |
| Ações de card e linha | Sempre à direita (margem automática à esquerda), sem quebra de linha no rótulo; se não couber, o título quebra, não o botão |
| Botões lado a lado | Mesma altura (44 ou 36), mesma linha de base; primário à direita do secundário |
| Ícone de estado ao lado de título + descrição (linha de lista) | Centralizado com o bloco de duas linhas |
| Cabeçalho de card (ícone · título + subtítulo · ação) | Três colunas alinhadas **ao topo**: ícone 36, linha do título com altura mínima de 36 (texto centralizado nela) e botão de 36. Assim ícone, título e botão ficam na mesma linha, e o subtítulo começa embaixo do título, sem empurrar o ícone. Subtítulo em uma linha: se não couber, encurtar o texto e levar o detalhe para a nota do rodapé |
| Callout | Ícone alinhado à primeira linha (topo) |
| Cards lado a lado | Mesma altura (grade estica); o conteúdo de ação ou combo fica no **rodapé** do card (margem automática acima), alinhado entre os cards |
| Lista dentro de card | Primeira linha sem espaço acima e última sem espaço abaixo: o respiro do card (32) é o único espaço nas bordas |
| Coluna de ações da linha | Alinhada à borda direita, altura mínima 36, itens centralizados, gap 12. Ação de texto em linha usa botão secundário pequeno (com caixa), não botão só-texto, para alinhar com toggles e chips na mesma borda |
| Badge | Texto sempre `OnWarn`/`OnAccent` do tema (contraste AA nos dois temas) |
| Números e valores (tiles, ajustes do overlay) | Coluna de valor com largura mínima fixa e texto centralizado, para não "pular" ao mudar |
| Grades | Cards da mesma linha com mesma altura; conteúdo começa no topo; rodapé de ações alinhado ao fim |

Verificação: no PR de UI, conferir em zoom 200% que o centro vertical de ícones, glifos, teclas e chips coincide com o
centro do texto da linha (diferença máxima de 2 px) nos temas claro e escuro.
