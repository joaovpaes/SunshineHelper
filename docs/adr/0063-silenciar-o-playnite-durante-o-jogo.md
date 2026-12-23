# 0063. Silenciar o Playnite pelo mixer do Windows enquanto um jogo roda na transmissão (Q4, M9)

- Status: aceita
- Data: 2026-12-06

## Contexto

A música do Playnite em tela cheia volta a tocar por baixo do jogo quando o app troca a resolução ou o HDR
(D-MUSICA-TELA). O adendo 6 do ADR 0022 achou a causa: com a opção **Silenciar quando em segundo plano** marcada, o
Playnite religa a música sem olhar o "mudo" que ele mesmo pôs ao abrir o jogo. O contorno atual depende da pessoa:
desmarcar a opção (guia) e, no 0.2, o assistente desmarcar (E46). Quem não lê o guia continua ouvindo a música, e a
linha de base de 2026-12-03 mantém o Q4 como P0 do 0.1 (`docs/regras/escopo-e-aparelhos.md`).

O adendo 5 do ADR 0022 recusou o mixer do Windows porque "mexe num programa que não é o jogo". Este ADR reabre essa
alternativa: a extensão não resolveu, e o mixer é um meio oficial do Windows (Core Audio), não mexe no código nem nos
arquivos do Playnite (P5).

Fato usado: a extensão (ADR 0022) grava `%LOCALAPPDATA%\SunshineHelper\playnite-game.json` no `OnGameStarted` e o apaga
no `OnGameStopped`.

## Decisão

1. **Quando:** só durante uma transmissão **e** com um jogo aberto pelo Playnite (o arquivo `playnite-game.json`
   existe). Sem jogo, a música do menu fica como a pessoa deixou (experiência de console, P1).
2. **Como:** o app põe no mudo as sessões de áudio do processo `Playnite.FullscreenApp` (e `Playnite.DesktopApp`) pela
   API de sessões do Windows (`IAudioSessionManager2` › `ISimpleAudioVolume.SetMute`). Nada de volume, nada do áudio do
   sistema, nada de outro processo. Sessão de outro usuário ou de outro processo é ignorada.
3. **Escolha da pessoa:** se a sessão do Playnite **já** estava no mudo antes, o app não grava nada e não tira o mudo
   depois. Ele só desfaz o mudo que ele mesmo pôs.
4. **Snapshot (P2):** módulo de ambiente `playnite-audio` no orquestrador (Capture/Apply/Revert):
   - Capture lê o estado atual (sem mudar nada); Apply não silencia no início, só liga a vigia.
   - A vigia observa `playnite-game.json` por evento do sistema de arquivos (sem laço de espera, P13). Jogo abriu:
     grava a nota `playnite-audio-muted.json` **antes** de silenciar; jogo fechou: tira o mudo e apaga a nota.
   - Revert (fim da transmissão, `/end`, queda do app): tira o mudo se a nota existir e apaga a nota.
   - `SurvivesReboot = true`: o Windows guarda o volume e o mudo de cada programa. A nota fica até o mudo ser desfeito.
5. **Recuperação depois de queda:** se o app cai com o Playnite fechado, não há sessão de áudio para desfazer o mudo.
   A nota fica; ao iniciar, ao abrir uma sessão nova e quando o Playnite voltar a tocar áudio (evento de sessão nova
   do Windows), o app desfaz o mudo e apaga a nota. Antes do login não há nada a fazer (o mudo só afeta o Playnite e
   não impede o login); o R3 do ADR 0045 cobre.
6. **Interruptor (PC3):** `audio.mutePlayniteDuringGame`, **desligado** na primeira preview. Desligado, nada muda.
7. **Falha:** erro do Core Audio vira aviso no log e não para a transmissão (ADR 0011). Log sem usuário do Windows (P11).
8. **Custo (P13, ADR 0043):** só eventos; nada roda sem transmissão. O PR mede pelo `tools/medir_processo.ps1`.
9. **Fatias:** Q4a — regra, nota e módulo na Domain/Application com testes, atrás do interruptor; Q4b — adaptador do
   Windows (Core Audio pelo CsWin32), vigia do arquivo e roteiro no AP4 (`docs/testes/q4-silenciar-playnite.md`).
10. Relação com o E46: continua no 0.2. Com a opção desmarcada, o Q4 não atrapalha; os dois convivem.

## Alternativas consideradas

- **Só o contorno do guia (adendo 6):** depende da pessoa ler; o defeito segue para quem não leu. Recusada como única
  defesa.
- **Silenciar o Playnite a transmissão inteira:** mais simples, mas tira a música do menu, parte da experiência de
  console. Recusada.
- **Trazer o E46 para o 0.1:** editar `fullscreenConfig.json` exige fechar o Playnite; mais risco e mais tela. Fica no 0.2.
- **Pausar o processo do Playnite durante o jogo:** já existe no overlay (Q3b) só enquanto ele está aberto; pausar o
  tempo todo travaria a extensão e o porteiro (ADR 0062). Recusada.
- **Laço que verifica o arquivo a cada segundo:** custo contínuo sem necessidade. Recusada.

## Consequências

- O pilar P2 já cita "silenciar": este módulo segue o snapshot e a nota, como o `paused.json` (ADR 0029).
- O adendo 5 do ADR 0022, "Alternativas", fica superado neste ponto: o mixer passa a ser o caminho do app.
- Riscos: o comportamento do mudo guardado pelo Windows é comprovado no PC (P10) antes de ligar o interruptor;
  Playnite que mude o nome do processo deixa o recurso sem efeito (sem dano). Uma versão do Playnite que corrija o
  defeito torna o Q4 desnecessário: aí o interruptor fica desligado e o item sai num marco futuro.
- ROADMAP: Q4 em Q4a e Q4b, ciclo C5.

## Adendo (2026-12-12, decisão do João): E46 retirado do plano

O assistente não vai desmarcar a opção **Silenciar quando em segundo plano** (E46, ideia I12): este módulo, ligado
por padrão e provado no AP4, já cobre o defeito sem mexer em arquivo do Playnite. O item 10 da Decisão e a
alternativa "Trazer o E46 para o 0.1" deixam de valer.

## Adendo (2026-12-23): som novo do Playnite com o jogo aberto

Uma janela do próprio Playnite, atrás do jogo, abre uma sessão de áudio nova (D-JOGO-ABRE-SOZINHO, ADR 0035). O evento
caía na recuperação do item 5 e tirava o mudo no meio do jogo (`app.log` 2026-12-23 00:16:55, `audio#5001`). Com a
transmissão ligada e um jogo aberto, ele agora repõe o mudo e a nota fica; a recuperação do item 5 vale nos outros casos.
