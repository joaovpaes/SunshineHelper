# Matriz de dispositivos de teste

> Resultados **observados pelo autor** no ambiente dele (Windows 11 atual; PC com Core i5-14600KF, Radeon RX 9070 XT e
> 32 GB). Não são garantia: cada PC, aparelho, jogo, Moonlight e Sunshine pede configuração e teste (veja o
> [guia de ajuste](ajuste-por-jogo.md)). Atualizada a cada bateria de teste.

## Rede
Roteador Huawei WS7206 (AX3 Pro, Wi-Fi 6) e 3 satélites mesh Huawei WS8100. Cabeados: o PC e o Xbox. Os demais
aparelhos usam Wi-Fi. A confirmar: satélite de cada aparelho, tipo de ligação dos satélites (cabo ou Wi-Fi) e banda.

## Aparelhos

| ID | Aparelho | Cliente Moonlight (origem) | Conexão | Controle usado | Observado pelo autor |
|---|---|---|---|---|---|
| AP1 | Xbox Series X em TV 4K 60 Hz | Moonlight Xbox (comunidade, beta) | Cabo | CT1 ou CT2 (qual: a confirmar) | Perfeito; aparelho principal |
| AP2 | Samsung Galaxy S25 Ultra (também em DeX) | Moonlight Android (oficial) | Wi-Fi | CT3 (GameSir X5 Lite); CT1 e CT2 no S4 | Perfeito; DeX a testar |
| AP3 | Notebook Ryzen 5, 16 GB, vídeo integrado; telas 1080p e 4K 60 Hz de 32" | Moonlight PC (oficial) | Wi-Fi | CT1 ou CT2 (qual: a confirmar) | Perfeito |
| AP4 | Tablet Redmi (modelo a confirmar) | Moonlight Android (oficial) | Wi-Fi | a confirmar | **Aparelho de teste padrão** (adendo 2 do ADR 0053); perfeito |
| AP5 | TV TCL 75P755 (Google TV), cliente na TV | Moonlight Android/Google TV (oficial; versão a confirmar) | Wi-Fi | CT1 ou CT2 (qual: a confirmar) | Latência nos comandos e imagem oscilando; causa não confirmada |
| AP6 | Fire TV Stick 4K (geração a confirmar) | Moonlight Android (oficial, Fire OS) | Wi-Fi | CT1 ou CT2 (qual: a confirmar) | Latência nos comandos e imagem oscilando; causa não confirmada |

## Controles

| ID | Controle | Quantidade | Uso |
|---|---|---|---|
| CT1 | Xbox Series (padrão) | 3 | Xbox e demais aparelhos |
| CT2 | Xbox Elite Series 2 | 1 | Idem; botões traseiros |
| CT3 | GameSir X5 Lite | 1 | Celular (AP2) |

O combo de fechar o jogo (View + Y) dispara um recurso do CT3; o limite é do controle e foi resolvido trocando o combo no
perfil do celular (View + B). Não há controle PlayStation: giroscópio e touchpad do modo DualShock 4 ficam não testados.

### S4 · controles no AP2 (05/12/2026, v0.1.0-preview.21, JR1)
| Item | Observado (CT1, CT2 e CT3) |
|---|---|
| Como o PC vê o controle | "Controller (XBOX 360 for Windows)" no `joy.cpl` |
| Botões | O autor viu todos responderem |
| Traseiros do CT2 (mapeados no próprio controle) | Funcionaram |
| Resposta no jogo | Nota 4,5 de 5 (sensação, sem medição): na tela do PC, resposta imediata; na tela do celular, atraso muito pequeno, que o autor atribui à transmissão, não ao controle |
| Vibração | Vibrou (gatilhos não distinguidos; o Xbox 360 emulado não vibra neles) |
| Share (CT1 ou CT2) | Nada acende no `joy.cpl` (o Xbox 360 emulado não tem esse botão) |
| Combos LS + RS (overlay) e fechar o jogo | Funcionaram, sem disparar nada do Moonlight nem do controle; combo de fechar do celular: View + B |

## Jogos de referência

