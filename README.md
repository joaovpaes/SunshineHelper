# Game Streaming Helper

[![CI](https://github.com/joaovpaes/GameStreamingHelper/actions/workflows/ci.yml/badge.svg)](https://github.com/joaovpaes/GameStreamingHelper/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform: Windows](https://img.shields.io/badge/platform-Windows%2011-0078D6)

**A console layer for [Sunshine](https://github.com/LizardByte/Sunshine) + [Moonlight](https://moonlight-stream.org) (official), on Windows.** Control the whole PC from the gamepad during a stream — open an overlay, close or pause the game, restore the screen — and let the host switch to the resolution, HDR setting and FPS cap each device needs, then put everything back the way you had it when the session ends.

**One app instead of a set of separate scripts.** It puts the PC back the way it was even after a crash, and closes the game from the gamepad, including one that runs as administrator (after a one-time permission). Your games start from Playnite, so it is not tied to a single store (tested so far with Steam and the Xbox app).

Until `v0.2.0-rc.1` the app was called **SunshineHelper**. It is an independent project, a companion to Sunshine and Moonlight, not a replacement for either. Nothing in them is patched, bundled or reconfigured behind your back.

> **Status:** the latest stable version is on the [Releases page](https://github.com/joaovpaes/GameStreamingHelper/releases). It has **no installer and no code signing yet** (Windows shows a SmartScreen warning). Start with the **[wiki](https://github.com/joaovpaes/GameStreamingHelper/wiki)**: [installation](https://github.com/joaovpaes/GameStreamingHelper/wiki/Install-and-first-steps), [overlay](https://github.com/joaovpaes/GameStreamingHelper/wiki/Profiles-and-overlay), [troubleshooting](https://github.com/joaovpaes/GameStreamingHelper/wiki/Troubleshooting-and-FAQ) and a [10-minute test](https://github.com/joaovpaes/GameStreamingHelper/wiki/10-minute-test) if you want to help.

🇧🇷 **[Leia em português](#português)**

---

## What Game Streaming Helper does — and what it doesn't

Game Streaming Helper looks after **the PC and the streaming session**: display resolution, HDR, frame-rate cap (through
RTSS), the virtual controller, an on-screen overlay for the gamepad, and putting everything back afterwards.

It does **not** configure your games. Every PC game has its own settings, and every PC, client device, Moonlight setup
and Sunshine setup has different capabilities. Expect to **configure and test each combination** once:

- **The game:** resolution, graphics quality, frame generation / upscalers, in-game HDR, audio device and channels.
- **The client (Moonlight):** resolution, frame rate, bitrate, video codec, HDR, surround sound (options vary by client).
- **Game Streaming Helper:** the profile for that device (resolution, HDR, FPS cap).
- **Sunshine itself:** only if image or sound are not good enough.

Automating per-game tuning is **out of scope by design**. Game Streaming Helper gives you the controls (a profile per device
and an overlay to change it from the couch) and a guide: [Tuning guide](docs/ajuste-por-jogo.md).

**A real example (the author's setup).** A PC with a QHD 180 Hz HDR monitor (FPS capped at 171 in RTSS, games at max
settings with frame generation when available) streamed to a 4K 60 Hz TV through Moonlight on Xbox (4K 60 Hz, about
80 Mbps, HDR10, 5.1 audio). For every game the author sets 4K, lets the Game Streaming Helper profile cap the stream at
60 FPS for good frame pacing, and turns frame generation off, because it looks bad when FPS is capped. Your setup will
need its own testing.

## Tested devices

The author tests on six devices (details and method in [docs/matriz-dispositivos.md](docs/matriz-dispositivos.md)):

| Device | Moonlight client | Connection | Author's result |
|---|---|---|---|
| Xbox Series X | Moonlight Xbox (community build) | Wired | Perfect (main device) |
| Samsung Galaxy S25 Ultra (also DeX) | Moonlight Android | Wi-Fi | Perfect |
| Ryzen 5 laptop (two screens) | Moonlight PC | Wi-Fi | Perfect |
| Redmi tablet | Moonlight Android | Wi-Fi | Perfect |
| Google TV (TCL 75P755), client on the TV | Moonlight Android | Wi-Fi | Input latency and unstable image; cause not confirmed (device or client) |
| Fire TV Stick 4K | Moonlight Android | Wi-Fi | Input latency and unstable image; cause not confirmed (device or client) |

Controllers used: Xbox Series, Xbox Elite Series 2 and GameSir X5 Lite (phone).

Games and launchers: tested with games that need no launcher (normal user and administrator), the Microsoft Store (Xbox app) and Steam. GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io and HoYoPlay are predicted from public information, not tested. Online multiplayer with anti-cheat is not tested yet.

These are one person's observations, not guarantees. The Xbox client is a community build, not an official Moonlight
app: Game Streaming Helper is tested with it but does not promise support for problems that only happen in that client.

## Scope and goals

**Vision:** a console layer for people who want to stay on the official Sunshine and Moonlight, on Windows. It complements Sunshine; it does not replace it. Decision record: [ADR 0065](docs/adr/0065-visao-e-objetivos-ate-a-primeira-versao-estavel.md).

**Goals, in priority order:**

1. **Easy, stable setup with consistent streaming** *(priority)*: a fresh PC ready in under 15 minutes without editing files; the real monitor comes back on its own after a drop; a physical monitor kept on, with RTSS as the limiter and no change to the refresh rate, aims for regular frame pacing at 60, 90 and 120 fps (measured on a 180 Hz monitor with one game: 120 fps is regular with FreeSync on and uneven with it off; 60 and 90 are regular either way).
2. **Control the whole PC from the gamepad** *(the differentiator)*: close the game (even one running as administrator), pause, restore. Resolution, HDR and FPS cap are not the differentiator — other Sunshine forks already have them.
3. **Reach users:** a public release, a repositioned README, and 2 or 3 outside testers.
4. **Trust and collaboration:** a code-signing path, SBOM and build provenance attestation, and a way in for contributors.

*Not yet validated:* the demand for controlling the PC from the gamepad. It is being checked with testers.

**Inside the scope:** Windows as the host PC; official Sunshine and Moonlight (clients on any system); Playnite as the interface (the stores stay behind it); a physical monitor plus RTSS as the base; a virtual monitor as the user's choice, built after the base is solid.

**Outside the scope, for lack of capacity — not on principle:** Linux as the host PC, other launchers as the interface, and forks (Apollo, Vibepollo) as the server. Any of these can be revisited if a contributor offers to own the area (code, tests and upkeep).

**Upstream first:** if Sunshine starts solving something Game Streaming Helper works around, that feature is switched off and then removed.

**How the scope evolves:** with evidence of use (test or usage reports, results from testers, changes in Sunshine, Playnite or Windows, or a contributor who owns an area), not on impulse. Path: current work → public release → 2 or 3 outside testers → scope review with their reports.

## The problem

Your monitor and the device you stream to rarely want the same thing. A 4K TV wants 3840×2160 with HDR on. A phone is happier with 1080p and an FPS cap that keeps the battery alive. Sitting back down at the PC afterwards, you want neither.

Changing the resolution, toggling HDR and setting an FPS cap by hand before every session gets old fast — and forgetting to undo it leaves your desk setup wrong until you notice, which is usually halfway through something else.

## What it does

- **Notices when a stream starts**, through a single Sunshine Prep Command that calls a small helper. No polling, no guessing.
- **Identifies which device connected**, by the client name Sunshine reports.
- **Applies that device's profile:** screen resolution, HDR on or off, and an FPS cap through [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/), the only frame limiter used. Each setting can follow what the client asked for, be pinned to a fixed value, or be left alone.
- **Puts everything back when the session ends** — and also after a crash, or after the PC reboots mid-session. The previous state is written to disk before anything is changed, so there is always a way back.
- **Gamepad overlay:** hold L3 + R3 during a stream to open a panel on the left of the screen, driven only by the controller. The game is frozen (picture and sound) while it is open. LB and RB switch between its tabs: **Home** (back to Playnite, close the game, end the session), **Profiles** (switch at once, or create a profile for this device), **Settings and features** (resolution, HDR, FPS cap, RTSS telemetry and the mouse, always with the way back to before the stream; **X** saves to the profile what you changed by hand), **Windows** (bring a window to the front, ask it to close or end its program), **Shortcuts** (sends keys such as Alt + Tab to the game), **Controller** (records the combos, for every profile or only this one) and **Problem** (**Restore now**, a desktop mode to fix an error, and a diagnostics report).
- **Close the game with the controller** *(off by default)*: hold View (Select) + Y for 5 s during a stream and the app asks the game in front to close (like clicking its X); hold again within 15 s to end it. It never closes Windows, Sunshine, this app, your launcher or anything that was open before the stream. Games that run as administrator also work after a one-time permission (Windows asks to confirm) on the **General** screen.

## What it does not do

- It does not modify, patch, fork or bundle Sunshine or Moonlight.
- It does not change your Sunshine configuration without asking.
- It does not change your monitor's refresh rate. Ever.
- It does not stream anything itself — Sunshine still does all the streaming.

## Setup you have to do

The app does not set these up for you:

1. **Sunshine log level:** set the minimum log level to **Debug** in Sunshine (Configuration > General) and restart Sunshine. The app reads the log to notice disconnects; the Dashboard warns if the level is too low.
2. **Sunshine log path:** in the app's **General** screen, point to your `sunshine.log`.
3. **Prep Commands:** in Sunshine, edit the app that opens [Playnite](https://playnite.link) and, under **Command Preparations**, add `GameStreamingHelper.Trigger.exe start` (Do) and `GameStreamingHelper.Trigger.exe end` (Undo). Add them to that app only: without them, streaming another Sunshine app does not trigger Game Streaming Helper.
   Recommended: use `GameStreamingHelper.LaunchWait.exe` as the app's command, so that closing Playnite ends the stream even when it was already open ([how](https://github.com/joaovpaes/GameStreamingHelper/wiki/Install-and-first-steps#step-3-set-up-sunshine)). Hiding the mouse, the taskbar and the desktop, ending the session from the overlay and the desktop mode only work with it. To uninstall, put the Playnite path back.
4. **The app must be open before the stream starts** (the helper gives up after 2 s). Turn on *Start with Windows* in the **General** screen to have it start minimized in the tray.
5. **FPS cap:** RTSS must be running, and the Profiles screen offers a one-time **Repair** button (Windows asks for confirmation once) so the app can write RTSS's profile file.
6. **Resolutions above your monitor's (Super Resolution):** the app only asks Windows for the resolution, so the GPU driver has to offer it. On AMD, turn on **Virtual Super Resolution (VSR)** in AMD Software: Adrenalin Edition; on NVIDIA, enable **DSR** factors in the NVIDIA Control Panel. If the driver does not offer the resolution, the app logs the refusal and the stream goes on without it.
7. **Gamepad overlay:** it is on by default and only reads an Xbox 360-style controller made by ViGEmBus, so in Sunshine (Configuration > Input) keep `gamepad` at `x360` and `gamepad_driver` at `vigembus`; the Dashboard says what is missing. If a device's own controller uses the same buttons as a combo, give that profile its own combo on the **Profiles** screen. To freeze games that run as administrator, use the **General** screen's **Allow closing administrator games** (or **Update**, if it was already allowed in an older version).
8. **Close the game with the controller (optional, off by default):** in **General**, turn the option on. For games that run as administrator, click **Allow closing administrator games** once.
9. **Your games (recommended, not required):** before streaming, install each game from its store, open it once on the PC and set it to **borderless window**, with your PC monitor's refresh rate if it offers one in that mode. The app also works with exclusive full screen, but the picture may flicker when the resolution changes ([details](docs/ajuste-por-jogo.md#recommended-get-the-game-ready-before-you-stream)). To bring your libraries, covers and a theme into Playnite, see the [Playnite guide](docs/guia-playnite.md#complete-your-playnite).

## Known limits

- **Sunshine's own monitor problems are not covered.** The app does not turn on, wake up or switch a monitor: it only changes resolution, HDR and FPS cap on the **primary** monitor and restores them. If Sunshine needs the monitor to stay on or active during a stream, that is up to Sunshine and Windows.
- **A monitor without HDR cannot use the HDR option.** The app refuses to turn HDR on, says so in the Dashboard and in `app.log`, and the stream goes on without HDR. Leave the profile's HDR as "leave as is" for that monitor.
- **The video driver decides which resolutions exist.** If it refuses one (some tablet sizes, such as 2000 x 1200), the app cannot set it, and the resolution stays as it was before the stream (when you switch profiles from the overlay, it says why). Pick another resolution in the profile.
- Refresh rate is never changed. Support for multiple monitors is planned; until then only the primary monitor is handled.
- Per-game and per-device tuning is up to you: see "What Game Streaming Helper does — and what it doesn't" and the [tuning guide](docs/ajuste-por-jogo.md).
- The overlay and the combos only work with an Xbox 360-style controller made by ViGEmBus (`gamepad` = `x360` and `gamepad_driver` = `vigembus` in Sunshine); the PlayStation-style virtual controller is not read yet.
- **Freezing the game has limits.** The overlay always freezes the game, but online games can drop the connection and some anti-cheat does not allow it (you can list exceptions). A game that is not frozen may keep receiving the controller behind the overlay. Over a game that runs as administrator, freezing it and bringing the overlay to the front need the permission on the General screen.
- The combo's buttons also reach the game and the launcher at the moment you press them (in Playnite, R3 opens the filters); the LT and RT triggers rarely do anything in menus.
- A test version that saves `settings.json` before the one with combos per profile drops the profiles' own combos when it saves (it does not know the field). Use the new one on every PC that shares the file.
- Keyboard shortcuts do not reach a game that runs as administrator, and in exclusive full screen the overlay may not show on the stream (use windowed full screen). On the Windows screen, administrator programs opened outside the stream can only be brought to the front.
- Games that run as administrator are only closed by the combo after you click **Allow closing administrator games** (a copy of `GameStreamingHelper.Elevated.exe` goes to Program Files and a scheduled task is created; Windows asks once). It only closes games that Sunshine started and that have a window; child processes without a window are not ended.
- The app has no installer and no code signing, and was tested only on Windows 11 with Sunshine for Windows, RTSS 7.3.x and Playnite.

## Works with

Any client [Moonlight](https://moonlight-stream.org) runs on: Android and Android TV, iOS and tvOS, Windows, macOS and Linux, Steam Deck, smart TVs, Raspberry Pi and others. Profiles are per client and set up by you, so the app is not tied to a fixed list of device types. The TV and phone in these docs are simply the devices used in the author's own testing.

## How it works

1. A single Sunshine Prep Command runs `GameStreamingHelper.Trigger.exe`, which tells the app a session is starting. The helper always exits successfully, so a problem on this side can never stop your stream.
2. The app matches the connecting client to a profile, writes down everything it is about to change, and applies the profile.
3. The Sunshine log is read as a second source, which is what catches a disconnect or a resumed session — Sunshine runs no command for either.
4. When the session ends, the saved state is restored. If the app or the PC died first, it is restored at the next startup instead.

The design decisions behind this live in [`docs/adr/`](docs/adr/).

## Requirements

Hardware requirements are Sunshine's. Game Streaming Helper is developed and tested only on the latest Windows 11 release;
older Windows versions are not supported. Checked against the official documentation on 2026-12-05.

| Item | Requirement | Required by |
|---|---|---|
| Operating system | Windows 11 x64, latest version and build (developed and tested on Windows 11 26H2, build 26300.10251). Windows 10, older Windows 11 builds and Arm64 are not supported | Game Streaming Helper (supported platform) |
| GPU | AMD with VCE 1.0 or newer; Intel Skylake or newer with Quick Sync; NVIDIA with NVENC (see Sunshine's 4K and HDR suggestions) | Sunshine |
| CPU and memory | Ryzen 3 or Core i3; 4 GB RAM | Sunshine |
| Network | 5 GHz (802.11ac) on host and client; wired recommended for 4K | Sunshine |
| Client device | A Moonlight client (official: PC, Android, iOS and Apple TV, ChromeOS, Embedded; also tested: Moonlight Xbox, community build) | Moonlight |
| Game library | Playnite (needs .NET Framework 4.6.2 or newer, already part of Windows 11) | Playnite |
| Virtual controller | ViGEmBus 1.22 | Sunshine (Xbox 360 pad) |
| FPS cap (recommended) | RTSS 7.3.7 or newer | FPS cap feature |
| Game Streaming Helper itself | Nothing extra: the .NET runtime ships inside the installer; one administrator prompt during setup | — |

Only the primary monitor is handled for now. Optional features that need an extra driver (such as the planned
virtual monitor) will say so where you turn them on.

## Already working

Profiles per device, resolution, HDR and FPS cap with restore, a Devices screen (devices that have connected), a Log screen, start with Windows, interface in English and Portuguese, and closing the launcher at the end of a session ([Playnite](https://playnite.link) is the only supported launcher).

In `v0.1.0`: all of the above, the overlay with profiles, adjustments, shortcuts, windows and combos per profile, closing and pausing the game (including games that run as administrator), and the game's name as Playnite shows it. In `v0.2.0`: the new look of the app and the overlay, transition screens over Windows, **End session**, the desktop mode, creating a profile from the overlay, the RTSS telemetry and mouse rows, opening the game stores silently, and hiding the mouse, the taskbar and the desktop during the stream.

## Planned

- Installer (`GameStreamingHelper-vX.Y.Z-setup.exe`) and code signing, with `SHA256SUMS.txt`.
- Complete setup: the installation checks and prepares the dependencies and their settings (it stops and points to Sunshine's download page if Sunshine is missing).
- Virtual monitor as the user's choice, built without priority, after the physical-monitor + RTSS experience is solid.
- Gamepad overlay: reading PlayStation-style virtual controllers. Restore now, Profiles, Adjustments, Windows, Shortcuts and Controller already exist.
- Update notice and, later, automatic update.

## Code signing policy

Today's versions are **not signed**. Signing through the SignPath Foundation is planned
([ADR 0047](docs/adr/0047-assinatura-gratuita-signpath.md)) and depends on the project being accepted. Once it is,
releases are signed under this policy:

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- **Committers and reviewers:** [joaovpaes](https://github.com/joaovpaes). Changes from anyone else come in as pull
  requests and are reviewed by the maintainer before they are merged.
- **Approvers:** [joaovpaes](https://github.com/joaovpaes). Every signing request is approved by hand.
- **Privacy:** this program will not transfer any information to other networked systems unless specifically requested
  by the user or the person installing or operating it. It has no telemetry. The app installed by
  `Setup.exe` asks GitHub once a day whether a new version is out, and sends nothing about you or the PC. The diagnostic package is a local file,
  and you decide whether to share it.

## Uninstall

There is no installer, so removing the app is manual:

1. If you turned them on, in the **General** screen: untick *Start with Windows*, and click **Remove** for the
   administrator-games permission and for the Playnite extension.
2. Quit the app from the tray (**Exit**).
3. In Sunshine, delete the two `GameStreamingHelper.Trigger.exe` commands from **Command Preparations** (and the optional
   ones that open the app, if you added them).
4. Delete the app folder and `%LOCALAPPDATA%\GameStreamingHelper` (settings and logs).
5. If you used the FPS cap **Repair** button: open the properties of RTSS's `Profiles\Global` file, and on the
   **Security** tab remove the entry for your account.

## Related projects

- [Sunshine](https://github.com/LizardByte/Sunshine) — the self-hosted game stream host this is built around.
- [Moonlight](https://moonlight-stream.org) — the client side.
- [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/) — RivaTuner Statistics Server, used for the FPS cap.

## Contributing

Issues and pull requests are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under the [MIT License](LICENSE); the work of others is in [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

---

## Português

**Uma camada de console para o [Sunshine](https://github.com/LizardByte/Sunshine) + [Moonlight](https://moonlight-stream.org) (oficiais), no Windows.** Controle o PC inteiro pelo controle durante a transmissão — abra um overlay, feche ou pause o jogo, restaure a tela — e deixe o PC de origem mudar para a resolução, o HDR e o limite de FPS que cada aparelho precisa, devolvendo tudo como estava quando a sessão termina.

**Um app no lugar de vários scripts separados.** Ele devolve o PC como estava mesmo depois de uma queda e fecha o jogo pelo controle, inclusive um que roda como administrador (depois de uma permissão, dada uma vez só). Os jogos abrem pelo Playnite, então ele não fica preso a uma loja só (testado até agora com a Steam e o app Xbox).

Até a `v0.2.0-rc.1` o app se chamava **SunshineHelper**. É um projeto independente, um complemento ao Sunshine e ao Moonlight, não um substituto para nenhum dos dois. Nada neles é alterado, embutido ou reconfigurado sem você saber.

> **Situação:** a versão estável mais nova está na [página de Releases](https://github.com/joaovpaes/GameStreamingHelper/releases). Ela **ainda não tem instalador nem assinatura de código** (o Windows mostra o aviso do SmartScreen). Comece pela **[wiki](https://github.com/joaovpaes/GameStreamingHelper/wiki/Comece-aqui)**: [instalação](https://github.com/joaovpaes/GameStreamingHelper/wiki/Instalar-e-primeiros-passos), [overlay](https://github.com/joaovpaes/GameStreamingHelper/wiki/Perfis-e-overlay), [problemas e perguntas](https://github.com/joaovpaes/GameStreamingHelper/wiki/Problemas-e-perguntas) e um [teste de 10 minutos](https://github.com/joaovpaes/GameStreamingHelper/wiki/Teste-de-10-minutos), se você quiser ajudar. O guia completo é o [docs/preview-como-usar.md](docs/preview-como-usar.md), que também vai dentro do zip como `LEIA-ME.md`.

### O que o Game Streaming Helper faz — e o que não faz

O Game Streaming Helper cuida **do PC e da sessão de transmissão**: resolução da tela, HDR, limite de FPS (pelo RTSS),
controle virtual, um overlay pelo controle e a volta de tudo ao normal no fim.

Ele **não** configura os seus jogos. Todo jogo de PC tem opções próprias, e cada PC, aparelho, configuração do
Moonlight e do Sunshine tem capacidades diferentes. Espere **configurar e testar cada combinação** uma vez:

- **No jogo:** resolução, qualidade gráfica, geração de quadros e upscalers, HDR do jogo, dispositivo e canais de áudio.
- **No cliente (Moonlight):** resolução, taxa de quadros, taxa de transmissão, codec de vídeo, HDR, som surround (as
  opções variam por cliente).
- **No Game Streaming Helper:** o perfil do aparelho (resolução, HDR, limite de FPS).
- **No próprio Sunshine:** só se a imagem ou o som não ficarem bons.

Automatizar o ajuste por jogo está **fora do escopo, por decisão do projeto**. O Game Streaming Helper entrega os controles
(um perfil por aparelho e um overlay para mudar do sofá) e um guia: [Guia de ajuste](docs/ajuste-por-jogo.md).

**Um exemplo real (o setup do autor).** Um PC com monitor QHD 180 Hz com HDR (FPS travado em 171 no RTSS, jogos no
máximo e com geração de quadros quando existe) transmitido para uma TV 4K 60 Hz pelo Moonlight no Xbox (4K 60 Hz,
cerca de 80 Mbps, HDR10, áudio 5.1). Em cada jogo, o autor coloca 4K, deixa o perfil do Game Streaming Helper limitar a
transmissão a 60 FPS para ter bom ritmo de quadros e desliga a geração de quadros, que fica ruim com FPS limitado. O
seu conjunto vai pedir os próprios testes.

### Aparelhos testados

O autor testa em seis aparelhos (detalhes e método em [docs/matriz-dispositivos.md](docs/matriz-dispositivos.md)):

| Aparelho | Cliente Moonlight | Conexão | Resultado do autor |
|---|---|---|---|
| Xbox Series X | Moonlight Xbox (versão da comunidade) | Cabo | Perfeito (aparelho principal) |
| Samsung Galaxy S25 Ultra (também em DeX) | Moonlight Android | Wi-Fi | Perfeito |
| Notebook Ryzen 5 (duas telas) | Moonlight PC | Wi-Fi | Perfeito |
| Tablet Redmi | Moonlight Android | Wi-Fi | Perfeito |
| Google TV (TCL 75P755), cliente na TV | Moonlight Android | Wi-Fi | Latência nos comandos e imagem oscilando; causa não confirmada (aparelho ou cliente) |
| Fire TV Stick 4K | Moonlight Android | Wi-Fi | Latência nos comandos e imagem oscilando; causa não confirmada (aparelho ou cliente) |

Controles usados: Xbox Series, Xbox Elite Series 2 e GameSir X5 Lite (celular).

Jogos e launchers: testado com jogos sem launcher (usuário normal e administrador), a loja da Microsoft (app Xbox) e a Steam. GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay são previstos a partir de informação pública, não testados. Multiplayer online com anticheat ainda não foi testado.

São observações de uma pessoa, não garantias. O cliente do Xbox é uma versão da comunidade, não o app oficial do
Moonlight: o Game Streaming Helper é testado com ele, mas não promete suporte a problemas que só acontecem nesse cliente.

### Escopo e objetivos

**Visão:** uma camada de console para quem quer continuar no Sunshine e no Moonlight oficiais, no Windows. Ela complementa o Sunshine; não o substitui. Registro da decisão: [ADR 0065](docs/adr/0065-visao-e-objetivos-ate-a-primeira-versao-estavel.md).

**Objetivos, em ordem de prioridade:**

1. **Configuração fácil e estável, com transmissão consistente** *(prioridade)*: PC sem configuração pronto em menos de 15 minutos, sem editar arquivos; o monitor real volta sozinho depois de uma queda; monitor físico ligado, com o RTSS como limitador e sem mudar a frequência, busca frame pacing regular em 60, 90 e 120 fps (medido num monitor de 180 Hz com um jogo: 120 fps sai regular com o FreeSync ligado e irregular com ele desligado; 60 e 90 saem regulares nos dois casos).
2. **Controlar o PC inteiro pelo controle** *(o diferencial)*: fechar o jogo (até o que roda como administrador), pausar, restaurar. Resolução, HDR e limite de FPS não são o diferencial: outros forks do Sunshine já têm.
3. **Chegar aos usuários:** versão pública, README reposicionado e 2 ou 3 testadores de fora.
4. **Confiança e colaboração:** caminho de assinatura de código, SBOM e atestado de procedência, e uma porta de entrada para colaboradores.

*Ainda não validado:* a demanda por controlar o PC pelo controle. Ela está sendo conferida com testadores.

**Dentro do escopo:** Windows como PC host; Sunshine e Moonlight oficiais (clientes em qualquer sistema); Playnite como interface (as lojas continuam por trás); monitor físico + RTSS como base; monitor virtual como escolha do usuário, feito depois que a base estiver sólida.

**Fora do escopo, por falta de capacidade — não por princípio:** Linux como PC host, outros launchers como interface e forks (Apollo, Vibepollo) como servidor. Cada um pode ser revisto se surgir colaborador disposto a ser dono da área (código, testes e manutenção).

**Upstream primeiro:** se o Sunshine passar a resolver algo que o Game Streaming Helper contorna, esse recurso é desligado e depois removido.

**Como o escopo evolui:** com evidência de uso (relatos de teste ou de uso, resultado de testadores, mudança no Sunshine, no Playnite ou no Windows, ou colaborador que seja dono de uma área), não por impulso. Caminho: trabalho atual → versão pública → 2 ou 3 testadores de fora → revisão do escopo com os relatos.

### O problema

Seu monitor e o aparelho para onde você transmite quase nunca querem a mesma coisa. Uma TV 4K quer 3840×2160 com HDR ligado. Um celular se dá melhor com 1080p e um limite de FPS que poupe a bateria. E quando você volta a sentar no PC, não quer nenhum dos dois.

Mudar a resolução, ligar e desligar o HDR e ajustar o limite de FPS na mão antes de cada sessão cansa rápido — e esquecer de desfazer deixa o PC errado até você perceber, normalmente no meio de outra coisa.

### O que ele faz

- **Percebe quando a transmissão começa**, por um único Prep Command do Sunshine que chama um auxiliar pequeno. Sem ficar vigiando, sem adivinhação.
- **Identifica qual aparelho conectou**, pelo nome do cliente que o Sunshine informa.
- **Aplica o perfil daquele aparelho:** resolução, HDR ligado ou desligado e limite de FPS pelo [RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/), o único limitador usado. Cada item pode seguir o que o cliente pediu, ficar num valor fixo, ou não ser mexido.
- **Devolve tudo ao fim da sessão** — e também depois de uma queda do app ou de um reinício do PC no meio. O estado anterior vai para o disco antes de qualquer mudança, então sempre existe caminho de volta.
- **Overlay pelo controle:** segure L3 + R3 durante a transmissão para abrir um painel na esquerda da tela, controlado só pelo controle. O jogo fica congelado (imagem e som) enquanto ele está aberto. LB e RB trocam de aba: **Início** (voltar ao Playnite, fechar o jogo, encerrar a sessão), **Perfis** (trocar na hora ou criar um perfil para este aparelho), **Ajustes e recursos** (resolução, HDR, limite de FPS, telemetria do RTSS e mouse, sempre com a volta para antes da transmissão garantida; o **X** salva no perfil o que você mudou à mão), **Janelas** (trazer uma janela à frente, pedir para fechar ou finalizar o programa), **Atalhos** (envia teclas ao jogo, como Alt + Tab), **Controle** (grava os combos, para todos os perfis ou só para este) e **Problema** (**Restaurar agora**, um modo desktop para corrigir um erro e o relatório de diagnóstico).
- **Fechar o jogo pelo controle** *(desligado de fábrica)*: segure View (Select) + Y por 5 s durante a transmissão e o app pede ao jogo que está na frente para fechar (como clicar no X); segure de novo em até 15 s para encerrá-lo. Nunca fecha o Windows, o Sunshine, este app, o launcher nem o que já estava aberto antes da transmissão. Jogos que rodam como administrador também fecham, depois de uma permissão única (o Windows pede confirmação) na tela **Geral**.

### O que ele não faz

- Não altera, corrige, bifurca nem distribui o Sunshine ou o Moonlight.
- Não muda a sua configuração do Sunshine sem pedir.
- Não muda a taxa de atualização do monitor. Nunca.
- Não transmite nada por conta própria — quem transmite continua sendo o Sunshine.

### O que você precisa configurar

O app não faz estas configurações por você:

1. **Nível de log do Sunshine:** coloque o nível mínimo em **Debug** no Sunshine (Configuration > General) e reinicie o Sunshine. O app lê o log para perceber desconexões; o Painel avisa se o nível estiver baixo.
2. **Caminho do log do Sunshine:** na tela **Geral** do app, aponte o seu `sunshine.log`.
3. **Prep Commands:** no Sunshine, edite o app que abre o [Playnite](https://playnite.link) e, em **Command Preparations**, adicione `GameStreamingHelper.Trigger.exe start` (Do) e `GameStreamingHelper.Trigger.exe end` (Undo). Coloque os comandos só nesse app: sem eles, a transmissão de outro app do Sunshine não aciona o Game Streaming Helper.
   Recomendado: use o `GameStreamingHelper.LaunchWait.exe` (o porteiro) como comando do app, para fechar o Playnite encerrar a transmissão mesmo quando ele já estava aberto ([como fazer](docs/preview-como-usar.md#fechar-o-playnite-encerra-a-transmissão-porteiro-opcional)). Esconder o mouse, a barra de tarefas e a área de trabalho, encerrar a sessão pelo overlay e o modo desktop só funcionam com ele. Para desinstalar, recoloque o caminho do Playnite.
4. **O app precisa estar aberto antes da transmissão** (o auxiliar desiste em 2 s). Ligue **Iniciar com o Windows** na tela **Geral** para ele abrir minimizado na bandeja.
5. **Limite de FPS:** o RTSS precisa estar aberto, e a tela Perfis tem um botão **Reparar** (o Windows pede confirmação uma vez) para o app poder gravar o arquivo de perfil do RTSS.
6. **Resolução maior que a do monitor (Super Resolução):** o app só pede a resolução ao Windows, então o driver da placa precisa oferecê-la. Na AMD, ligue o **Virtual Super Resolution (VSR)** no AMD Software: Adrenalin Edition; na NVIDIA, ative os fatores do **DSR** no Painel de Controle da NVIDIA. Se o driver não oferecer a resolução, o app registra a recusa e a transmissão segue sem ela.
7. **Overlay pelo controle:** vem ligado e só lê um controle no estilo Xbox 360 criado pelo ViGEmBus; no Sunshine (Configuration > Input), deixe `gamepad` em `x360` e `gamepad_driver` em `vigembus`. O Painel diz o que falta. Se o controle do próprio aparelho usa os mesmos botões de um combo, dê àquele perfil um combo próprio na tela **Perfis**. Para congelar jogos que rodam como administrador, use **Permitir fechar jogos de administrador** na tela **Geral** (ou **Atualizar**, se já estava permitido numa versão antiga).
8. **Fechar o jogo pelo controle (opcional, desligado de fábrica):** ligue a opção na tela **Geral**. Para jogos que rodam como administrador, clique uma vez em **Permitir fechar jogos de administrador**.
9. **Os seus jogos (recomendado, não obrigatório):** antes de transmitir, instale cada jogo pela loja dele, abra-o uma vez no PC e deixe-o em **janela sem borda**, com a frequência (Hz) do monitor do PC se ele oferecer essa opção nesse modo. O app também funciona em tela cheia exclusiva, mas a imagem pode piscar quando a resolução muda ([detalhes](docs/ajuste-por-jogo.md#recomendado-prepare-o-jogo-antes-de-transmitir)). Para levar suas bibliotecas, capas e um tema ao Playnite, veja o [guia do Playnite](docs/guia-playnite.md).

### Limites conhecidos

- **Problemas do próprio Sunshine com o monitor não são cobertos.** O app não liga, não acorda nem troca o monitor: ele só muda resolução, HDR e limite de FPS do monitor **principal** e devolve tudo. Se o Sunshine precisa que o monitor fique ligado ou ativo durante a transmissão, isso é do Sunshine e do Windows.
- **Monitor sem HDR não usa a opção de HDR.** O app se recusa a ligar o HDR, avisa no Painel e no `app.log`, e a transmissão segue sem HDR. Deixe o HDR do perfil em "Deixar como está" nesse monitor.
- **É o driver de vídeo que decide quais resoluções existem.** Se ele recusar uma (alguns tamanhos de tablet, como 2000 x 1200), o app não consegue aplicá-la, e a resolução fica como era antes da transmissão (ao trocar de perfil pelo overlay, ele explica o motivo). Escolha outra resolução no perfil.
- A taxa de atualização nunca é mudada. Vários monitores estão planejados; até lá, só o principal é tratado.
- O ajuste por jogo e por aparelho é com você: veja "O que o Game Streaming Helper faz — e o que não faz" e o [guia de ajuste](docs/ajuste-por-jogo.md).
- O overlay e os combos só funcionam com um controle no estilo Xbox 360 criado pelo ViGEmBus (`gamepad` = `x360` e `gamepad_driver` = `vigembus` no Sunshine); o virtual estilo PlayStation ainda não é lido.
- **Congelar o jogo tem limites.** O overlay sempre congela o jogo, mas jogos online podem cair e alguns com anticheat não deixam (dá para listar exceções). Um jogo que não foi congelado pode continuar recebendo o controle atrás do overlay. Sobre um jogo que roda como administrador, congelá-lo e trazer o overlay para a frente dependem da permissão da tela Geral.
- Os botões do combo também chegam ao jogo e ao launcher no instante em que você aperta (no Playnite, R3 abre os filtros); os gatilhos LT e RT quase nunca fazem algo em menus.
- Uma versão de testes anterior à dos combos por perfil, ao salvar o `settings.json`, apaga os combos próprios dos perfis (ela não conhece o campo). Use a nova em todo PC que compartilha o arquivo.
- Os atalhos de teclado não chegam a um jogo aberto como administrador, e em tela cheia exclusiva o overlay pode não aparecer na transmissão (use a tela cheia em janela). Na tela Janelas, programas de administrador abertos fora da transmissão só podem ser trazidos à frente.
- Jogos que rodam como administrador só são fechados pelo combo depois de **Permitir fechar jogos de administrador** (uma cópia do `GameStreamingHelper.Elevated.exe` vai para Arquivos de Programas e uma tarefa agendada é criada; o Windows pede confirmação uma vez). Só fecha jogos abertos pelo Sunshine e com janela; processos filhos sem janela não são encerrados.
- O app não tem instalador nem assinatura de código, e foi testado só em Windows 11 com o Sunshine para Windows, RTSS 7.3.x e Playnite.

### Funciona com

Qualquer cliente em que o [Moonlight](https://moonlight-stream.org) rode: Android e Android TV, iOS e tvOS, Windows, macOS e Linux, Steam Deck, TVs inteligentes, Raspberry Pi e outros. Os perfis são por cliente e configurados por você, então o app não fica preso a uma lista fixa de tipos de aparelho. A TV e o celular que aparecem nesta documentação são só os aparelhos usados nos testes do autor.

### Como funciona

1. Um único Prep Command do Sunshine roda o `GameStreamingHelper.Trigger.exe`, que avisa o app que uma sessão está começando. O auxiliar sempre sai com sucesso, então um problema deste lado nunca impede a sua transmissão.
2. O app encontra o perfil do cliente que conectou, anota tudo que vai mudar e aplica o perfil.
3. O log do Sunshine é lido como segunda fonte, e é o que pega uma desconexão ou uma sessão retomada — o Sunshine não roda comando nenhum nesses dois casos.
4. No fim da sessão o estado salvo é restaurado. Se o app ou o PC caiu antes, a restauração acontece na próxima inicialização.

As decisões de projeto estão em [`docs/adr/`](docs/adr/).

### Pré-requisitos

Os requisitos de hardware são os do Sunshine. O Game Streaming Helper é desenvolvido e testado só na versão mais recente do
Windows 11; versões anteriores do Windows não são suportadas. Conferido na documentação oficial em 05/12/2026.

| Item | Requisito | Quem exige |
|---|---|---|
| Sistema | Windows 11 x64, versão e build mais recentes (desenvolvido e testado no Windows 11 26H2, build 26300.10251). Windows 10, builds antigas do Windows 11 e Arm64 não são suportados | Game Streaming Helper (plataforma suportada) |
| Placa de vídeo | AMD com VCE 1.0 ou mais nova; Intel Skylake ou mais nova com Quick Sync; NVIDIA com NVENC (veja as sugestões do Sunshine para 4K e HDR) | Sunshine |
| Processador e memória | Ryzen 3 ou Core i3; 4 GB de RAM | Sunshine |
| Rede | 5 GHz (802.11ac) no PC e no aparelho; cabo recomendado para 4K | Sunshine |
| Aparelho | Um cliente Moonlight (oficial: PC, Android, iOS e Apple TV, ChromeOS, Embedded; também testado: Moonlight Xbox, da comunidade) | Moonlight |
| Biblioteca de jogos | Playnite (precisa do .NET Framework 4.6.2 ou mais novo, que já vem no Windows 11) | Playnite |
| Controle virtual | ViGEmBus 1.22 | Sunshine (controle Xbox 360) |
| Limite de FPS (recomendado) | RTSS 7.3.7 ou mais novo | Recurso de limite de FPS |
| O próprio Game Streaming Helper | Nada a mais: o runtime do .NET vem no instalador; um pedido de administrador na instalação | — |

Por enquanto, só o monitor principal é tratado. Recursos opcionais que pedem um driver a mais (como o futuro monitor
virtual) vão avisar isso onde você os liga.

### Já funciona

Perfis por aparelho, resolução, HDR e limite de FPS com restauração, tela Dispositivos (aparelhos que já conectaram), tela Log, iniciar com o Windows, interface em português e inglês e fechamento do launcher ao fim da sessão (o [Playnite](https://playnite.link) é o único launcher suportado).

Na `v0.1.0`: tudo isso, o overlay com perfis, ajustes, atalhos, janelas e combos por perfil, fechar e pausar o jogo (inclusive jogos de administrador) e o nome do jogo como o Playnite mostra. Na `v0.2.0`: o visual novo do app e do overlay, telas de transição sobre o Windows, **Encerrar sessão**, o modo desktop, criar um perfil pelo overlay, as linhas de telemetria do RTSS e do mouse, abrir as lojas de jogos em silêncio e esconder o mouse, a barra de tarefas e a área de trabalho durante a transmissão.

### Planejado

- Instalador (`GameStreamingHelper-vX.Y.Z-setup.exe`) e assinatura de código, com `SHA256SUMS.txt`.
- Instalação completa: confere e prepara as dependências e as configurações delas (se faltar o Sunshine, para e aponta a página de download dele).
- Monitor virtual como escolha do usuário, feito sem prioridade, depois que a experiência com monitor físico + RTSS estiver sólida.
- Overlay pelo controle: leitura de controles virtuais estilo PlayStation. Restaurar agora, Perfis, Ajustes, Janelas, Atalhos e Controle já existem.
- Aviso de versão nova e, depois, atualização automática.

### Política de assinatura de código (code signing policy)

As versões de hoje **não são assinadas**. A assinatura pela SignPath Foundation está planejada
([ADR 0047](docs/adr/0047-assinatura-gratuita-signpath.md)) e depende de o projeto ser aceito. Depois disso, as versões
são assinadas sob esta política (frase oficial, em inglês):

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- **Quem altera e revisa o código:** [joaovpaes](https://github.com/joaovpaes). Mudanças de outras pessoas chegam como
  pull request e são revisadas por quem mantém o projeto antes de entrar.
- **Quem aprova a assinatura:** [joaovpaes](https://github.com/joaovpaes). Cada pedido é aprovado à mão.
- **Privacidade:** o programa não envia nenhuma informação a outros sistemas na rede, a não ser que você ou quem o
  instala ou opera peça isso. Não há telemetria. O app instalado pelo `Setup.exe` pergunta ao GitHub, uma vez por
  dia, se saiu uma versão nova, sem mandar nada sobre você ou o PC. O pacote de diagnóstico é um arquivo local, e você decide se o
  compartilha.

### Desinstalar

O app não tem instalador; a remoção é manual. O passo a passo está em
[docs/preview-como-usar.md](docs/preview-como-usar.md#desinstalar).

### Contribuir

Issues e pull requests são bem-vindos — veja o [CONTRIBUTING.md](CONTRIBUTING.md). Licença [MIT](LICENSE); o que é de outros autores está em [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).
