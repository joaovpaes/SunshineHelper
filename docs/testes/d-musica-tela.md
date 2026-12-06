# Música do Playnite não volta na troca de tela (contorno e extensão 0.3.0)

- ID ou PR: D-MUSICA-TELA (adendo 6 do ADR 0022)
- Versão: extensão 0.3.0
- Situação: testado no PC (preview.24, 2026-12-06)

**Antes:** Geral → **Extensão do Playnite** → **Atualizar** (0.3.0), reiniciar o Playnite; Playnite em **tela cheia**
com a música ligada e **Silenciar quando em segundo plano** desmarcado (menu › Configurações › Áudio).

1. [x] **Dado** um jogo aberto pelo Playnite e a opção desmarcada, **quando** trocar resolução e HDR juntos pelo overlay e esperar 10 segundos, **então** a música não volta (AP2, 2026-12-05, ainda com a extensão 0.2.0).
2. [x] **Dado** a extensão 0.3.0, **quando** repetir o passo 1, **então** a música não volta.
3. [x] **Dado** o jogo aberto, **quando** fechar o jogo, **então** a música do Playnite volta.
4. [x] **Dado** a extensão 0.3.0, **quando** olhar os avisos, **então** o nome do jogo continua aparecendo.
