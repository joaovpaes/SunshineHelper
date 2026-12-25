# SunshineHelper (versão de testes): como usar

Esta é uma **versão de testes** (pré-lançamento); este guia vale para a `v0.1.0-preview.22`. Ela já faz o trabalho principal: quando uma transmissão do
Sunshine começa, aplica o perfil do aparelho (resolução, HDR, limite de FPS pelo RTSS) e, quando a transmissão
acaba, devolve tudo como estava. Mas ainda **não tem instalador** e **não é assinada**.

## Preview, candidata e estável

São três degraus, como um prato que vai do teste na cozinha até o cardápio:

| Degrau | Nome no GitHub (exemplo) | O que é |
|---|---|---|
| **Preview** (prévia) | `v0.1.0-preview.22` | Versão de teste, publicada no fim de cada ciclo para você usar no dia a dia |
| **Candidata** | `v0.1.0-rc.1` | A que pode virar a definitiva; daqui em diante só entram correções |
| **Estável** | `v0.1.0` | A aprovada no teste de 15 min; é a mesma candidata, sem mudanças. Ainda não existe nenhuma |

## Baixar e instalar

1. No GitHub, abra a página do projeto e clique em **Releases** (coluna da direita).
2. Na versão desejada (as de teste têm o selo **Pre-release**), em **Assets**, clique no arquivo `.zip` para baixar.
3. No PC, feche o SunshineHelper que estiver aberto (ícone na bandeja, clique direito, **Sair**).
4. Descompacte o zip **inteiro** na sua pasta do app (por exemplo `C:\Programas\SunshineHelper`), substituindo os arquivos, e
   abra o `SunshineHelper.exe`. Deu certo se o ícone volta à bandeja e os seus perfis continuam lá.
   Se nada abrir, confira se o `PresentationFramework.dll` está na mesma pasta: sem ele o app não abre e o Windows não avisa.

## Marcar o teste (a issue)

Uma **issue** é um cartão de anotações no GitHub; dá para marcar pelo celular.

1. No GitHub, abra **Issues** e a issue **Teste da vX.Y.0-preview.N** da versão que você instalou.
2. Toque nas caixas do que funcionou e escreva o aparelho usado (AP1 a AP6) e as observações.
3. Algo falhou: **New issue** › **Problema / Bug**. Teve uma ideia: **New issue** › **Ideia / Feature request**.

## Desligar um interruptor

Um **interruptor** é uma chave liga e desliga para um recurso novo. Quando existir um, ele fica na tela **Geral**, no grupo
**Recursos em teste**: desligue a chave e o app volta a se comportar como antes, sem reiniciar. Nesta versão não há
nenhum interruptor; a lista fica em `docs/interruptores.md`, no GitHub.

### Jogo que não deve ser pausado

O overlay sempre pausa o jogo (a tela Controle mostra "Obrigatório"). Para um jogo específico não ser pausado:
1. Feche o SunshineHelper (bandeja, **Sair**) e abra `%APPDATA%\SunshineHelper\settings.json` no Bloco de Notas.
2. Dentro de `"controller"` › `"overlay"`, ponha o nome do programa do jogo (como no Gerenciador de Tarefas, sem `.exe`):
   `"pauseExceptions": ["MeuJogo"]`. Salve e abra o SunshineHelper. Deu certo se o app abre sem aviso de erro e o `app.log`
   diz `not paused: 'MeuJogo' is in the pause exceptions` ao abrir o overlay sobre esse jogo.

## Voltar à versão anterior

1. Feche o SunshineHelper (bandeja, **Sair**).
2. Em **Releases**, baixe o zip da versão anterior.
3. Descompacte na mesma pasta, substituindo os arquivos, e abra o app. As configurações ficam em
   `%LOCALAPPDATA%\SunshineHelper`, fora da pasta do app, e não são apagadas. Atenção: uma versão anterior à
   `preview.15`, ao salvar, apaga os combos próprios dos perfis.
4. Se a tela **Geral** disser que a permissão de administrador precisa de atualização, clique em **Atualizar**.

## Desinstalar

1. Na tela **Geral**, se você ligou: desmarque "Iniciar com o Windows, minimizado na bandeja" e clique em **Remover**
   na permissão de jogos de administrador e na extensão do Playnite.
