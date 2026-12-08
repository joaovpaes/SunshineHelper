# Congelar o Playnite junto com o jogo

- ID ou PR: Q3b
- Versão: —
- Situação: a automatizar
- Destino: E48f

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Congelar o jogo antes do overlay e achá-lo pelo Playnite". Na tela **Geral**, a caixa dos processos do launcher precisa ter `Playnite.FullscreenApp`. Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`).

1. [ ] **Dado** a chave ligada, o Playnite em tela cheia aberto e um jogo rodando, **quando** abrir o overlay pelo controle, **então** o `app.log` diz `paused '<jogo>'` e depois `paused the launcher 'Playnite.FullscreenApp' too`, e o Playnite não reage aos botões enquanto o overlay está aberto.
2. [ ] **Quando** fechar o overlay, **então** o `app.log` diz `resumed the launcher 'Playnite.FullscreenApp'` e `resumed '<jogo>'`, e o Playnite volta a responder ao controle.
3. [ ] **Dado** o overlay aberto (jogo e Playnite congelados), **quando** encerrar o aplicativo pela bandeja e abri-lo de novo, **então** o `app.log` diz que os dois voltaram (`found paused when the app started`) e o Playnite responde.
4. [ ] **Dado** a chave **desligada**, **quando** abrir o overlay, **então** o Playnite nunca congela (só o jogo, como antes).

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou. Se o Playnite ficar travado, feche-o pelo Gerenciador de Tarefas e anote.
