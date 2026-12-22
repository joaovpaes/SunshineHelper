# Matriz de launchers (spike S3, ADR 0057)

Uma ficha por launcher. **Testados:** Steam e app Xbox. **Previstos, sem teste:** GOG Galaxy, EA app, Ubisoft Connect,
Epic Games Launcher, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay. A classe de um previsto é uma **previsão**, nunca suporte.

Conferência: **2026-12-12**. Sem código novo; nenhum launcher foi aberto ou fechado para este spike (os dados do PC vêm
do uso já registrado). As seis lojas do E24d foram conferidas em **2026-12-22**, também sem abrir nenhuma.

## Regra de classe (a mesma para todos)
| Classe | Condição | Ação do app |
|---|---|---|
| **S** (como a Steam) | Parâmetro `oficial` ou reproduzido por mais de uma fonte **e** a janela não fica à frente ao iniciar o jogo | Abertura silenciosa desligada por padrão; o usuário pode ligar (Steam: ligada) |
| **X** (como o app Xbox) | Sem parâmetro confiável; a janela abre à frente | Só a cortina: minimiza, nunca fecha |
| **I** (incerta) | Relatos conflitantes, uma única fonte informal ou sem dado | Tratada como **X** |

## Resumo
| Launcher | Estado | Parâmetro de início silencioso | Janela ao iniciar o jogo | Classe | Confiança |
|---|---|---|---|---|---|
| Steam | testado | `-silent` (`oficial`) | à frente por alguns segundos | S (testado) | média |
| App Xbox | testado | `nenhum` | à frente por cerca de 9 s | X (testado) | média |
| GOG Galaxy | previsto | `relato`, um usuário | a confirmar | I | baixa |
| EA app | previsto | `relato`, conflitante | a confirmar | I | baixa |
| Ubisoft Connect | previsto | `nenhum` | à frente (visto no registro deste PC) | I | baixa |
| Epic Games Launcher | previsto | `nenhum` | a confirmar | I | baixa |
| Battle.net | previsto | `relato`, um tópico | a confirmar | I | baixa |
| Riot Client | previsto | `nenhum` | à frente e espera o "Jogar" (`oficial`) | X | média |
| REDlauncher (CD Projekt RED) | previsto | `nenhum` | à frente e espera o "Jogar" (`relato`) | X | baixa |
| Rockstar Games Launcher | previsto | `nenhum` | a confirmar | I | baixa |
| Amazon Games | previsto | `nenhum` | a confirmar | I | baixa |
| itch.io | previsto | `--hidden` (`oficial`) | a confirmar | I | média |
| HoYoPlay | previsto | `nenhum` | a confirmar | I | baixa |

O parâmetro de início silencioso só vale para **abrir o launcher**; ele não impede a janela que aparece quando um jogo é
iniciado. Por isso a cortina continua cobrindo todos.

## Fichas

