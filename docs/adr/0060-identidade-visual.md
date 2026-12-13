# 0060. Identidade visual: ícone do app (desenho óptico por tamanho e 4 estados de bandeja) e cartões da cortina (4 fontes de capa, sem baixar imagens; cartão do aparelho no perfil)

- Status: aceita (o autor aprovou o protótipo e a ADR em 2026-12-10)
- Data: — (proposta escrita no PR A6, 2026-12-05)
- Marco: 0.2 (E12, E18, E23)
- Relacionados: 0033 (Sunrise DS), 0034 (cortina), 0035 (extensão do Playnite)

## Contexto

O ícone era um genérico; a cortina tinha "capa do jogo" sem regra; o protótipo não mostrava a edição completa do
perfil.

## Decisão (proposta)

- **Decisão 1:** o ícone é a marca atual com **desenho óptico por tamanho** e **4 estados de bandeja**.
- **Decisão 2:** a cortina de jogo usa **4 fontes de capa em cascata** e **nunca baixa imagens**; a cortina de conexão
  usa o **cartão do aparelho** do perfil.
- **Decisão 3:** o perfil ganha o campo `curtain` (migração aditiva) e o editor de perfil passa a ser uma página com
  abas.

## Alternativas consideradas

- **Baixar capas ou arte da internet:** fora do escopo (rede, direitos e privacidade).
- **Editar a capa de um jogo pelo app:** fora do escopo; a capa é do Playnite.
- **Ícone animado:** fora do escopo.

## Consequências

- A extensão (E12) envia o caminho da capa; a cortina (E23) lê o cache de capas; o E18 entrega ícone, estados da
  bandeja, marca unificada, editor e campo `curtain`.
- O design system recebe os padrões "Cartões da cortina" e "Editor de perfil" (`patterns.md`) e a marca e o ícone
  (`profiles/sunshinehelper.md`) **sem mudar a versão v2.3**.
- **Revisão:** o autor decide depois de ver o protótipo (telas 11 a 16, 40, 41 e 42 do PDF de telas) e a pasta `icone/`.

## Adendo · campo `curtain` e editor (2026-12-12)

Decisão do autor (opção A):

- `curtain` do perfil = `{ show, kind: icon | image, iconId, colorId, imageFile }`; `colorId` é uma das 6 cores de cartão
  do tema (1 a 6), não um código de cor, para os valores ficarem só no tema. `show` (padrão ligado) é a opção
  "mostrar a cortina" do protótipo, por perfil. `imageFile` é só o nome do arquivo, nunca o caminho.
- `schemaVersion` 3, migração aditiva: cada perfil ganha o cartão padrão (ícone de TV, cor 1, verde, cortina ligada).
- "Monitor virtual" (aba Tela do PC do protótipo) fica fora do editor até o 0.4.
- **Consequência:** uma versão anterior do app (`v0.1.0`) não lê o `settings.json` na versão 3 e abre sem os perfis; a
  cópia de antes da migração fica em `backups\settings-v2-antes-da-migracao.json`.
- **Ligação na cortina (E18r):** `show` desligado vale para a sessão inteira do perfil que conectou (conexão, abrir e
  fechar jogo); trocar de perfil pelo overlay não muda isso. A imagem do cartão fica em `cartoes\` na pasta de dados (não é
  cache: o limite das capas não a apaga); se o arquivo sumir, a cortina mostra o ícone sobre a cor.
- **Telas que o protótipo não desenha (João, 2026-12-12, E18t-2):** no estilo "Ícone e cor", uma linha "Ícone" (os 6) e uma
  linha "Cor" (as 6), com o escolhido contornado; o "Ver a cortina" abre em tela cheia e fecha com clique ou Esc, com o
  aviso "Clique ou Esc para fechar" no rodapé.
