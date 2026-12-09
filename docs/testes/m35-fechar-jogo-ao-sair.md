# "Sair do Jogo" pede para o jogo fechar

- ID ou PR: M35
- Versão: —
- Situação: a automatizar
- Destino: S-ADB

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Fechar o jogo no "Sair do Jogo" do Moonlight" (`session.closeGameOnQuit`). Aparelho de teste: o tablet (AP4), pelo fluxo S-ADB (`tools/tablet_adb.ps1`: `stream`, navegar no Playnite, `stop`). Jogo da Steam aberto pelo Playnite (o Black Myth: Wukong, como no defeito). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`).

1. [ ] **Dado** um jogo da Steam aberto pelo Playnite durante a transmissão, **quando** encerrar pelo Moonlight (Voltar › segurar › Sair do Jogo › Sim), **então** o `app.log` diz `quit: will ask '<jogo>' to close` e depois `quit: '<jogo>' closed`, e o jogo não está mais aberto no PC (`pcshot`).
2. [ ] **Dado** o mesmo jogo, **quando** só desconectar (Voltar do tablet, sem Sair do Jogo), **então** o jogo continua aberto e o `app.log` não tem nenhuma linha `quit:`.
3. [ ] **Dado** um jogo aberto **antes** da transmissão, **quando** encerrar com Sair do Jogo, **então** ele continua aberto e o `app.log` diz `stays open (it was open before the stream began)`.
4. [ ] **Dado** o interruptor desligado, **quando** encerrar com Sair do Jogo, **então** nada muda em relação a antes (o jogo da Steam fica aberto e não há linha `quit:`).

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