2. Feche o app pela bandeja (**Sair**).
3. No Sunshine, apague de **Command Preparations** os dois comandos do `SunshineHelper.Trigger.exe` (e os opcionais que
   abrem o app, se você os colocou). Se você usou o porteiro, recoloque no campo **Command** do app o caminho do
   Playnite.
4. Apague a pasta do app e a pasta `%LOCALAPPDATA%\SunshineHelper` (configurações e registros).
5. Se você usou o botão **Reparar** do limite de FPS: clique com o botão direito no arquivo `Profiles\Global`, na pasta
   do RTSS, abra **Propriedades** › **Segurança** e remova a entrada da sua conta.

## O que muda o PC, e com o quê

- O **Playnite** é o único launcher (a "estante" que abre os jogos) com que o app trabalha.
- O **RTSS** é o único limitador de FPS usado.
- **Planejado, ainda não existe:** monitor virtual, instalação completa e novo visual.

### O que o SunshineHelper faz — e o que não faz

O SunshineHelper cuida **do PC e da sessão de transmissão**: resolução da tela, HDR, limite de FPS (pelo RTSS),
monitores, controle virtual, um overlay pelo controle e a volta de tudo ao normal no fim.

Ele **não** configura os seus jogos. Todo jogo de PC tem opções próprias, e cada PC, aparelho, configuração do
Moonlight e do Sunshine tem capacidades diferentes. Espere **configurar e testar cada combinação** uma vez:

- **No jogo:** resolução, qualidade gráfica, geração de quadros e upscalers, HDR do jogo, dispositivo e canais de áudio.
- **No cliente (Moonlight):** resolução, taxa de quadros, taxa de transmissão, codec de vídeo, HDR, som surround (as
  opções variam por cliente).
- **No SunshineHelper:** o perfil do aparelho (resolução, HDR, limite de FPS, monitores).
- **No próprio Sunshine:** só se a imagem ou o som não ficarem bons.

