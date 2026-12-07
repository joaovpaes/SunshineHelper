# A extensão silencia a música do Playnite durante o jogo

- ID ou PR: adendo do ADR 0022
- Versão: extensão 0.2.0
- Situação: arquivado
- Destino: a extensão 0.3.0 tirou o código de música (adendo 6 do ADR 0022)

**Substituído** por [d-musica-tela.md](d-musica-tela.md) (adendo 6 do ADR 0022): a extensão 0.3.0 não mexe mais na música; não rodar este roteiro.

**Antes:** Geral → **Extensão do Playnite** → **Atualizar** (0.2.0), reiniciar o Playnite; usar em **tela cheia** com a música ligada.

1. [ ] **Dado** um jogo aberto pelo Playnite, **quando** trocar o HDR pelo overlay (ou Win + Alt + B), **então** a música fica parada.
2. [ ] **Dado** o jogo aberto, **quando** fechar, **então** a música volta.
3. [ ] **Dado** a música silenciada antes, **quando** abrir e fechar um jogo, **então** continua silenciada.
4. [ ] **Dado** um jogo aberto, **quando** fechar o Playnite à força e abrir, **então** a música volta.
5. [ ] **Dado** a extensão 0.2.0, **quando** olhar os avisos, **então** o nome do jogo continua aparecendo como na 0.1.0.
