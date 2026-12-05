# Ajuste fino por jogo e por aparelho

> O SunshineHelper cuida do PC e da sessão de transmissão. **Ele não configura os seus jogos.** Cada jogo, cada PC,
> cada aparelho e cada configuração do Moonlight e do Sunshine são diferentes: espere configurar e testar cada
> combinação. Isso é uma decisão do projeto (ADR 0052), não um defeito a corrigir.

## Por que não é automático

O PC é muito configurável: cada jogo tem as suas opções (resolução, qualidade, geração de quadros, HDR, áudio) e cada
aparelho tem tela, rede e áudio diferentes. Automatizar o melhor ajuste por jogo e por aparelho exigiria um esforço de
engenharia que o projeto não vai assumir. Em vez disso, o SunshineHelper entrega os controles e este guia.

## O que o SunshineHelper faz por você

- Aplica o **perfil do aparelho** ao começar a transmissão (resolução, HDR, limite de FPS pelo RTSS, monitores) e
  **desfaz tudo no fim**.
- Deixa você **mudar ao vivo pelo controle** (overlay › Ajustes) e **salvar no perfil** (botão X).
- Congela o jogo, esconde o Windows nas transições e restaura o PC se algo falhar.

## O que fica com você

| Onde | O que ajustar |
|---|---|
| **No jogo** | Resolução, qualidade gráfica, geração de quadros e upscaler, HDR do jogo, dispositivo e canais de áudio |
| **No cliente (Moonlight)** | Resolução, taxa de quadros, taxa de transmissão (bitrate), codec de vídeo, HDR, som surround; as opções variam por cliente |
| **No SunshineHelper** | O perfil do aparelho: resolução, HDR, limite de FPS, monitores |
| **No Sunshine** | Só se a imagem ou o som não ficarem bons; veja a documentação oficial do Sunshine |

## Exemplo real (o setup do autor)

| | Jogando no PC | Transmitindo para a TV |
|---|---|---|
| Tela | Monitor QHD, 180 Hz, com HDR (normalmente desligado) | TV 75" 4K, 60 Hz, com VRR, Dolby Vision e Dolby Atmos; soundbar 3.1 com Dolby Atmos |
| Cliente | — | Moonlight no Xbox: resolução do cliente 4K 60 Hz, taxa de transmissão de cerca de 80 Mbps, HDR ligado (o app só suporta HDR10) e áudio surround 5.1 |
| Limite de FPS (RTSS) | 171 fps | 60 fps, aplicado pelo perfil do SunshineHelper |
| No jogo | Quase tudo no máximo, com geração de quadros quando existe | Resolução em 4K e geração de quadros desligada |
| Áudio | Fones de ouvido (às vezes caixas estéreo) | Soundbar, em surround 5.1 |

PC do autor: Core i5-14600KF, Radeon RX 9070 XT, 32 GB de RAM (2800 MT/s).

Por que ele faz assim:

- Limita a 60 fps pelo RTSS, em vez de trocar a frequência do monitor, para ter bom ritmo de quadros (frame pacing) na TV.
- Desliga a geração de quadros na transmissão: com o FPS limitado, o resultado fica ruim.
- A TV e a soundbar suportam mais (Dolby Vision e Atmos) do que o Moonlight no Xbox usa (HDR10 e 5.1): o limite está
  no cliente.

Isso é o que funcionou para esse conjunto. O seu pode pedir outros valores.

## Roteiro de ajuste (cerca de 10 minutos por aparelho)

1. **Anote o que o aparelho suporta:** resolução e Hz da tela, HDR (e qual), canais de áudio e rede (Wi-Fi 5 GHz ou cabo).
2. **No SunshineHelper**, confira o perfil do aparelho: resolução, HDR e limite de FPS. Regra prática do autor: limitar
   o FPS ao Hz da tela do aparelho.
3. **No Moonlight**, escolha resolução, taxa de quadros e taxa de transmissão que a rede aguente; ligue HDR e surround
   só se o aparelho suportar.
4. **Abra um jogo de teste.** No jogo, confira resolução, qualidade, geração de quadros (com o FPS limitado ela costuma
   piorar: teste com ela desligada), HDR do jogo e áudio.
5. **Jogue 10 minutos** e observe imagem, fluidez, resposta dos comandos e som.
6. **Se algo ficar ruim, mude uma coisa de cada vez** e teste de novo (tabela abaixo).
7. **Anote o que deu certo** para esse aparelho e esse jogo: o SunshineHelper não guarda ajustes de jogo.

## Se algo não ficar bom

