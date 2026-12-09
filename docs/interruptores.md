# Interruptores de recurso

Uma linha por chave de `features` no `settings.json` (regras na skill `sh-padroes-codigo`). Tipo: `lançamento` (removida
depois) ou `permanente` (preferência do usuário). Estado: desligada, ligada ou removida. A infraestrutura é a PC3; chave nova: acrescente a linha aqui e o item em `FeatureCatalog`.

| chave | tipo | o que liga | criada em | remover até | estado |
|---|---|---|---|---|---|
| `overlay.freezeFirst` | lançamento | Q2: o app acha o jogo pelo Playnite (PID da extensão, árvore de processos, janela da frente); Q2b congela antes de mostrar o overlay; Q2c torna a pausa obrigatória (ADR 0029); Q3a confirma o foco em 100 e 300 ms; Q3b congela também o Playnite (launcher) junto com o jogo (ADR 0030) | 0.1.0-preview.25 | primeira versão estável seguinte à preview que a ligar | desligada |
| `launcher.restartOpenPlaynite` | lançamento | F-7: o porteiro (`SunshineHelper.LaunchWait.exe`) pede `--shutdown` ao Playnite de tela cheia já aberto, sem jogo rodando e sem o modo comum aberto, e o reabre como filho dele, para o combo de fechar aceitar a linhagem do jogo de administrador (ADR 0062, adendo 8) | 0.1.0-preview.25 | primeira versão estável seguinte à preview que a ligar | desligada |
| `audio.mutePlayniteDuringGame` | lançamento | Q4: o app silencia o Playnite no mixer do Windows só com jogo aberto na transmissão e tira o mudo ao fechar o jogo ou no fim da transmissão; mudo da própria pessoa nunca é tocado (ADR 0063) | 0.1.0-preview.25 | primeira versão estável seguinte à preview que a ligar | desligada |
| `diagnostics.markProblem` | lançamento | T3b: item "Marcar problema" na bandeja e no overlay; guarda 2 min do log, a foto do monitor principal e o jogo atual em `diagnosticos\problemas` e escreve uma linha em `problemas.log` (ADR 0037) | 0.1.0-preview.25 | primeira versão estável seguinte à preview que a ligar | desligada |
| `session.closeGameOnQuit` | lançamento | M35: no "Sair do Jogo" do Moonlight, o app pede (como clicar no X) para o jogo que o Playnite abriu durante a transmissão fechar; nunca encerra à força (ADR 0016, adendo 9) | 0.1.0-preview.26 | primeira versão estável seguinte à preview que a ligar | desligada |
| `diagnostics.eventIds` | lançamento | M19a: cada linha do `app.log` com código de evento (`área#2001: mensagem`); o relatório da sessão acha os eventos pelo código e, sem ele, pela frase antiga (ADR 0044, adendo de 2026-12-09) | 0.1.0-preview.27 | primeira versão estável seguinte à preview que a ligar | desligada |
| `overlay.inputThread` | lançamento | Q5b: o overlay lê o controle numa thread própria (a cada ~4 ms) em vez de no quadro da tela; um toque curto não se perde se um quadro demorar | 0.1.0-preview.26 | primeira versão estável seguinte à preview que a ligar | desligada |