| ID | Origem | Privilégio | Anticheat | API gráfica (fonte) | Pasta protegida |
|---|---|---|---|---|---|
| JR1 | Sem launcher (só no Playnite) | Normal | Não | Vulkan (log do jogo) | Não |
| JR2 | Sem launcher (só no Playnite) | Administrador | Não | Vulkan (log do jogo) | Não |
| JR3 | Loja da Microsoft (Xbox Play Anywhere) | Normal | Não | DirectX 12 (pelos arquivos instalados; a confirmar com o jogo aberto) | Sim (`WindowsApps`) |
| JR4 | Steam | Normal | Não | DirectX 12 (pelos arquivos instalados; a confirmar com o jogo aberto) | Não |

Conferido no PC em 05/12/2026 (T7), só por leitura: os quatro instalados. No JR1, o processo do jogo não é o executável
que o Playnite inicia. O JR2 está marcado no Windows para rodar como administrador. No JR3, não há registro de abertura
pelo Playnite nos logs lidos (a confirmar na primeira bateria com ele).

Launchers testados: Steam e app Xbox. Previstos, não testados: GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay. Jogos online com anticheat e multiplayer online: adiados (não testados).

## Linha de base
Em 03/12/2026 o autor já havia usado a versão atual em todos os aparelhos e controles e ela o atendia melhor que a solução
anterior dele. Os defeitos de overlay continuam acontecendo, às vezes: o jogo nem sempre pausa, o Playnite recebe comandos
com o overlay aberto e a música não volta. É observação sem números; as baterias abaixo registram as medidas.

## Resultados por versão

Um bloco por bateria. Cores (o jogo é o ID JR1 a JR4): **verde** = igual ou melhor que o AP1; **amarelo** = diferença perceptível, sem prejuízo ao
jogar; **vermelho** = atrapalha. "Limite do aparelho" quer dizer que é igual **sem** o SunshineHelper.

| Versão | Aparelho | Jogo | Roteiro A | Overlay (jogo pausou · Playnite reagiu · música voltou) | Fps / decodificação / host / frames perdidos | Comandos (1-5) | Imagem (1-5) | Com e sem o app | Conclusão |
|---|---|---|---|---|---|---|---|---|---|
| v0.1.0-preview.21 (05/12/2026) | AP2 (CT1, Xbox Series) | JR1 | Perfil, jogo, overlay e fechar o jogo ok; encerrar pelo celular restaurou tudo; queda do Wi-Fi manteve o perfil (esperado, ADR 0004) | Pausou: sim · Playnite reagiu: não · Música: **voltou a tocar** com o jogo pausado depois de trocar resolução e HDR juntos pelo overlay (alternar para o Playnite e voltar ao jogo parou) | Com o app: 101,49 fps recebidos (igual à telemetria do RTSS; limite 120) · decodificação 4,93 ms · host 8,5/9,2/8,8 ms (mín/máx/média) · 0,00% perdidos · rede 4 ms (variação 0) | 5 | 5 | Mesmo comportamento, no relato do autor. Rodada sem o app conferida no log do Sunshine (18:22 a 18:24, stream 2560x1440, PC em 3840x2160 HDR, 120 fps pedidos); os números enviados repetem os da rodada com o app (medida separada: a confirmar) | Amarelo: defeito D-MUSICA-TELA. Repetição da BT-A com "Restaurar a tela ao desconectar" ligado: ok (na desconexão restaurou; no retorno reaplicou) |

## Como medir
Estatísticas do Moonlight: PC `Ctrl+Alt+Shift+S`; Android, nas configurações; Xbox, no Menu rápido (segurar View ou
Menu). Confirme o caminho na primeira bateria e anote aqui.

No AP2 (05/12/2026) o Moonlight Android mostrou: resolução da transmissão, taxa de quadros recebidos pela rede, quadros
perdidos pela rede, latência média da rede (e variação), latência de processamento do host (mín/máx/média) e tempo médio
de decodificação. Não foram anotados fps mostrados nem taxa de bits.

---

# Device test matrix

> Results **observed by the author** on their own setup (current Windows 11; PC with Core i5-14600KF, Radeon RX 9070 XT
> and 32 GB). Not a guarantee: every PC, device, game, Moonlight and Sunshine setup needs its own tuning and testing (see
> the [tuning guide](ajuste-por-jogo.md)). Updated after every test round.

## Network
Huawei WS7206 (AX3 Pro, Wi-Fi 6) router and three Huawei WS8100 mesh nodes. Wired: the PC and the Xbox. Everything else
uses Wi-Fi. To confirm: which node each device uses, how the nodes are linked (cable or Wi-Fi) and the band.

## Devices