| Sintoma | Onde olhar primeiro |
|---|---|
| Imagem com blocos ou borrada | Taxa de transmissão e resolução no Moonlight; rede (cabo ou Wi-Fi 5 GHz) |
| Travadinhas, mesmo com FPS alto | Limite de FPS do perfil (igual ao Hz do aparelho); geração de quadros no jogo |
| Cores lavadas ou escuras | HDR do perfil e do jogo: os dois ligados ou os dois desligados |
| Sem som surround | Canais de áudio no jogo e no Moonlight |
| O jogo abre na tela errada | Perfil de monitores (assistente › Monitores) |

# Per-game and per-device tuning

> SunshineHelper looks after the PC and the streaming session. **It does not configure your games.** Every game, PC,
> client device, and Moonlight and Sunshine setup is different: expect to configure and test each combination. This is
> a project decision (ADR 0052), not a defect to fix.

## Why it is not automatic

A PC is highly configurable: each game has its own options (resolution, quality, frame generation, HDR, audio) and each
device has a different screen, network and audio. Automating the best settings per game and per device would take
engineering effort the project will not spend. Instead, SunshineHelper gives you the controls and this guide.

## What SunshineHelper does for you

- Applies the **device profile** when streaming starts (resolution, HDR, FPS cap through RTSS, monitors) and **undoes
  everything at the end**.
- Lets you **change settings live from the gamepad** (overlay › Settings) and **save them to the profile** (X button).
- Freezes the game, hides Windows during transitions, and restores the PC if something fails.

## What is up to you

| Where | What to adjust |
|---|---|
| **In the game** | Resolution, graphics quality, frame generation and upscaler, in-game HDR, audio device and channels |
| **In the client (Moonlight)** | Resolution, frame rate, bitrate, video codec, HDR, surround sound; options vary by client |
| **In SunshineHelper** | The device profile: resolution, HDR, FPS cap, monitors |
| **In Sunshine** | Only if image or sound are not good enough; see Sunshine's official documentation |

## Real example (the author's setup)

| | Playing on the PC | Streaming to the TV |
|---|---|---|
| Screen | QHD monitor, 180 Hz, with HDR (usually off) | 75" 4K TV, 60 Hz, with VRR, Dolby Vision and Dolby Atmos; 3.1 soundbar with Dolby Atmos |
| Client | — | Moonlight on Xbox: client resolution 4K 60 Hz, bitrate of about 80 Mbps, HDR on (the app only supports HDR10) and 5.1 surround audio |
| FPS cap (RTSS) | 171 fps | 60 fps, applied by the SunshineHelper profile |
| In the game | Almost everything maxed, with frame generation when available | Resolution set to 4K and frame generation off |
| Audio | Headphones (sometimes stereo speakers) | Soundbar, 5.1 surround |

Author's PC: Core i5-14600KF, Radeon RX 9070 XT, 32 GB RAM (2800 MT/s).

Why the author does it this way:

- Caps at 60 fps through RTSS, instead of switching the monitor's refresh rate, for good frame pacing on the TV.
- Turns frame generation off while streaming: with the FPS capped, the result looks bad.
- The TV and soundbar support more (Dolby Vision and Atmos) than Moonlight on Xbox uses (HDR10 and 5.1): the limit is
  in the client.

This is what worked for that combination. Yours may need different values.

## Tuning routine (about 10 minutes per device)

1. **Write down what the device supports:** screen resolution and Hz, HDR (and which kind), audio channels and network
   (5 GHz Wi-Fi or wired).
2. **In SunshineHelper**, check the device profile: resolution, HDR and FPS cap. Author's rule of thumb: cap the FPS at
   the device screen's Hz.
3. **In Moonlight**, pick the resolution, frame rate and bitrate your network can handle; turn on HDR and surround only
   if the device supports them.
4. **Open a test game.** In the game, check resolution, quality, frame generation (with a capped FPS it tends to look
   worse: try it off), in-game HDR and audio.
5. **Play for 10 minutes** and watch image, smoothness, input response and sound.
6. **If something looks bad, change one thing at a time** and test again (table below).
7. **Write down what worked** for that device and game: SunshineHelper does not store per-game settings.

## If something does not look right

| Symptom | Where to look first |
|---|---|
| Blocky or blurry image | Bitrate and resolution in Moonlight; network (wired or 5 GHz Wi-Fi) |
| Stutter even with high FPS | The profile's FPS cap (same as the device's Hz); frame generation in the game |
| Washed-out or dark colors | HDR in the profile and in the game: both on or both off |
| No surround sound | Audio channels in the game and in Moonlight |
| The game opens on the wrong screen | Monitor profile (wizard › Monitors) |
