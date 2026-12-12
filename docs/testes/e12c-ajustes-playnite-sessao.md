# Ajustes do Playnite durante a transmissão

- ID ou PR: E12c
- Versão: —
- Situação: a automatizar
- Destino: Playnite (uso-do-dia-a-dia.md)

**Antes:** extensão 1.2.0 instalada (tela do Playnite no app › Atualizar). Na tela **Geral**, grupo **Recursos em teste**,
ligar "Playnite durante a transmissão" (`playnite.sessionSettings`). Anote os valores de hoje em
`%APPDATA%\Playnite\config.json` (`AfterGameClose`, `ClientAutoShutdown.ShutdownClients`) e `fullscreenConfig.json`
(`MinimizeAfterGameStartup`). O log do Playnite fica em `%APPDATA%\Playnite\playnite.log`.

Passos 1 a 3 sem jogo e sem aparelho (o Claude roda no PC: grava ou apaga o pedido à mão e fecha o Playnite com
`--shutdown`):

1. [ ] **Dado** o arquivo `%LOCALAPPDATA%\SunshineHelper\playnite-session.json`, **quando** o Playnite abrir, **então** o
   log do Playnite diz `session options Applied` e existe `playnite-session-backup.json` com os valores anotados.
2. [ ] **Quando** fechar o Playnite com o pedido ainda lá, **então** o `config.json` mostra `AfterGameClose` 1 e
   `ShutdownClients` false (o Playnite grava as opções ao sair; esperado pelo código dele).
3. [ ] **Dado** o pedido apagado, **quando** o Playnite abrir de novo, **então** o log diz `session options Reverted`, o
   backup some e, depois de fechar o Playnite, o `config.json` volta aos valores anotados.

No teste livre de 15 min (AP4, Playnite em tela cheia):

4. [ ] **Dado** uma transmissão, **quando** abrir e fechar um jogo, **então** o Playnite não some ao iniciar, volta à frente
   ao fechar e a música do menu fica muda durante toda a transmissão.
5. [ ] **Quando** encerrar a transmissão, **então** a música do menu volta e o arquivo `playnite-session.json` some.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log), anote o passo e junte as linhas `SunshineHelper bridge` do
`playnite.log`. Para desfazer à mão: apague `playnite-session.json` e abra o Playnite (o backup é devolvido sozinho).