| ID | Device | Moonlight client (origin) | Connection | Controller used | Observed by the author |
|---|---|---|---|---|---|
| AP1 | Xbox Series X on a 4K 60 Hz TV | Moonlight Xbox (community, beta) | Wired | CT1 or CT2 (which: to confirm) | Perfect; main device |
| AP2 | Samsung Galaxy S25 Ultra (also in DeX) | Moonlight Android (official) | Wi-Fi | CT3 (GameSir X5 Lite); CT1 and CT2 in S4 | Perfect; DeX to be tested |
| AP3 | Ryzen 5 laptop, 16 GB, integrated graphics; 1080p and 32" 4K 60 Hz screens | Moonlight PC (official) | Wi-Fi | CT1 or CT2 (which: to confirm) | Perfect |
| AP4 | Redmi tablet (exact model to confirm) | Moonlight Android (official) | Wi-Fi | to confirm | Perfect |
| AP5 | TCL 75P755 TV (Google TV), client on the TV | Moonlight Android/Google TV (official; version to confirm) | Wi-Fi | CT1 or CT2 (which: to confirm) | Input latency and unstable image; cause not confirmed |
| AP6 | Fire TV Stick 4K (generation to confirm) | Moonlight Android (official, Fire OS) | Wi-Fi | CT1 or CT2 (which: to confirm) | Input latency and unstable image; cause not confirmed |

## Controllers

| ID | Controller | Quantity | Use |
|---|---|---|---|
| CT1 | Xbox Series (standard) | 3 | Xbox and other devices |
| CT2 | Xbox Elite Series 2 | 1 | Same; back paddles |
| CT3 | GameSir X5 Lite | 1 | Phone (AP2) |

The close-game combo (View + Y) triggers a feature of the CT3 itself; the limit is the controller's and was solved by changing the combo in the phone profile (View + B). There is no PlayStation controller: gyro and touchpad of the DualShock 4 mode are untested.

### S4 · controllers on AP2 (2026-12-05, v0.1.0-preview.21, JR1)
| Item | Observed (CT1, CT2 and CT3) |
|---|---|
| How the PC sees the controller | "Controller (XBOX 360 for Windows)" in `joy.cpl` |
| Buttons | The author saw all of them respond |
| CT2 back paddles (mapped on the controller itself) | Worked |
| In-game response | Score 4.5 of 5 (by feel, not measured): immediate on the PC screen; very small lag on the phone screen, which the author attributes to the stream, not the controller |
| Rumble | It rumbled (triggers not told apart; the emulated Xbox 360 pad does not rumble them) |
| Share (CT1 or CT2) | Nothing lights up in `joy.cpl` (the emulated Xbox 360 pad has no such button) |
| LS + RS (overlay) and close-game combos | Worked, nothing from Moonlight or the controller was triggered; phone close combo: View + B |

## Reference games

| ID | Origin | Privilege | Anticheat | Graphics API (source) | Protected folder |
|---|---|---|---|---|---|
| JR1 | No launcher (Playnite only) | Normal | No | Vulkan (game log) | No |
| JR2 | No launcher (Playnite only) | Administrator | No | Vulkan (game log) | No |
| JR3 | Microsoft Store (Xbox Play Anywhere) | Normal | No | DirectX 12 (from installed files; to confirm with the game running) | Yes (`WindowsApps`) |
| JR4 | Steam | Normal | No | DirectX 12 (from installed files; to confirm with the game running) | No |

Checked on the PC on 2026-12-05 (T7), read-only: all four installed. In JR1 the game process is not the executable
Playnite starts. JR2 is flagged in Windows to run as administrator. For JR3 the logs read show no launch through
Playnite (to confirm in the first round with it).

Launchers tested: Steam and the Xbox app. Predicted, not tested: GOG Galaxy, EA app, Ubisoft Connect, Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io and HoYoPlay. Online games with anti-cheat and online multiplayer: postponed (not tested).

## Baseline
On 03/12/2026 the author had already used the current version on all devices and controllers and it met his needs better than his previous solution. The overlay defects still happen at times: the game does not always pause, Playnite receives input while the overlay is open and the music does not come back. This is an observation, without numbers; the rounds below record the measurements.

## Results per version
Same table as above (green = same or better than AP1; yellow = noticeable difference that does not hurt play; red =
gets in the way; "device limit" means it is the same **without** SunshineHelper).
