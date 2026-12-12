# Matriz de launchers (spike S3, ADR 0057)

Uma ficha por launcher. **Testados:** Steam e app Xbox. **Previstos, sem teste:** GOG Galaxy, EA app, Ubisoft Connect,
Epic Games Launcher e Battle.net. A classe de um previsto é uma **previsão**, nunca suporte.

Conferência: **2026-12-12**. Sem código novo; nenhum launcher foi aberto ou fechado para este spike (os dados do PC vêm
do uso já registrado).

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

## Como a previsão vira medida
Por um dado real: linha de log `launcher#6407` de um jogo (com a cortina ligada), issue "Problema / Bug" ou teste de quem tiver o
launcher. Refutou: muda a classe, anota a data aqui e abre adendo no ADR 0057.
