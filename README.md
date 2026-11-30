# SunshineHelper

[![CI](https://github.com/joaovpaes/SunshineHelper/actions/workflows/ci.yml/badge.svg)](https://github.com/joaovpaes/SunshineHelper/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform: Windows](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)

**Per-client display profiles for [Sunshine](https://github.com/LizardByte/Sunshine) game streaming.** Start a stream from your TV, phone, tablet, Steam Deck or another PC, and the host PC switches to the resolution, HDR setting and FPS cap that device needs — then puts everything back the way you had it when the session ends.

A companion to Sunshine and [Moonlight](https://moonlight-stream.org), not a replacement for either. Nothing in them is patched, bundled or reconfigured behind your back.

> **Status:** in development. Test versions (pre-releases) are on the [Releases page](https://github.com/joaovpaes/SunshineHelper/releases); the current one is `v0.1.0-preview.8`. They have **no installer and no code signing yet** (Windows shows a SmartScreen warning). The step-by-step setup is in [docs/preview-como-usar.md](docs/preview-como-usar.md) (Portuguese; it also ships inside the zip as `LEIA-ME.md`).

🇧🇷 **[Leia em português](#português)**

---

## The problem

Your monitor and the device you stream to rarely want the same thing. A 4K TV wants 3840×2160 with HDR on. A phone is happier with 1080p and an FPS cap that keeps the battery alive. Sitting back down at the PC afterwards, you want neither.

Changing the resolution, toggling HDR and setting an FPS cap by hand before every session gets old fast — and forgetting to undo it leaves your desk setup wrong until you notice, which is usually halfway through something else.

## What it does

- **Notices when a stream starts**, through a single Sunshine Prep Command that calls a small helper. No polling, no guessing.
- **Identifies which device connected**, by the client name Sunshine reports.
- **Applies that device's profile:** screen resolution, HDR on or off, and an FPS cap through [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/). Each setting can follow what the client asked for, be pinned to a fixed value, or be left alone.
- **Puts everything back when the session ends** — and also after a crash, or after the PC reboots mid-session. The previous state is written to disk before anything is changed, so there is always a way back.
- **Gamepad overlay** *(in the test versions since `v0.1.0-preview.7`)*: hold L3 + R3 during a stream to open a panel on the right of the screen, driven only by the controller. It has **Restore now** (puts resolution, HDR and FPS cap back without ending the stream), **Profiles** and **Adjustments** (switch profile or change resolution, HDR and FPS cap on the fly, with the way back to before the stream always kept; *in `preview.19`:* **X** saves what you changed by hand into the profile in use, after a question) and **Shortcuts** (sends keyboard shortcuts such as Alt + Tab to the game; you create and edit them on the app's Shortcuts screen). The **Controller** screen records your own combo (the LT and RT triggers can be part of it), changes the hold time and turns the overlay or the focus switch on and off. **Combos per profile and recording from the overlay** *(in `preview.15`)*: a profile can have its own combo to open the overlay or to close the game (useful when the device's own controller already uses the same buttons, like Select + Y on a phone), set on the **Profiles** screen; and the overlay's new **Controller** entry records both combos with the same controller that moves through the overlay (a new overlay combo is only kept after you hold it once). The overlay tries to take the focus firmly, and you can tick **Pause the game while the overlay is open** (off by default; in `preview.8`) to freeze the game's picture and sound until it closes, for games that keep reading the controller in the background; games that run as administrator pause too, through the same permission as closing them. **Windows** *(in `preview.16`)* lists the open windows like Alt+Tab: **A** brings one to the front, **X** asks it to close (any window but Windows, Sunshine, this app and the launcher; asks first) and **Y** ends its program (only what the close-game combo would end; asks first).
- **Close the game with the controller** *(in the test versions since `v0.1.0-preview.6`; off by default)*: hold Select + Y for 5 s during a stream and the app asks the game in front to close (like clicking its X); hold again within 15 s to end it. It never closes Windows, Sunshine, this app, your launcher or anything that was open before the stream. Games that run as administrator also work after a one-time permission (Windows asks to confirm) on the **General** screen.

## What it does not do

- It does not modify, patch, fork or bundle Sunshine or Moonlight.
- It does not change your Sunshine configuration without asking.
- It does not change your monitor's refresh rate. Ever.
- It does not stream anything itself — Sunshine still does all the streaming.

## Setup you have to do

The app does not set these up for you:

1. **Sunshine log level:** set the minimum log level to **Debug** in Sunshine (Configuration > General) and restart Sunshine. The app reads the log to notice disconnects; the Dashboard warns if the level is too low.
2. **Sunshine log path:** in the app's **General** screen, point to your `sunshine.log`.
3. **Prep Commands:** in Sunshine, under your app's **Command Preparations**, add `SunshineHelper.Trigger.exe start` (Do) and `SunshineHelper.Trigger.exe end` (Undo).
4. **The app must be open before the stream starts** (the helper gives up after 2 s). Turn on *Start with Windows* in the **General** screen to have it start minimized in the tray.
5. **FPS cap:** RTSS must be running, and the Profiles screen offers a one-time **Repair** button (Windows asks for confirmation once) so the app can write RTSS's profile file.
6. **Resolutions above your monitor's (Super Resolution):** the app only asks Windows for the resolution, so the GPU driver has to offer it. On AMD, turn on **Virtual Super Resolution (VSR)** in AMD Software: Adrenalin Edition; on NVIDIA, enable **DSR** factors in the NVIDIA Control Panel. If the driver does not offer the resolution, the app logs the refusal and the stream goes on without it.
7. **Gamepad overlay:** it is on by default and only reads an Xbox 360-style controller, so keep Sunshine's `gamepad` option at `x360`. If a device's own controller uses the same buttons as a combo, give that profile its own combo on the **Profiles** screen. Pausing the game while it is open is optional (off by default): tick it on the **Controller** screen. For games that run as administrator, use the **General** screen's **Allow closing administrator games** (or **Update**, if it was already allowed in an older version).
8. **Close the game with the controller (optional, off by default):** in **General**, turn the option on, fill in your launcher's process name in the list of programs to close, and keep Sunshine's `gamepad` option at `x360` (a PlayStation-style virtual pad is not read). For games that run as administrator, click **Allow closing administrator games** once.

## Known limits

- **Sunshine's own monitor problems are not covered.** The app does not turn on, wake up or switch a monitor: it only changes resolution, HDR and FPS cap on the **primary** monitor and restores them. If Sunshine needs the monitor to stay on or active during a stream, that is up to Sunshine and Windows.
- **A monitor without HDR cannot use the HDR option.** The app refuses to turn HDR on, says so in the Dashboard and in `app.log`, and the stream goes on without HDR. Leave the profile's HDR as "leave as is" for that monitor.
- Refresh rate is never changed, and only the primary monitor is handled.
- The overlay and the combos only work with an Xbox 360-style controller (`gamepad` = `x360` in Sunshine); the PlayStation-style virtual controller is not read yet.
- **While the overlay is open the game below may keep receiving the controller** (some games read it in the background, even when the overlay is in front). Pausing the game stops that, but online games can drop the connection and some anti-cheat does not allow it. Windows sometimes refuses to give the overlay the focus (2 of 6 openings in the first PC test, before the firmer focus). Over a game that runs as administrator it always refuses; since `preview.19`, with the permission on the General screen, the administrator task brings the overlay to the front.
- The combo's buttons also reach the game and the launcher at the moment you press them (in Playnite, R3 opens the filters); the LT and RT triggers rarely do anything in menus.
- A test version that saves `settings.json` before the one with combos per profile drops the profiles' own combos when it saves (it does not know the field). Use the new one on every PC that shares the file.
- Keyboard shortcuts do not reach a game that runs as administrator, and in exclusive full screen the overlay may not show on the stream (use windowed full screen). On the Windows screen, administrator programs opened outside the stream can only be brought to the front.
- Games that run as administrator are only closed by the combo after you click **Allow closing administrator games** (a copy of `SunshineHelper.Trigger.exe` goes to Program Files and a scheduled task is created; Windows asks once). It only closes games that Sunshine started and that have a window; child processes without a window are not ended.
- Test versions have no installer and no code signing, and were tested only on Windows 11 with Sunshine for Windows, RTSS 7.3.x and Playnite.

## Works with

Any client [Moonlight](https://moonlight-stream.org) runs on: Android and Android TV, iOS and tvOS, Windows, macOS and Linux, Steam Deck, smart TVs, Raspberry Pi and others. Profiles are per client and set up by you, so the app is not tied to a fixed list of device types. The TV and phone in these docs are simply the devices used in the author's own testing.

## How it works

1. A single Sunshine Prep Command runs `SunshineHelper.Trigger.exe`, which tells the app a session is starting. The helper always exits successfully, so a problem on this side can never stop your stream.
2. The app matches the connecting client to a profile, writes down everything it is about to change, and applies the profile.
3. The Sunshine log is read as a second source, which is what catches a disconnect or a resumed session — Sunshine runs no command for either.
4. When the session ends, the saved state is restored. If the app or the PC died first, it is restored at the next startup instead.

The design decisions behind this live in [`docs/adr/`](docs/adr/).

## Requirements

- Windows 10 22H2 or Windows 11, x64.
- [Sunshine](https://github.com/LizardByte/Sunshine) on the host PC and [Moonlight](https://moonlight-stream.org) on the device you stream from. Neither is distributed with this project.
- [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/) 7.3.7 or newer, for the FPS cap.
- An AMD, NVIDIA or Intel GPU.

The installer (planned) will check for Sunshine before it installs anything. If it is not there, the installation stops and points you to Sunshine's own download page, and a dedicated tutorial covers how to configure Sunshine to work with SunshineHelper.

## Already working (test versions)

Profiles per device, resolution, HDR and FPS cap with restore, a Devices screen (devices that have connected), a Log screen, start with Windows, interface in English and Portuguese, and closing the launcher at the end of a session ([Playnite](https://playnite.link) first, because it is what the author uses; other launchers are a goal for later).

The controller combo to close the game, including games that run as administrator, is in the test versions since `v0.1.0-preview.6`. The overlay (Restore now, Profiles, Adjustments and Shortcuts, plus the Controller and Shortcuts screens and switching profile mid-session) is in `v0.1.0-preview.7`, and the optional pause of the game and the LT and RT triggers in combos are in `v0.1.0-preview.8`. The game's name as Playnite shows it (an optional Playnite extension, installed from the General screen) is in `v0.1.0-preview.18`. Combos per profile and recording the combos from the overlay are in `v0.1.0-preview.15`; the Windows screen is in `v0.1.0-preview.16`; saving adjustments to the profile and the overlay taking the front over administrator games are in `v0.1.0-preview.19`.

## Planned

- Installer (`SunshineHelper-vX.Y.Z-setup.exe`) and code signing, with `SHA256SUMS.txt`.
- Gamepad overlay: reading PlayStation-style virtual controllers. Restore now, Profiles, Adjustments, Windows, Shortcuts and Controller already exist in the test versions.
- Update notice and, later, automatic update.

## Related projects

- [Sunshine](https://github.com/LizardByte/Sunshine) — the self-hosted game stream host this is built around.
- [Moonlight](https://moonlight-stream.org) — the client side.
- [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/) — RivaTuner Statistics Server, used for the FPS cap.

## Contributing

Issues and pull requests are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under the [MIT License](LICENSE).

---

## Português

**Perfis de tela por aparelho para transmissões com o [Sunshine](https://github.com/LizardByte/Sunshine).** Você começa a transmitir para a TV, o celular, o tablet, o Steam Deck ou outro PC, e o PC de origem muda para a resolução, o HDR e o limite de FPS daquele aparelho — e devolve tudo como estava quando a sessão termina.

É um complemento ao Sunshine e ao [Moonlight](https://moonlight-stream.org), não um substituto para nenhum dos dois. Nada neles é alterado, embutido ou reconfigurado sem você saber.

> **Situação:** em desenvolvimento. Há versões de testes (pré-lançamentos) na [página de Releases](https://github.com/joaovpaes/SunshineHelper/releases); a atual é a `v0.1.0-preview.8`. Elas **ainda não têm instalador nem assinatura de código** (o Windows mostra o aviso do SmartScreen). O passo a passo está em [docs/preview-como-usar.md](docs/preview-como-usar.md), que também vai dentro do zip como `LEIA-ME.md`.

### O problema

Seu monitor e o aparelho para onde você transmite quase nunca querem a mesma coisa. Uma TV 4K quer 3840×2160 com HDR ligado. Um celular se dá melhor com 1080p e um limite de FPS que poupe a bateria. E quando você volta a sentar no PC, não quer nenhum dos dois.

Mudar a resolução, ligar e desligar o HDR e ajustar o limite de FPS na mão antes de cada sessão cansa rápido — e esquecer de desfazer deixa o PC errado até você perceber, normalmente no meio de outra coisa.

### O que ele faz

- **Percebe quando a transmissão começa**, por um único Prep Command do Sunshine que chama um auxiliar pequeno. Sem ficar vigiando, sem adivinhação.
- **Identifica qual aparelho conectou**, pelo nome do cliente que o Sunshine informa.
- **Aplica o perfil daquele aparelho:** resolução, HDR ligado ou desligado e limite de FPS pelo [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/). Cada item pode seguir o que o cliente pediu, ficar num valor fixo, ou não ser mexido.
- **Devolve tudo ao fim da sessão** — e também depois de uma queda do app ou de um reinício do PC no meio. O estado anterior vai para o disco antes de qualquer mudança, então sempre existe caminho de volta.
- **Overlay pelo controle** *(nas versões de testes desde a `v0.1.0-preview.7`)*: segure L3 + R3 durante a transmissão para abrir uma faixa na direita da tela, controlada só pelo controle. Ela tem **Restaurar agora** (devolve resolução, HDR e limite de FPS sem encerrar a transmissão), **Perfis** e **Ajustes** (trocar de perfil ou mudar resolução, HDR e limite de FPS na hora, sempre com a volta para antes da transmissão garantida; *na `preview.19`:* o **X** salva no perfil em uso o que você mudou à mão, depois de uma pergunta) e **Atalhos** (envia atalhos de teclado, como Alt + Tab, para o jogo; você cria e edita na tela Atalhos do app). A tela **Controle** grava o seu combo (os gatilhos LT e RT podem fazer parte dele), muda o tempo de segurar e liga ou desliga o overlay e a troca de foco. **Combos por perfil e gravação pelo overlay** *(na `preview.15`)*: um perfil pode ter o seu combo para abrir o overlay ou para fechar o jogo (útil quando o controle do próprio aparelho já usa os mesmos botões, como Select + Y no celular), definido na tela **Perfis**; e a nova entrada **Controle** do overlay grava os dois combos com o mesmo controle que navega pelo overlay (um combo novo do overlay só é mantido depois de você segurá-lo uma vez). O overlay tenta pegar o foco com firmeza, e você pode marcar **Pausar o jogo enquanto o overlay está aberto** (desligado de fábrica; na `preview.8`) para congelar a imagem e o som do jogo até ele fechar, útil para jogos que continuam lendo o controle em segundo plano; jogos que rodam como administrador também pausam, pela mesma permissão de fechá-los. **Janelas** *(na `preview.16`)* lista as janelas abertas como o Alt+Tab: **A** traz uma à frente, **X** pede para fechar (qualquer janela, menos Windows, Sunshine, este app e o launcher; pergunta antes) e **Y** finaliza o programa (só o que o combo de fechar o jogo finalizaria; pergunta antes).
- **Fechar o jogo pelo controle** *(nas versões de testes desde a `v0.1.0-preview.6`; desligado de fábrica)*: segure Select + Y por 5 s durante a transmissão e o app pede ao jogo que está na frente para fechar (como clicar no X); segure de novo em até 15 s para encerrá-lo. Nunca fecha o Windows, o Sunshine, este app, o launcher nem o que já estava aberto antes da transmissão. Jogos que rodam como administrador também fecham, depois de uma permissão única (o Windows pede confirmação) na tela **Geral**.

### O que ele não faz

- Não altera, corrige, bifurca nem distribui o Sunshine ou o Moonlight.
- Não muda a sua configuração do Sunshine sem pedir.
- Não muda a taxa de atualização do monitor. Nunca.
- Não transmite nada por conta própria — quem transmite continua sendo o Sunshine.

### O que você precisa configurar

O app não faz estas configurações por você:

1. **Nível de log do Sunshine:** coloque o nível mínimo em **Debug** no Sunshine (Configuration > General) e reinicie o Sunshine. O app lê o log para perceber desconexões; o Painel avisa se o nível estiver baixo.
2. **Caminho do log do Sunshine:** na tela **Geral** do app, aponte o seu `sunshine.log`.
3. **Prep Commands:** no Sunshine, em **Command Preparations** do seu app, adicione `SunshineHelper.Trigger.exe start` (Do) e `SunshineHelper.Trigger.exe end` (Undo).
4. **O app precisa estar aberto antes da transmissão** (o auxiliar desiste em 2 s). Ligue **Iniciar com o Windows** na tela **Geral** para ele abrir minimizado na bandeja.
5. **Limite de FPS:** o RTSS precisa estar aberto, e a tela Perfis tem um botão **Reparar** (o Windows pede confirmação uma vez) para o app poder gravar o arquivo de perfil do RTSS.
6. **Resolução maior que a do monitor (Super Resolução):** o app só pede a resolução ao Windows, então o driver da placa precisa oferecê-la. Na AMD, ligue o **Virtual Super Resolution (VSR)** no AMD Software: Adrenalin Edition; na NVIDIA, ative os fatores do **DSR** no Painel de Controle da NVIDIA. Se o driver não oferecer a resolução, o app registra a recusa e a transmissão segue sem ela.
7. **Overlay pelo controle:** vem ligado e só lê controle no estilo Xbox 360, então deixe a opção `gamepad` do Sunshine em `x360`. Se o controle do próprio aparelho usa os mesmos botões de um combo, dê àquele perfil um combo próprio na tela **Perfis**. Pausar o jogo enquanto ele está aberto é opcional (desligado de fábrica): marque na tela **Controle**. Para jogos que rodam como administrador, use **Permitir fechar jogos de administrador** na tela **Geral** (ou **Atualizar**, se já estava permitido numa versão antiga).
8. **Fechar o jogo pelo controle (opcional, desligado de fábrica):** na tela **Geral**, ligue a opção, preencha o nome do processo do seu launcher na lista de programas a fechar e deixe a opção `gamepad` do Sunshine em `x360` (o controle virtual estilo PlayStation não é lido). Para jogos que rodam como administrador, clique uma vez em **Permitir fechar jogos de administrador**.

### Limites conhecidos

- **Problemas do próprio Sunshine com o monitor não são cobertos.** O app não liga, não acorda nem troca o monitor: ele só muda resolução, HDR e limite de FPS do monitor **principal** e devolve tudo. Se o Sunshine precisa que o monitor fique ligado ou ativo durante a transmissão, isso é do Sunshine e do Windows.
- **Monitor sem HDR não usa a opção de HDR.** O app se recusa a ligar o HDR, avisa no Painel e no `app.log`, e a transmissão segue sem HDR. Deixe o HDR do perfil em "Deixar como está" nesse monitor.
- A taxa de atualização nunca é mudada, e só o monitor principal é tratado.
- O overlay e os combos só funcionam com controle no estilo Xbox 360 (`gamepad` = `x360` no Sunshine); o virtual estilo PlayStation ainda não é lido.
- **Com o overlay aberto, o jogo de baixo pode continuar recebendo o controle** (alguns jogos o leem em segundo plano, mesmo com o overlay na frente). Pausar o jogo resolve, mas jogos online podem cair e alguns jogos com anticheat não deixam. O Windows às vezes recusa dar o foco ao overlay (2 de 6 aberturas no primeiro teste no PC, antes do foco mais firme). Sobre um jogo que roda como administrador ele sempre recusa; desde a `preview.19`, com a permissão da tela Geral, a tarefa de administrador traz o overlay para a frente.
- Os botões do combo também chegam ao jogo e ao launcher no instante em que você aperta (no Playnite, R3 abre os filtros); os gatilhos LT e RT quase nunca fazem algo em menus.
- Uma versão de testes anterior à dos combos por perfil, ao salvar o `settings.json`, apaga os combos próprios dos perfis (ela não conhece o campo). Use a nova em todo PC que compartilha o arquivo.
- Os atalhos de teclado não chegam a um jogo aberto como administrador, e em tela cheia exclusiva o overlay pode não aparecer na transmissão (use a tela cheia em janela). Na tela Janelas, programas de administrador abertos fora da transmissão só podem ser trazidos à frente.
- Jogos que rodam como administrador só são fechados pelo combo depois de **Permitir fechar jogos de administrador** (uma cópia do `SunshineHelper.Trigger.exe` vai para Arquivos de Programas e uma tarefa agendada é criada; o Windows pede confirmação uma vez). Só fecha jogos abertos pelo Sunshine e com janela; processos filhos sem janela não são encerrados.
- As versões de testes não têm instalador nem assinatura de código, e foram testadas só em Windows 11 com o Sunshine para Windows, RTSS 7.3.x e Playnite.

### Funciona com

Qualquer cliente em que o [Moonlight](https://moonlight-stream.org) rode: Android e Android TV, iOS e tvOS, Windows, macOS e Linux, Steam Deck, TVs inteligentes, Raspberry Pi e outros. Os perfis são por cliente e configurados por você, então o app não fica preso a uma lista fixa de tipos de aparelho. A TV e o celular que aparecem nesta documentação são só os aparelhos usados nos testes do autor.

### Como funciona

1. Um único Prep Command do Sunshine roda o `SunshineHelper.Trigger.exe`, que avisa o app que uma sessão está começando. O auxiliar sempre sai com sucesso, então um problema deste lado nunca impede a sua transmissão.
2. O app encontra o perfil do cliente que conectou, anota tudo que vai mudar e aplica o perfil.
3. O log do Sunshine é lido como segunda fonte, e é o que pega uma desconexão ou uma sessão retomada — o Sunshine não roda comando nenhum nesses dois casos.
4. No fim da sessão o estado salvo é restaurado. Se o app ou o PC caiu antes, a restauração acontece na próxima inicialização.

As decisões de projeto estão em [`docs/adr/`](docs/adr/).

### Requisitos

- Windows 10 22H2 ou Windows 11, x64.
- [Sunshine](https://github.com/LizardByte/Sunshine) no PC de origem e [Moonlight](https://moonlight-stream.org) no aparelho de onde você transmite. Nenhum dos dois é distribuído por este projeto.
- [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/) 7.3.7 ou superior, para o limite de FPS.
- Placa de vídeo AMD, NVIDIA ou Intel.

O instalador (planejado) vai verificar se o Sunshine está presente antes de instalar qualquer coisa. Se não achar, a instalação é interrompida e aponta para a página oficial do Sunshine, e há um tutorial próprio de como configurar o Sunshine para funcionar com o SunshineHelper.

### Já funciona (versões de testes)

Perfis por aparelho, resolução, HDR e limite de FPS com restauração, tela Dispositivos (aparelhos que já conectaram), tela Log, iniciar com o Windows, interface em português e inglês e fechamento do launcher ao fim da sessão (o [Playnite](https://playnite.link) vem primeiro, por ser o que o autor usa; outros launchers são objetivo futuro).

O combo do controle para fechar o jogo, inclusive jogos que rodam como administrador, está nas versões de testes desde a `v0.1.0-preview.6`. O overlay (Restaurar agora, Perfis, Ajustes e Atalhos, mais as telas Controle e Atalhos e a troca de perfil no meio da sessão) está na `v0.1.0-preview.7`, e a pausa opcional do jogo e os gatilhos LT e RT nos combos estão na `v0.1.0-preview.8`. O nome do jogo como o Playnite mostra (uma extensão opcional do Playnite, instalada pela tela Geral) está na `v0.1.0-preview.18`. Combos por perfil e a gravação dos combos pelo overlay estão na `v0.1.0-preview.15`; a tela Janelas está na `v0.1.0-preview.16`; salvar o ajuste no perfil e o overlay pegar a frente sobre jogos de administrador estão na `v0.1.0-preview.19`.

### Planejado

- Instalador (`SunshineHelper-vX.Y.Z-setup.exe`) e assinatura de código, com `SHA256SUMS.txt`.
- Overlay pelo controle: leitura de controles virtuais estilo PlayStation. Restaurar agora, Perfis, Ajustes, Janelas, Atalhos e Controle já existem nas versões de testes.
- Aviso de versão nova e, depois, atualização automática.

### Contribuir

Issues e pull requests são bem-vindos — veja o [CONTRIBUTING.md](CONTRIBUTING.md). Licença [MIT](LICENSE).
