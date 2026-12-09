# Silenciar o Playnite enquanto o jogo roda

- ID ou PR: Q4b
- Versão: —
- Situação: dia a dia
- Destino: som (uso-do-dia-a-dia.md)

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Silenciar o Playnite no mixer enquanto um jogo roda na transmissão" (`audio.mutePlayniteDuringGame`). No Playnite, deixe marcada a opção **Silenciar quando em segundo plano** (é o caso do defeito). Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`) e o **Mixer de volume** do Windows (clique direito no alto-falante › Abrir o Mixer de volume).

1. [ ] **Dado** a chave ligada e uma transmissão no Playnite em tela cheia, **quando** abrir um jogo, **então** no Mixer o Playnite aparece no mudo e existe o arquivo `%LOCALAPPDATA%\SunshineHelper\playnite-audio-muted.json`.
2. [ ] **Quando** o app trocar a resolução ou o HDR com o jogo aberto, **então** a música do menu **não** volta a tocar por baixo do jogo (o defeito D-MUSICA-TELA).
3. [ ] **Quando** fechar o jogo (voltando ao menu), **então** o mudo sai, a música do menu volta e o arquivo `playnite-audio-muted.json` some. Repita com o jogo aberto e **encerrando a transmissão**: o resultado é o mesmo.
4. [ ] **Dado** o Playnite que **você** deixou no mudo no Mixer antes do jogo, **quando** abrir e fechar o jogo, **então** o app não grava o arquivo e o mudo continua do jeito que você deixou.
5. [ ] **Dado** um jogo aberto e o Playnite mudo pelo app, **quando** encerrar o app à força (Gerenciador de Tarefas), fechar o Playnite e abrir os dois de novo, **então** assim que o Playnite tocar áudio o mudo sai e o arquivo some (anote quanto tempo levou).

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou. No teste pelo cabo (Claude), grave também o log do Moonlight do tablet: `tools	ablet_adb.ps1 logcat` depois do `cleanup` (S-ADB4). Se o Playnite ficar mudo sem o jogo aberto, desfaça pelo Mixer e anote.