Automatizar o ajuste por jogo está **fora do escopo, por decisão do projeto**. O SunshineHelper entrega os controles
(um perfil por aparelho e um overlay para mudar do sofá) e um guia: [Guia de ajuste](https://github.com/joaovpaes/SunshineHelper/blob/main/docs/ajuste-por-jogo.md).

**Um exemplo real (o setup do autor).** Um PC com monitor QHD 180 Hz com HDR (FPS travado em 171 no RTSS, jogos no
máximo e com geração de quadros quando existe) transmitido para uma TV 4K 60 Hz pelo Moonlight no Xbox (4K 60 Hz,
cerca de 80 Mbps, HDR10, áudio 5.1). Em cada jogo, o autor coloca 4K, deixa o perfil do SunshineHelper limitar a
transmissão a 60 FPS para ter bom ritmo de quadros e desliga a geração de quadros, que fica ruim com FPS limitado. O
seu conjunto vai pedir os próprios testes.

## O que vem no zip

- `SunshineHelper.exe`: o app (fica na bandeja do Windows). Não precisa instalar o .NET.
- `PresentationFramework.dll`: parte do app, da Microsoft. Precisa ficar na mesma pasta do `SunshineHelper.exe`. Ela vai separada
  para o RTSS reconhecer o app e não aplicar no overlay o limite de quadros do jogo.
- `SunshineHelper.Trigger.exe`: o auxiliar que o Sunshine chama no começo e no fim da transmissão.
- `SunshineHelper.Elevated.exe`: usado só se você permitir fechar jogos de administrador (veja mais abaixo); o Sunshine nunca o executa.
- `SunshineHelper.LaunchWait.exe`: o porteiro, que faz a transmissão acabar quando você fecha o Playnite (opcional; veja "Fechar o Playnite encerra a transmissão" abaixo).
- `playnite-extension`: a extensão do Playnite que dá o nome do jogo aos avisos (opcional; veja "Nome do jogo (Playnite)" abaixo).
- `LICENSE` e este `LEIA-ME.md`.

Confira o zip com o `SHA256SUMS.txt` da página da versão (no PowerShell: `Get-FileHash .\arquivo.zip`; o valor
tem de ser igual ao do arquivo).

## Limites desta versão (leia antes)

- **Sem assinatura de código:** o Windows mostra "O Windows protegeu o computador" (SmartScreen). Clique em
  "Mais informações" e "Executar assim mesmo", se você confia na origem.
- **Sem instalador:** descompacte numa pasta sua (por exemplo `C:\Programas\SunshineHelper`) e abra o
  `SunshineHelper.exe`.
- **O app precisa estar aberto antes da transmissão.** Se estiver fechado, o auxiliar desiste em 2 s e a
  transmissão começa sem perfil. Para abrir junto com o Windows, marque na tela **Geral** a opção
  "Iniciar com o Windows, minimizado na bandeja" (não precisa de administrador; também dá para desligar em
  Configurações do Windows, Aplicativos, Inicializar). Se você já tinha um atalho em `shell:startup`, apague-o.
  Atenção: o Windows abre o app a partir da pasta em que ele está; se você mover a pasta, abra o `.exe` de lá
  uma vez e o app corrige o caminho sozinho.
- Testado até agora só em Windows 11 com o Sunshine para Windows, RTSS 7.3.x e Playnite.

## Configurar (uma vez)

1. Abra o `SunshineHelper.exe`. Na tela **Geral**, informe o caminho do `sunshine.log` do Sunshine (botão
   "Procurar"). No Sunshine, o nível de log deve ser **Debug** (o app avisa no Painel se estiver baixo).
2. Na tela **Perfis**, crie um perfil (nome do aparelho como aparece no Moonlight, resolução, HDR, limite de FPS).
   Um perfil marcado como padrão vale quando nenhum nome bate.
3. No Sunshine (página web, **Applications**, o app que abre o Playnite, **Command Preparations**), adicione:
   - **Do:** `"C:\caminho\da\pasta\SunshineHelper.Trigger.exe" start`
   - **Undo:** `"C:\caminho\da\pasta\SunshineHelper.Trigger.exe" end`

   Coloque os dois só nesse app. Sem eles, a transmissão de outro app do Sunshine (a área de trabalho, por exemplo) não
   aciona o SunshineHelper.
   O auxiliar lê sozinho o nome e as configurações do aparelho que o Sunshine envia. Funciona com ou sem
   "Run as elevated".
   **Opcional, para o caso de esquecer o app fechado:** acrescente, **antes** do `Trigger start`, um comando
   **Do** que abre o app sem travar o Sunshine (que espera cada comando terminar):
   `cmd /c start "" "C:\caminho\da\pasta\SunshineHelper.exe"` (deixe "Run as elevated" **desmarcado**, para o app
   abrir na sua conta). O app abre em alguns segundos e o auxiliar só espera 2 s, então, se o app estava fechado,
   a primeira transmissão pode começar sem perfil. Para dar tempo, ponha entre os dois um comando de espera:
   `cmd /c ping -n 6 127.0.0.1 >nul` (custa uns 5 s em toda transmissão). Ele não abre uma segunda cópia se o app
   já estiver aberto. Na **Undo** não é preciso nada para o app.
4. **Limite de FPS (RTSS):** se o perfil limita o FPS e o app ainda não pode gravar o perfil do RTSS, a tela
   Perfis mostra um aviso com o botão **Reparar**. O Windows pede confirmação uma vez e libera só esse arquivo.
   O RTSS precisa estar aberto para o limite valer.

## Fechar o Playnite encerra a transmissão (porteiro, opcional)

Se o Playnite já estiver aberto quando a transmissão começa, o Sunshine perde o rastro dele e fechar o Playnite não
encerra a transmissão. O porteiro resolve: ele abre o Playnite e só sai quando não sobrar nenhum Playnite em tela
cheia aberto.

1. No Sunshine (página web, **Applications**, o app do Playnite, **Edit**), no campo **Command**, troque o caminho do
   Playnite por (as duas partes entre aspas):

   `"C:\caminho\da\pasta\SunshineHelper.LaunchWait.exe" "C:\Users\SEU_USUARIO\AppData\Local\Playnite\Playnite.FullscreenApp.exe"`

   Argumentos que você já usava no Playnite vão depois do segundo caminho. Não mude a **Working Directory**.
2. Confira em **Command Preparations** que **Do** termina em `SunshineHelper.Trigger.exe" start` e **Undo** em
   `SunshineHelper.Trigger.exe" end`, sem aspas depois de `start` e de `end`.
3. Salve.

Para voltar ao que era, recoloque no campo **Command** só o caminho do Playnite. No `app.log` o porteiro grava uma
linha `launchWait:` ao abrir e outra ao sair. Se o Playnite não aparecer em 30 s, ele sai e a transmissão acaba. Se
você mover a pasta do app, corrija o caminho no Sunshine.

## Resolução maior que a do monitor (Super Resolução)

O app só **pede ao Windows** a resolução do perfil. Se o seu monitor é 2560x1440 e o perfil pede 3840x2160, o
Windows só aceita se a placa de vídeo oferecer essa resolução como "maior que a nativa". Isso se liga no driver:

- **Placa AMD (Virtual Super Resolution, VSR):** abra o **AMD Software: Adrenalin Edition**, procure por **VSR** e
  ligue **Virtual Super Resolution** (vem desligado; a tela pode apagar por alguns segundos). Depois disso, as
  resoluções maiores aparecem nas configurações de vídeo do Windows. A AMD recomenda o Adrenalin mais recente.
- **Placa NVIDIA (DSR):** no **Painel de Controle da NVIDIA**, escolha os fatores do **DSR** que você quer usar.
  (Os nomes dos menus mudam conforme o driver.)
- Depois de ligar, confira em Configurações do Windows, Sistema, Vídeo, Vídeo avançado (ou na lista de
  resoluções) se a resolução desejada aparece. Se ela não aparecer ali, o app também não consegue aplicá-la.

Se o perfil pedir uma resolução que o driver não oferece, o app **não derruba a transmissão**: ele registra
"Troca de resolução recusada pelo driver de vídeo" no `app.log` e a sessão segue com a resolução que estava.

## Fechar o jogo com o controle (opcional)

Na tela **Geral**, a caixa **Fechar o jogo com o controle** vem desligada. Ligada, durante uma transmissão você
segura **Select + Y por 5 segundos** no controle e o app fecha o jogo que está na frente. Ele só olha o controle
durante a transmissão.

- **Como fecha:** primeiro pede para o jogo fechar, como se você clicasse no X (o jogo pode salvar ou perguntar
  "tem certeza?"). Se o jogo não fechar em 5 s, segure o combo **de novo em até 15 s** para encerrá-lo. Existe a
  opção de encerrar sem pedir confirmação, desligada de fábrica.
- **O que nunca fecha:** o Windows, o Sunshine, este app, o launcher da lista da tela Geral (Playnite, por
  exemplo) e tudo que já estava aberto antes da transmissão. Depois que o jogo fecha, o combo fica parado por
  5 s, para não atingir o launcher que volta para a frente. Por isso **preencha a lista de programas do launcher**.
- **No Sunshine**, deixe a opção `gamepad` em `x360`: um controle virtual no estilo PlayStation não é visto.
- **Jogo como administrador:** o app não é administrador e o Windows não deixa ele fechar sozinho um programa que
  é. Com a permissão da seção abaixo, o combo fecha esses jogos também. Se o Playnite está com "Run as elevated" no
  Sunshine, os jogos dele ficam todos elevados; se o jogo não precisa disso, o melhor é desmarcar "Run as elevated"
  no app do Playnite, no Sunshine.
- **Mudar o combo ou o tempo:** na tela **Controle** (menu à esquerda) clique em **Gravar**, segure os botões do novo combo
  e solte tudo. O app avisa se a combinação não vale (de 2 a 4 botões, nunca Start + Select juntos, nunca igual à
  do outro combo). Os botões **−** e **+** mudam o tempo de segurar, e a barra mostra, ao vivo, quanto você já segurou.
  Se houver transmissão e o combo estiver ligado, segurar até o fim faz mesmo o que o combo faz.

### Fechar jogos de administrador (opcional)

Alguns jogos só abrem como administrador. Para o app conseguir fechá-los sem ele mesmo virar administrador, na
tela **Geral**, em "Jogos que rodam como administrador", clique em **Permitir fechar jogos de administrador** e
confirme o aviso do Windows (uma vez só).

- **O que isso faz:** copia o `SunshineHelper.Elevated.exe` para `C:\Program Files\SunshineHelper` e cria uma
  tarefa agendada chamada "SunshineHelper Close Elevated Game". Ela só roda quando o app pede, e só fecha um jogo
  que roda como administrador, é seu, tem janela e foi aberto pelo Sunshine.
- **Desfazer:** botão **Remover**, no mesmo lugar (outro aviso do Windows). Apaga a tarefa e a cópia.
- **Depois de atualizar o app:** se a tela disser "precisa atualizar", clique em **Atualizar**.
- **"Precisa reinstalar":** a permissão foi criada por uma versão até a `preview.22`. O app não a usa até você clicar em
  **Reinstalar** (um aviso do Windows); a cópia antiga é apagada.
- **"Algo da permissão sumiu":** a cópia ou a tarefa foi removida, talvez pelo antivírus. Confira o histórico do
  antivírus e clique em **Reinstalar**. O app não restaura nada da quarentena nem cria exceções.
- **Conta sem administrador:** a função fica indisponível.
- **Com a permissão ligada,** o combo funciona igual para esses jogos: pede para fechar, e a segunda segurada
  encerra. Encerrar um jogo de administrador encerra só o jogo, não os programas que ele abriu. As proteções
  continuam valendo (o launcher, a lista protegida e o que já estava aberto antes da transmissão).
- **Sem a permissão,** o combo não fecha esses jogos e o log diz para usar o botão da tela Geral.
- **Se o log disser que a tarefa recusou,** o motivo vem junto. Por exemplo, "not started by Sunshine": o jogo não
  foi aberto pelo Sunshine (nem pelo Playnite que o Sunshine abriu).
- **Se aparecer um código:** `40` o aviso do Windows não deu administrador; `41` o app não achou o
  `SunshineHelper.Elevated.exe` ao lado dele; `42` não deu para copiar ou apagar em `Program Files` (feche o que
  estiver usando o arquivo e tente de novo); `43` o Agendador de Tarefas recusou; `44` não deu para ler a sua conta
  do Windows; `45` o aviso do Windows foi aprovado com **outra** conta de administrador (aprove com a sua);
  `46` a pasta em `Program Files` não é segura (é um atalho para outro lugar) e nada foi instalado; `30` erro
  inesperado.

## Nome do jogo como está no Playnite (opcional)

Por padrão os avisos mostram o nome do programa (o nome do arquivo do jogo). Se você usa o Playnite, uma extensão
pequena faz o app mostrar o nome que o Playnite mostra (o nome do jogo), no aviso de fechar o jogo e nas perguntas da
tela Janelas do overlay.

1. Na tela **Geral**, na seção **Extensão do Playnite**, confira a pasta de dados do Playnite. No Playnite instalado, o app
   já a preenche (`%AppData%\Playnite`); no portátil, é a própria pasta do programa. **Escolher…** abre a janela de pastas.
   O app só aceita uma pasta que tenha `config.json` ou a pasta `library`.
2. Clique em **Instalar** e **reinicie o Playnite**.
3. Pronto. Para tirar, clique em **Remover** (e reinicie o Playnite). Quando o app trouxer uma versão nova da extensão, o
   botão vira **Atualizar**.

O que ela faz: quando um jogo abre, anota o nome dele, o número do processo e a pasta num arquivo do app
(`%LocalAppData%\SunshineHelper\playnite-game.json`); quando o jogo fecha, apaga o arquivo. Não lê mais nada do Playnite,
não usa a rede e só roda dentro do Playnite. O app só escreve na pasta `Extensions\SunshineHelper.PlayniteBridge` e nunca em
uma pasta de mesmo nome que não seja a dele. O nome só aparece; ele nunca decide o que é fechado ou pausado. Sem a extensão,
tudo funciona como antes. Jogos de administrador só casam pelo número do processo.

**Música do Playnite voltando por baixo do jogo:** no modo tela cheia, trocar a resolução ou o HDR com o jogo aberto
pode fazer a música de fundo do Playnite voltar. A causa é uma opção do próprio Playnite. Para evitar, no Playnite em tela
cheia abra o menu › **Configurações** › **Áudio** e desmarque **Silenciar quando em segundo plano**. O Playnite continua
silenciando a música enquanto o jogo roda; a diferença é que, sem jogo aberto, a música segue tocando quando ele fica atrás
de outra janela. A extensão 0.3.0 não mexe mais na música (a 0.2.0 tentava, sem efeito): na tela **Geral**, clique em
**Atualizar** na seção da extensão e reinicie o Playnite.

## Overlay pelo controle (L3 + R3)

Durante uma transmissão, segure **L3 + R3 por 3 segundos** (apertar os dois direcionais analógicos) e abre uma faixa
escura na direita da tela, por cima do jogo. Ela vem **ligada** e se controla só pelo controle: o direcional move, **A**
escolhe e **B** volta ou fecha. Ela tem quatro ações. **Restaurar agora** devolve a resolução, o HDR e o
limite de FPS ao que eram antes da transmissão **sem encerrar a transmissão** (o launcher continua aberto, e os
combos só voltam na próxima transmissão). **Perfis** troca de perfil na hora (**A** aplica, sem pergunta) e **Ajustes**
muda a resolução, o HDR e o limite de FPS (esquerda e direita mudam o valor, **A** aplica tudo junto, **Y** volta aos
valores do perfil, **X** salva no perfil, **B** sai sem aplicar). Em qualquer linha, **Original** é como estava antes da transmissão.
**Criar perfil para este aparelho:** num aparelho sem perfil próprio, a
última linha de **Perfis** cria o perfil dele com o que está em uso, e o perfil padrão não muda. Com o perfil padrão em uso,
o **X** de Ajustes e recursos faz o mesmo. Ele pergunta antes (A cria, B cancela).
**Encerrar sessão:** a última linha do **Início** pede para o jogo e o
Playnite fecharem e a transmissão termina, sem o menu do Moonlight. Ela pergunta antes (A encerra, B cancela). A linha fica apagada quando a
transmissão não abriu o Playnite pelo Sunshine Helper (por exemplo, no app Desktop). Uma
tela "Encerrando a sessão" cobre tudo até a transmissão acabar, também quando você sai pelo menu
do Playnite.
- **Jogo que não fecha:** com a janela ainda aberta depois de 15 segundos, a tela pergunta se você quer encerrar o jogo ou vê-lo. Se a janela
  sumiu e o programa ficou preso, o app o encerra 45 segundos depois. Vale também para o combo de fechar o jogo e para "Sair do Jogo" no
  Moonlight. Se você saiu pelo menu do jogo, ele pergunta antes. Jogo de administrador preso sem janela não é encerrado.
- **Outro programa segurando a transmissão:** uma loja que o Playnite abriu (como a Battle.net) recebe o pedido para fechar e, depois de 15
  segundos, é encerrada. Outro programa com janela, ou um da sua lista de protegidos, nunca é encerrado sozinho: a tela pergunta. O que já
  estava aberto antes da transmissão não é tocado.

**Tela de espera que demora:** depois de 15 segundos conectando, abrindo ou fechando um jogo, ela mostra uma saída no **B** ("Voltar ao
Playnite" ou "Ver a tela"). Para continuar esperando, não aperte nada.

**Modo desktop:** na aba **Problema**, mostra o Windows para você corrigir um erro, como uma loja travada, sem encerrar a transmissão. Não
abra jogos por ali. O jogo fica pausado por até 10 minutos, e um cartão no canto da tela tem o botão "Voltar ao Playnite". Para clicar com o controle,
ligue o modo mouse do Moonlight: no Xbox, View + Menu e "Enter Mouse Mode"; nos outros aparelhos, segure Menu por 1 segundo. Com um jogo de administrador aberto,
ele não abre: feche o jogo antes.

**Salvar no perfil:** depois de aplicar com **A**, o **X** grava no perfil em uso só o que você mudou à
mão, para valer nas próximas transmissões. Ele pergunta antes, mostrando cada mudança (A confirma, B cancela). O resto do
perfil não muda, inclusive o que segue o aparelho. "Original" vira "Deixar como está", e "Sem limite" de FPS fica de fora,
porque o perfil não guarda esse valor. O X fica apagado (e diz por quê) quando há mudança ainda não aplicada, quando não
há perfil em uso ou quando nada difere do perfil. Se a tela Perfis do app estiver aberta, ela mostra o perfil novo. O fim da
transmissão sempre volta ao estado de antes de conectar, qualquer que seja o perfil ou o ajuste em uso. **Atalhos** envia um atalho de teclado ao jogo (**A**): o overlay fecha, o foco volta ao jogo e as teclas são enviadas
(de fábrica: Alt + F4, Alt + Tab, Win + D e Esc; você cria, edita, apaga e restaura na tela **Atalhos** do app). Um jogo
aberto como administrador ignora essas teclas. **Janelas** lista as janelas abertas como o Alt+Tab, a da
frente primeiro, com etiquetas (administrador, minimizada, launcher, protegido, aberto antes). **A** traz a janela à frente
(o overlay fecha e o foco vai para ela), **X** pede para ela fechar, como clicar no X (todas, menos Windows, Sunshine, este app
e o launcher), e **Y** finaliza o programa, também um que já estava aberto antes da transmissão (menos o Windows, o Sunshine, este app, o
launcher, a sua lista de protegidos e os programas de administrador abertos antes). X e Y perguntam antes (A confirma, B cancela); quando um botão não vale, a tela diz
por quê. Programas de administrador vão pela permissão da tela Geral e só os abertos pelo Sunshine. Com a pausa do jogo
ligada, o jogo volta a rodar antes de X ou Y. O título das janelas não vai para o log. Trocar o HDR com a transmissão rolando faz a tela reconectar: a imagem pode
demorar alguns segundos para voltar.

- **Foco:** o app tenta pôr o overlay na frente e devolver o foco ao jogo quando você fecha. Se o Windows recusar,
  ele tenta de novo de outras duas formas (um pedido simples, depois com uma tecla sem uso, depois juntando a entrada da
  janela que está na frente), e o log diz qual funcionou (`took the focus (...)`). Se nenhuma funcionar, o overlay
  funciona assim mesmo, mas o jogo também pode receber os botões. Com um **jogo de
  administrador** na frente, o Windows não deixa o app pegar a frente; com a permissão da tela Geral ("Permitir fechar
  jogos de administrador", clicando em **Atualizar** se ela já estava dada), a tarefa de administrador pede a frente
  para o overlay (com a pausa ligada, logo depois de pausar). Depois de trocar HDR ou resolução pelo overlay, se outro
  programa (como o Playnite) pegar a frente, o overlay pede a frente de novo, para que fechá-lo ainda devolva o jogo.
  **Mesmo com o foco, alguns jogos continuam lendo o
  controle em segundo plano** (já aconteceu com um jogo de administrador): para esses, use a pausa abaixo.
- **Pausar o jogo:** alguns jogos continuam lendo o controle mesmo com o overlay na frente. Na tela **Controle**, marque
  "Pausar o jogo enquanto o overlay está aberto" (vem desmarcada): o jogo congela (imagem e som) até o overlay fechar. Jogos
  online podem cair e alguns jogos com anticheat não deixam; jogos abertos como administrador pausam com a permissão da tela Geral ("Permitir fechar jogos de administrador"; se ela já estava dada, clique em **Atualizar**). O jogo
  sempre volta ao fechar o overlay, ao sair do app, ao abrir o app depois de uma queda ou depois de 10 minutos.
- **Combo que incomoda menos:** os botões do combo também chegam ao jogo e ao launcher no instante em que você aperta (no
  Playnite, R3 abre os filtros). Os gatilhos **LT** e **RT** valem no combo e quase nunca fazem algo em menus: experimente
  gravar **LT + RT + Select** na tela **Controle**. O combo de fábrica continua **L3 + R3**; ele será trocado depois que
  você contar qual candidato não faz nada no seu launcher.
- **Mudar ou desligar:** na tela **Controle** você grava outro combo, muda o tempo, desliga o overlay, desliga a troca
  de foco ou marca a pausa do jogo. O combo do overlay não pode ser igual ao de fechar o jogo.
- **Gravar pelo próprio overlay:** o overlay tem a entrada **Controle**. Nela você vê os dois combos
  (de onde vêm: global ou deste perfil), muda o tempo com esquerda/direita e grava com o mesmo controle que navega: **Gravar
  para todos** ou **Gravar para este perfil**. Enquanto grava, o overlay não navega e os combos ficam parados. Solte tudo,
  aperte e segure os botões novos e solte: **A** salva, **X** grava de novo, **B** cancela (10 s sem apertar cancela sozinho).
  Um combo novo **do overlay** só vale depois de você segurá-lo uma vez (15 s); sem isso, fica o de antes, para você não
  ficar trancado fora. O combo do overlay não pode ser desligado de dentro do overlay (só na tela do app).
- **Combo por perfil:** na tela **Perfis**, em **Editar perfil**, a aba **Controle** mostra os dois combos daquele perfil:
  o padrão (o da tela **Controle**), ou um combo só dele (gravado com um controle ligado ao PC, ou pelo overlay durante a
  transmissão). No app, o combo gravado só vale depois de **Salvar**; o tempo de segurar só de um perfil muda na aba
  **Controle** do overlay. Serve
  para o controle do celular, que já usa **Select + Y** para parear: no perfil do celular, grave outro combo para fechar o
  jogo (por exemplo LB + RB + Y). Trocar de perfil pela tela Ajustes do overlay troca os combos em até 1 s. A tela
  **Controle** do app continua sendo a dos combos globais e avisa quais perfis têm combo próprio.
- **Só controle estilo Xbox 360:** o overlay só lê esse tipo de controle; deixe a opção `gamepad` do Sunshine em `x360`.
- **Jogo em tela cheia exclusiva:** nesse modo o Windows pode esconder o overlay. Se acontecer, use a tela cheia em
  janela do jogo.

## O que o app não cobre

- **Problemas do Sunshine com o monitor.** O app não liga, não acorda nem troca o monitor: ele só muda
  resolução, HDR e limite de FPS do **monitor principal** e devolve tudo no fim. Se o Sunshine precisa que o
  monitor fique ligado ou ativo durante a transmissão (ou deixa a tela em um estado estranho), isso é do Sunshine
  e do Windows, e o app não corrige.
- **Monitor sem HDR.** Se o monitor principal não suporta HDR, a função de HDR não funciona: o app se recusa a
  ligar o HDR com uma mensagem clara, avisa no Painel e no `app.log` e a transmissão continua **sem HDR**. Nesse
  caso, deixe o HDR do perfil como "Deixar como está".
- **Taxa de atualização:** o app não a muda (só resolução, HDR e limite de FPS).
- Mais de um monitor: planejado para o marco 0.2; até lá, o app age só sobre o monitor principal.
- **Overlay:** só lê controle estilo Xbox 360 (`gamepad` = `x360`); os atalhos de teclado não chegam a um jogo aberto como
  administrador; em tela cheia exclusiva o Windows pode esconder o overlay; a pausa do jogo pode derrubar jogos online e
  alguns anticheats não deixam. O que já foi testado num PC está em `docs/testes/INDICE.md`, no GitHub.

## Como saber se funcionou

- No **Painel**: "Transmissão ativa" durante a transmissão e "Nenhuma transmissão ativa" depois.
- O app guarda um registro em `%LOCALAPPDATA%\SunshineHelper` (`app.log`). Na tela **Log** há o botão
  "Gerar pacote de diagnóstico", que também está no menu da bandeja e no overlay (dados sensíveis são ocultados;
  leia o arquivo antes de compartilhar).
- A tela **Log** mostra o mesmo registro dentro do app, e a tela **Dispositivos** lista os aparelhos que já
  conectaram e o perfil de cada um.
- Se o Sunshine for finalizado no meio da transmissão, o app restaura a tela sozinho em poucos segundos.

## Problemas

Abra uma issue no GitHub com o pacote de diagnóstico. **Leia o arquivo antes de enviar.**

- **"O Trigger sumiu":** se o `SunshineHelper.Trigger.exe` que o Sunshine está configurado para rodar não existir mais (o antivírus pode tê-lo posto em quarentena), o app mostra uma notificação e um texto no **Painel**. Ele confere ao abrir e a cada 30 s; só avisa, não restaura nada.