### Steam (testado)
- **Parâmetro:** `-silent` (só no modo bandeja, com a Steam fechada antes). Fontes: [wiki da Valve](https://developer.valvesoftware.com/wiki/Command_line_options_(Steam)) (página lida só pelo resumo da busca: recusa leitura automática) e a própria Steam, que neste PC se registra para iniciar com o Windows como `steam.exe -silent`.
- **Janela ao iniciar o jogo:** `steamwebhelper` à frente ([S1](plano/s1-resultado.md), 2026-12-09; linhas `curtain#6304: minimized Steam`).
- **Login ou atualização antes do jogo:** às vezes. **Processo do jogo:** a confirmar.
- **Fim da sessão:** o app não fecha a Steam; o "fechar launchers ao fim do jogo" do Playnite fica desligado durante a sessão e volta depois (ADR 0035).
- **A conferir no E24:** abrir a frio pelo app com `-silent` e ver se alguma janela aparece.

### App Xbox (testado)
- **Parâmetro:** nenhum encontrado. Existe a opção do próprio app "iniciar minimizado na bandeja" (só com o início pelo Windows; [guia de terceiros](https://www.elevenforum.com/t/enable-or-disable-minimize-xbox-app-to-taskbar-system-tray-at-startup-in-windows-11.39198/)). O pacote registra protocolos (`msgamelaunch:` entre eles), sem parâmetro de início silencioso documentado.
- **Janela ao iniciar o jogo:** serviço de jogos da Xbox (`gamingservicesui`) à frente por cerca de 9 s (S1).
- **Login antes do jogo:** às vezes. **Processo do jogo:** a confirmar. **Fim da sessão:** o app não o fecha.

### GOG Galaxy (previsto)
- **Parâmetro:** `relato`. `/launchViaAutoStart /command=runGame /gameId=<id>` no `GalaxyClient.exe`, um único usuário, sem confirmação, e só com o Galaxy fechado ([fórum do GOG](https://gog.com/forum/general_beta_gog_galaxy_2.0/run_games_using_galaxy_in_silent_mode), março de 2023). Nenhuma fonte oficial.
- **Janela, login, processo:** a confirmar.

### EA app (previsto)
- **Parâmetro:** `relato` conflitante. `--silent`: um usuário diz que funciona, outro que a janela abre à frente ([fórum da EA](https://forums.ea.com/discussions/ea-app-general-discussion-en/how-to-start-ea-desktop-minimized--in-systray/7532080); lido só pelo resumo da busca). Nenhuma fonte oficial.
- **Janela, login, processo:** a confirmar.

### Ubisoft Connect (previsto)
- **Parâmetro:** `nenhum`. O `-uplay_silent` da tabela anterior do plano não tem fonte: nada encontrado. A opção do próprio launcher de iniciar minimizado é relatada como instável após atualizações ([ferramenta de terceiros](https://github.com/avimanyu786/UplayStartupMinimize)).
- **Janela ao iniciar o jogo:** à frente (dado real deste PC: `curtain#6304: minimized Ubisoft`, 11 vezes em 2026-12-12; em 2 delas a cortina fez a pergunta A/B).
- **Login antes do jogo:** às vezes (a confirmar). **Processo do jogo:** a confirmar.

### Epic Games Launcher (previsto)
- **Parâmetro:** `nenhum` para abrir o launcher; o `-silent` da tabela anterior não tem fonte. Há um endereço `com.epicgames.launcher://apps/<app>?action=launch&silent=true`, por jogo, relatado por um usuário e contestado em parte ([comunidade da Steam](https://steamcommunity.com/app/526870/discussions/0/1754653602254261590), 2020).
- **Janela, login, processo:** a confirmar.

### Battle.net (previsto)
- **Parâmetro:** `relato`. `--autostarted`, junto da opção "iniciar minimizado na bandeja"; um usuário propõe e outro confirma no Windows, com uma janela de login que ainda pisca ([fórum da Blizzard](https://eu.forums.blizzard.com/en/blizzard/t/start-battlenet-at-login-minimized/9903), 2024). Nenhuma resposta da Blizzard.
- **Janela, login, processo:** a confirmar.

### Riot Client (previsto)
- **Parâmetro:** `nenhum` encontrado.
- **Janela ao iniciar o jogo:** desde 2026, todo jogo da Riot no PC passa pelo Riot Client a cada abertura, na página do jogo, e a pessoa aperta "Jogar" ([FAQ oficial](https://support.riotgames.com/en-us/riot/client/riot-client-faq); a mudança chega aos poucos). A cortina pergunta na hora.
- **Processos:** `Riot Client`, `RiotClientServices`, `RiotClientUx`, `RiotClientUxRender` ([Microsoft Tech Community](https://techcommunity.microsoft.com/discussions/windowsinsiderprogram/how-to-uninstall-riot-client-and-stop-it-from-running-in-windows/4511919); lido só pelo resumo da busca).
- **Anticheat:** o Vanguard não é tocado (ADR 0057, decisão 4).

### REDlauncher, CD Projekt RED (previsto)
- **Parâmetro:** `nenhum` para o launcher. O `--launcher-skip` pula o launcher, mas é um parâmetro **do jogo** ([wiki da comunidade](https://wiki.redmodding.org/cyberpunk-2077-modding/for-mod-users/users-modding-cyberpunk-2077/the-cyberpunk-2077-game-directory/additional-launch-parameters-for-use-from-game-launchers)): fica com a pessoa (ADR 0052).
- **Janela ao iniciar o jogo:** aparece antes do jogo e espera o "Jogar" (`relato`, [comunidade da Steam](https://steamcommunity.com/app/292030/discussions/0/3723945543089636100)). A cortina pergunta na hora.
- **Processos:** `REDlauncher` e `REDupdater` (lidos dos arquivos instalados neste PC).

### Rockstar Games Launcher (previsto)
- **Parâmetro:** `nenhum`; quem quer iniciar minimizado usa script de terceiros ([relato](https://lr.ggtyler.dev/r/RockstarGames/comments/13cjy52/launch_rockstar_games_launcher_at_startup_and)). O `/s` das notas da Rockstar é do instalador.
- **Processos:** `Launcher` e `LauncherPatcher`, nomes que jogos também usam. Só contam se o programa roda da pasta em `InstallFolder` (`HKLM\SOFTWARE\WOW6432Node\Rockstar Games\Launcher`, lida neste PC).
- **Janela, login:** a confirmar.

### Amazon Games (previsto)
- **Parâmetro:** `nenhum` encontrado.
- **Processos:** `Amazon Games` ([código da extensão do Playnite](https://github.com/JosefNemec/PlayniteExtensions/blob/master/source/Libraries/AmazonGamesLibrary/AmazonGames.cs)) e `Amazon Games UI` ([lista de arquivos de terceiros](https://www.advanceduninstaller.com/Amazon-Games-99b3180ec67a394636e1a88fa08b7ea8-application.htm)).
- **Janela, login:** a confirmar.

### itch.io (previsto)
- **Parâmetro:** `--hidden` abre na bandeja e `--shutdown` pede a saída; com um jogo aberto, o itch pergunta antes ([documentação oficial](https://itch.io/docs/itch/integrating/protocol-urls.html)).
- **Onde fica:** `itch.exe` na pasta da versão em uso, dita pelo `state.json` ([código da extensão do Playnite](https://github.com/JosefNemec/PlayniteExtensions/blob/master/source/Libraries/ItchioLibrary/Itch.cs)).
- **Janela ao iniciar o jogo:** a confirmar; por isso a classe é I, e não S.

### HoYoPlay (previsto)
- **Parâmetro:** `nenhum` encontrado.
- **Processos:** `HYP` ([lista de arquivos de terceiros](https://www.advanceduninstaller.com/HoYoPlay-e204447a80e9fb3c654fe9af10c2b09f-application.htm)). O `launcher.exe` dele fica de fora: jogos também usam esse nome, e a pasta não foi confirmada.
- **Janela, login:** a confirmar.

## Como a previsão vira medida
Por um dado real: linha de log `launcher#6407` de um jogo (com a cortina ligada), issue "Problema / Bug" ou teste de quem tiver o
launcher. Refutou: muda a classe, anota a data aqui e abre adendo no ADR 0057.
