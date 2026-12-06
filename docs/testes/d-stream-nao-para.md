# Porteiro: fechar o Playnite encerra a transmissão

- ID ou PR: D-STREAM-NAO-PARA
- Versão: v0.1.0-preview.24
- Situação: testado no PC (preview.24, 2026-12-06)

**Antes:** pacote da prévia descompactado; trocar o campo **Command** do app no Sunshine e conferir as aspas de **Do** e **Undo** (`LEIA-ME.md`, "Fechar o Playnite encerra a transmissão").

1. [x] **Dado** o Playnite fechado, **quando** iniciar a transmissão e fechar o Playnite, **então** a transmissão acaba em poucos segundos, o PC volta ao que era e o `app.log` tem `launchWait: started 'Playnite.FullscreenApp.exe'; an instance was already open: no` e `launchWait: ending ('Playnite.FullscreenApp.exe'): closed`.
2. [x] **Dado** o Playnite em tela cheia já aberto no PC, **quando** iniciar a transmissão e fechar o Playnite, **então** a transmissão acaba, e a linha de abertura traz `already open: yes`.
3. [x] **Dado** o Playnite aberto no modo comum (área de trabalho), **quando** iniciar a transmissão, esperar 1 minuto e depois fechar o Playnite, **então** a transmissão segue no primeiro minuto e acaba ao fechar. Se acabar sozinha em cerca de 30 s com `never appeared`, anote como falha.
4. [x] **Dado** a transmissão com o Playnite, **quando** abrir um jogo (JR1), jogar e voltar ao Playnite, **então** nada muda e nenhuma janela preta aparece.
5. [x] **Dado** a transmissão ligada, **quando** encerrar pelo Moonlight (sair do app), **então** o Playnite aberto pela transmissão fecha como antes e o PC volta ao que era.
