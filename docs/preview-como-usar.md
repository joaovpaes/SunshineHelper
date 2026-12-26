# SunshineHelper: como usar

Este guia vale para a `v0.2.0-rc.1`, uma **candidata**: a versão que pode virar a `v0.2.0` definitiva. Quando uma transmissão do
Sunshine começa, o app aplica o perfil do aparelho (resolução, HDR, limite de FPS pelo RTSS) e, quando ela acaba, devolve tudo
como estava. Durante a transmissão, um painel aberto pelo controle (o **overlay**) deixa você cuidar do PC sem teclado nem mouse.
O app ainda **não tem instalador** e **não é assinado**.

## Preview, candidata e estável

São três degraus, como um prato que vai do teste na cozinha até o cardápio:

| Degrau | Nome no GitHub (exemplo) | O que é |
|---|---|---|
| **Preview** (prévia) | `v0.2.0-preview.8` | Versão de teste, publicada para experimentar o que é novo |
| **Candidata** | `v0.2.0-rc.1` | A que pode virar a definitiva; daqui em diante só entram correções |
| **Estável** | `v0.1.0` | A aprovada no teste; é a última candidata, sem mudanças |

## Baixar e instalar

1. No GitHub, abra a página do projeto e clique em **Releases** (coluna da direita).
2. Na versão desejada (as de teste têm o selo **Pre-release**), em **Assets**, clique no arquivo `.zip` para baixar.
3. No PC, feche o SunshineHelper que estiver aberto (ícone na bandeja, clique direito, **Sair**).
4. Descompacte o zip **inteiro** na sua pasta do app (por exemplo `C:\Programas\SunshineHelper`), substituindo os arquivos e a
   pasta `playnite-extension`, e abra o `SunshineHelper.exe`. Deu certo se o ícone volta à bandeja e os seus perfis continuam lá.
   Se nada abrir, confira se o `PresentationFramework.dll` está na mesma pasta: sem ele o app não abre e o Windows não avisa.
5. Na tela **Geral**, se aparecer **Atualizar** ou **Reinstalar** na extensão do Playnite ou na permissão de administrador,
   clique. Depois de atualizar a extensão, reinicie o Playnite.

### Vindo da `v0.1.0`

- O arquivo de configurações é convertido para um formato novo, que a `v0.1.0` não lê. Uma cópia de antes da conversão fica em
  `%LOCALAPPDATA%\SunshineHelper\backups\settings-v2-antes-da-migracao.json`.
- O app passa a cuidar de mais coisas durante a transmissão: esconde o mouse, a barra de tarefas e a área de trabalho, silencia
  o Playnite enquanto um jogo roda e abre a Steam em silêncio. Tudo volta no fim, e cada item pode ser desligado na tela
  **Geral** (veja "Ligar e desligar recursos").

## Marcar o teste (a issue)

Uma **issue** é um cartão de anotações no GitHub; dá para marcar pelo celular.

1. No GitHub, abra **Issues** e a issue **Teste da** seguida do nome da versão que você instalou (por exemplo, **Teste da
   v0.2.0-rc.1**).
2. Toque nas caixas do que funcionou e escreva o aparelho usado e as observações.
3. Algo falhou: **New issue** › **Problema / Bug**. Teve uma ideia: **New issue** › **Ideia / Feature request**.

## Ligar e desligar recursos

Na tela **Geral**, estes recursos têm uma chave. Ela vale na hora, sem reiniciar o app:

- **Recursos:** silenciar o Playnite enquanto um jogo roda, ocultar a barra de tarefas, a tela preta atrás de tudo e esconder o
  mouse.
- **Lojas de jogos:** quais lojas o app abre em silêncio no começo da transmissão. Só a Steam vem ligada.
- **Debug:** ferramentas para investigar um problema.
- **Recursos em teste:** só aparece quando há um recurso novo que ainda não passou no teste do aparelho. Nesta versão não há
  nenhum.

A lista completa, com o que cada chave faz, fica em `docs/interruptores.md`, no GitHub.

### Jogo que não deve ser pausado

O overlay sempre congela o jogo enquanto está aberto (a tela **Controle** mostra "Obrigatório"). Jogos online podem cair, e
alguns com anticheat não podem ser congelados. Para um jogo específico não ser congelado:

1. Feche o SunshineHelper (bandeja, **Sair**) e abra `%LOCALAPPDATA%\SunshineHelper\settings.json` no Bloco de Notas.
2. Dentro de `"controller"` › `"overlay"`, ponha o nome do programa do jogo (como no Gerenciador de Tarefas, sem `.exe`):
   `"pauseExceptions": ["MeuJogo"]`.
3. Salve e abra o SunshineHelper. Deu certo se a tela **Controle** mostra "1 jogo" em **Exceções**.

## Voltar à versão anterior

1. Feche o SunshineHelper (bandeja, **Sair**).
2. Em **Releases**, baixe o zip da versão anterior.
3. **Só se for voltar para a `v0.1.0`:** ela não lê as configurações novas e abre sem perfis. Em `%LOCALAPPDATA%\SunshineHelper`,
   guarde uma cópia do `settings.json` em outra pasta, copie para o lugar dele o arquivo
   `backups\settings-v2-antes-da-migracao.json` e troque o nome da cópia para `settings.json`. O que você mudou depois de
   atualizar não está nessa cópia.
4. Descompacte o zip na mesma pasta, substituindo os arquivos, e abra o app. As configurações ficam fora da pasta do app e não
   são apagadas.
5. Se a tela **Geral** mostrar **Atualizar** ou **Reinstalar** na permissão de administrador, clique.

## Desinstalar

1. Na tela **Geral**, se você ligou: desmarque **Iniciar com o Windows** e clique em **Remover** na permissão de jogos de
   administrador e na extensão do Playnite.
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
- **Planejado, ainda não existe:** instalador, vários monitores e monitor virtual.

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
- `SunshineHelper.LaunchWait.exe`: o porteiro, que abre o Playnite e faz a transmissão acabar quando ele fecha (veja "Fechar o
  Playnite encerra a transmissão" abaixo).
- `playnite-extension`: a extensão que liga o Playnite ao app (veja "Extensão do Playnite" abaixo).
- `LICENSE` e este `LEIA-ME.md`.

Confira o zip com o `SHA256SUMS.txt` da página da versão (no PowerShell: `Get-FileHash .\arquivo.zip`; o valor
tem de ser igual ao do arquivo).

## Limites desta versão (leia antes)

- **Sem assinatura de código:** o Windows mostra "O Windows protegeu o computador" (SmartScreen). Clique em
  "Mais informações" e "Executar assim mesmo", se você confia na origem.
- **Sem instalador:** descompacte numa pasta sua (por exemplo `C:\Programas\SunshineHelper`) e abra o
  `SunshineHelper.exe`.
- **O app precisa estar aberto antes da transmissão.** Se estiver fechado, o auxiliar desiste em 2 s e a
  transmissão começa sem perfil. Para abrir junto com o Windows, já na bandeja, marque na tela **Geral** a opção
  **Iniciar com o Windows** (não precisa de administrador; também dá para desligar em
  Configurações do Windows, Aplicativos, Inicializar). Se você já tinha um atalho em `shell:startup`, apague-o.
  Atenção: o Windows abre o app a partir da pasta em que ele está; se você mover a pasta, abra o `.exe` de lá
  uma vez e o app corrige o caminho sozinho.
- **Só o monitor principal** é tratado: resolução, HDR e telas de espera.
- Testado até agora só em Windows 11 com o Sunshine para Windows, RTSS 7.3.x e Playnite.

## Configurar (uma vez)

1. Abra o `SunshineHelper.exe`. Na tela **Geral**, informe o caminho do `sunshine.log` do Sunshine (botão
   **Procurar...**). No Sunshine, em **Configuration** › **General**, o nível de log deve ser **Debug** (o app avisa no Painel se
   estiver baixo).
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
4. **Controle:** o overlay e os combos só leem um controle no estilo Xbox 360, criado pelo ViGEmBus 1.22. No Sunshine, em
   **Configuration** › **Input**, escolha Xbox 360 como tipo de controle (`gamepad = x360`) e o ViGEmBus como driver
   (`gamepad_driver = vigembus`). Se faltar algo, a tela **Painel** diz o quê; o app não muda o Sunshine sozinho.
5. **Limite de FPS (RTSS):** se o perfil limita o FPS e o app ainda não pode gravar o perfil do RTSS, a tela
   Perfis mostra um aviso com o botão **Reparar**. O Windows pede confirmação uma vez e libera só esse arquivo.
   O RTSS precisa estar aberto para o limite valer.
6. **Recomendado:** use o porteiro e instale a extensão do Playnite, nas seções abaixo. Vários recursos dependem deles.

## Fechar o Playnite encerra a transmissão (porteiro, opcional)

O porteiro é um programa pequeno que abre o Playnite no lugar do Sunshine e só sai quando não sobrar nenhum Playnite em tela
cheia aberto. Assim, fechar o Playnite encerra a transmissão, mesmo que ele já estivesse aberto antes.

Ele é opcional, mas é por ele que o app sabe que a transmissão é a do Playnite. **Sem o porteiro, estes recursos não
funcionam:** esconder o mouse, a barra de tarefas e a área de trabalho, **Encerrar sessão** e **Modo desktop**.

1. No Sunshine (página web, **Applications**, o app do Playnite, **Edit**), no campo **Command**, troque o caminho do
   Playnite por (as duas partes entre aspas):

   `"C:\caminho\da\pasta\SunshineHelper.LaunchWait.exe" "C:\Users\SEU_USUARIO\AppData\Local\Playnite\Playnite.FullscreenApp.exe"`

   Argumentos que você já usava no Playnite vão depois do segundo caminho. Não mude a **Working Directory**.
2. Confira em **Command Preparations** que **Do** termina em `SunshineHelper.Trigger.exe" start` e **Undo** em
   `SunshineHelper.Trigger.exe" end`, sem aspas depois de `start` e de `end`.
3. Salve.

Se o Playnite já estiver aberto quando a transmissão começa, sem jogo rodando, o porteiro pede para ele fechar e o abre de novo
em tela cheia. Se ele estava em modo janela, a área de trabalho pode aparecer por alguns segundos, e o modo janela volta no fim.
Em casos raros ele não volta: basta abrir o Playnite de novo.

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
"Troca de resolução recusada pelo driver de vídeo" no `app.log`, o overlay avisa quando for aberto, e a sessão segue com a
resolução que estava.

## Fechar o jogo com o controle (opcional)

Na tela **Geral**, a opção **Fechar o jogo com o controle** vem desligada. Ligada, durante uma transmissão você
segura **View + Y por 5 segundos** no controle (View é o botão que já se chamou Select) e o app fecha o jogo que está na frente.
Sem ela, dá para fechar o jogo pelo overlay.

- **Como fecha:** primeiro pede para o jogo fechar, como se você clicasse no X (o jogo pode salvar ou perguntar
  "tem certeza?"). Se o jogo não fechar em 5 s, segure o combo **de novo em até 15 s** para encerrá-lo. Existe a
  opção **Encerrar o jogo sem pedir confirmação**, desligada de fábrica.
- **O que o combo nunca fecha:** o Windows, o Sunshine, este app, o Playnite, os programas da lista **Programas a fechar no fim
  da transmissão** (tela Geral) e tudo que já estava aberto antes da transmissão. Depois que o jogo fecha, o combo fica parado
  por 5 s, para não atingir o que volta para a frente.
- **Jogo como administrador:** o app não é administrador e o Windows não deixa ele fechar sozinho um programa que
  é. Com a permissão da seção abaixo, o combo fecha esses jogos também. Se o Playnite está com "Run as elevated" no
  Sunshine, os jogos dele ficam todos elevados; se o jogo não precisa disso, o melhor é desmarcar "Run as elevated"
  no app do Playnite, no Sunshine.
- **Mudar o combo ou o tempo:** na tela **Controle** (menu à esquerda) clique em **Gravar**, segure os botões do novo combo
  e solte tudo. O app avisa se a combinação não vale (de 2 a 4 botões, nunca Start + Select juntos, nunca igual à
  do outro combo). Os botões **−** e **+** mudam o tempo de segurar, e a barra mostra, ao vivo, quanto você já segurou.
  Se houver transmissão e o combo estiver ligado, segurar até o fim faz mesmo o que o combo faz.

### Fechar jogos de administrador (opcional)

Alguns jogos só abrem como administrador. Para o app conseguir fechá-los e congelá-los sem ele mesmo virar administrador, na
tela **Geral**, em **Jogos que rodam como administrador**, clique em **Permitir fechar jogos de administrador** e
confirme o aviso do Windows (uma vez só).

- **O que isso faz:** copia o `SunshineHelper.Elevated.exe` para `C:\Program Files\SunshineHelper` e cria uma
  tarefa agendada chamada "SunshineHelper Close Elevated Game". Ela só roda quando o app pede, e só age sobre um jogo
  que roda como administrador, é seu, tem janela e foi aberto pelo Sunshine.
- **Desfazer:** botão **Remover**, no mesmo lugar (outro aviso do Windows). Apaga a tarefa e a cópia.
- **Depois de atualizar o app:** se a tela disser que o app foi atualizado depois da permissão, clique em **Atualizar**.
- **"Precisa reinstalar":** a permissão foi criada por uma versão antiga e não é usada até você clicar em
  **Reinstalar** (um aviso do Windows).
- **"Algo da permissão sumiu":** a cópia ou a tarefa foi removida, talvez pelo antivírus. Confira o histórico do
  antivírus e clique em **Reinstalar**. O app não restaura nada da quarentena nem cria exceções.
- **Conta sem administrador:** a função fica indisponível.
- **Com a permissão ligada,** o combo funciona igual para esses jogos: pede para fechar, e a segunda segurada
  encerra. Encerrar um jogo de administrador encerra só o jogo, não os programas que ele abriu. As proteções
  continuam valendo.
- **Sem a permissão,** o combo não fecha esses jogos, e o overlay abre sem congelá-los.
- **Se o log disser que a tarefa recusou,** o motivo vem junto. Por exemplo, "not started by Sunshine": o jogo não
  foi aberto pelo Sunshine (nem pelo Playnite que o Sunshine abriu).
- **Se aparecer um código:** `40` o aviso do Windows não deu administrador; `41` o app não achou o
  `SunshineHelper.Elevated.exe` ao lado dele; `42` não deu para copiar ou apagar em `Program Files` (feche o que
  estiver usando o arquivo e tente de novo); `43` o Agendador de Tarefas recusou; `44` não deu para ler a sua conta
  do Windows; `45` o aviso do Windows foi aprovado com **outra** conta de administrador (aprove com a sua);
  `46` a pasta em `Program Files` não é segura (é um atalho para outro lugar) e nada foi instalado; `30` erro
  inesperado.

## Extensão do Playnite (opcional, recomendada)

A extensão é um complemento pequeno que conta ao app o que o Playnite está fazendo. Sem ela, o app continua aplicando o perfil e
devolvendo o PC, mas os avisos mostram o nome do arquivo do jogo, e a tela de espera não aparece quando um jogo está abrindo.

1. Na tela **Geral**, na seção **Extensão do Playnite**, confira a pasta de dados do Playnite. No Playnite instalado, o app
   já a preenche (`%AppData%\Playnite`); no portátil, é a própria pasta do programa. **Escolher…** abre a janela de pastas.
   O app só aceita uma pasta que tenha `config.json` ou a pasta `library`.
2. Clique em **Instalar** e **reinicie o Playnite**.
3. Pronto. Para tirar, clique em **Remover** (e reinicie o Playnite). Quando o app trouxer uma versão nova da extensão, o
   botão vira **Atualizar**.

O que ela faz:

- conta ao app quando um jogo está abrindo, abriu ou fechou, com o nome, a capa, a pasta e o número do processo dele;
- durante a transmissão, ajusta opções do Playnite para ele continuar na tela quando um jogo abre ou fecha, e as devolve no fim;
- durante a transmissão, segura por um instante (até 0,15 s) os cliques dos analógicos, para o combo do overlay não abrir os
  filtros do Playnite;
- acrescenta ao menu do Playnite o item **SunshineHelper: Restaurar o PC**, que devolve a tela, o HDR e o limite de FPS.

Ela troca arquivos pequenos com o app em `%LOCALAPPDATA%\SunshineHelper`, não usa a rede e só roda dentro do Playnite. O app só
escreve na pasta `Extensions\SunshineHelper.PlayniteBridge`, e nunca em uma pasta de mesmo nome que não seja a dele.

**Música do Playnite:** enquanto um jogo aberto pelo Playnite roda na transmissão, o app silencia o Playnite no volume por
aplicativo do Windows, e tira o mudo quando o jogo fecha ou a transmissão acaba. Se você já o tinha silenciado, nada muda. Se
preferir desligar esse recurso (tela **Geral**, **Recursos**) e a música voltar por baixo do jogo depois de uma troca de
resolução ou HDR, desmarque no Playnite em tela cheia: menu › **Configurações** › **Áudio** › **Silenciar quando em segundo
plano**.

## Overlay pelo controle (L3 + R3)

Durante uma transmissão, segure **L3 + R3 por 3 segundos** (apertar os dois analógicos), e um painel abre na direita da tela, por
cima do jogo. Ele vem **ligado** e se controla só pelo controle: o direcional move, **LB** e **RB** trocam de aba, **A** escolhe
e **B** volta ou fecha. Enquanto ele está aberto, o jogo fica congelado (imagem e som) por até 10 minutos.

| Aba | O que tem |
|---|---|
| **Início** | O jogo aberto e há quanto tempo a transmissão dura. **Voltar ao Playnite**, **Fechar o jogo** e **Encerrar sessão**. Se o perfil limita o FPS e o RTSS está fechado, a linha **RTSS fechado** o abre |
| **Perfis** | Troca de perfil na hora, sem pergunta. **Criar perfil para este aparelho** aparece quando o aparelho não tem perfil próprio |
| **Ajustes e recursos** | Resolução, HDR, limite de FPS, **Telemetria do RTSS** (os números de desempenho sobre o jogo) e **Mouse** (mostrar ou esconder) |
| **Janelas** | As janelas abertas, como no Alt + Tab, para trazer à frente, fechar ou finalizar |
| **Atalhos** | Envia teclas ao jogo |
| **Controle** | Os dois combos: botões, tempo de segurar e para quem valem |
| **Problema** | **Restaurar agora**, **Modo desktop** e **Gerar relatório** |

Na aba **Início**, o **LB** leva direto à aba **Problema**.

### Voltar, fechar e encerrar

- **Voltar ao Playnite** traz o Playnite para a frente e deixa o jogo congelado atrás, por até 10 minutos.
- **Fechar o jogo** pergunta antes e pede para o jogo fechar, como clicar no X dele. Se ele não fechar, escolha de novo em até
  15 segundos para encerrá-lo.
- **Encerrar sessão** pergunta antes, pede para o jogo e o Playnite fecharem e termina a transmissão, sem o menu do Moonlight.
  Uma tela "Encerrando a sessão" cobre tudo até ela acabar, também quando você sai pelo menu do Playnite. A linha fica apagada
  quando a transmissão não abriu o Playnite pelo porteiro (por exemplo, no app Desktop).
- **Jogo que não fecha:** com a janela ainda aberta depois de 15 segundos, a tela pergunta se você quer encerrar o jogo ou vê-lo.
  Se a janela sumiu e o programa ficou preso, o app o encerra 45 segundos depois. Vale também para o combo de fechar o jogo e para
  "Sair do Jogo" no Moonlight. Se você saiu pelo menu do jogo, ele pergunta antes. Jogo de administrador preso sem janela não é
  encerrado.
- **Outro programa segurando a transmissão:** uma loja que o Playnite abriu (como a Battle.net) recebe o pedido para fechar e,
  depois de 15 segundos, é encerrada. Outro programa com janela, ou um da sua lista de protegidos, nunca é encerrado sozinho: a
  tela pergunta. O que já estava aberto antes da transmissão não é tocado.

### Telas de espera

Enquanto a transmissão conecta e um jogo abre ou fecha, uma tela do app cobre o Windows no monitor principal. Se demorar mais de
15 segundos, ela mostra uma saída no **B** ("Voltar ao Playnite" ou "Ver a tela"). Para continuar esperando, não aperte nada.

### Perfis e ajustes

- **Ajustes:** esquerda e direita mudam o valor, **A** aplica tudo junto, **Y** volta aos valores do perfil e **B** sai sem
  aplicar. **Original** é como estava antes da transmissão. Trocar o HDR com a transmissão rolando faz a tela reconectar: a
  imagem pode demorar alguns segundos para voltar.
- **Salvar no perfil:** depois de aplicar com **A**, o **X** grava no perfil em uso só o que você mudou à mão, para valer nas
  próximas transmissões. Ele mostra cada mudança e pergunta antes. "Original" vira "Deixar como está", e "Sem limite" de FPS fica
  de fora, porque o perfil não guarda esse valor.
- **Criar perfil para este aparelho**, a última linha de **Perfis**, cria um perfil com o que está em uso. O perfil padrão não
  muda. Com o perfil padrão em uso, o **X** de **Ajustes e recursos** faz o mesmo.
- O fim da transmissão sempre volta ao estado de antes de conectar, qualquer que seja o perfil ou o ajuste em uso.

### Janelas e atalhos

- **Janelas:** **A** traz a janela à frente, **X** pede para ela fechar, como clicar no X, e **Y** finaliza o programa. X e Y
  perguntam antes; quando um botão não vale, a tela diz por quê. O X não vale para o Windows, o Sunshine, este app e o Playnite.
  O Y também não vale para a sua lista de protegidos nem para programas de administrador abertos antes da transmissão.
- **Atalhos:** de fábrica, Alt + F4, Alt + Tab, Win + D e Esc. O overlay fecha, o foco volta ao jogo e as teclas são enviadas.
  Você cria, edita e apaga na tela **Atalhos** do app. Um jogo aberto como administrador ignora essas teclas.

### Problema: consertar sem sair da transmissão

- **Restaurar agora** devolve a resolução, o HDR e o limite de FPS ao que eram antes, **sem encerrar a transmissão**. Os combos
  param até a próxima transmissão.
- **Modo desktop** mostra o Windows para você corrigir um erro, como uma loja travada. Não abra jogos por ali. O jogo fica
  pausado por até 10 minutos, e um cartão no canto da tela tem o botão "Voltar ao Playnite". Para clicar com o controle, ligue o
  modo mouse do Moonlight: no Xbox, View + Menu e "Enter Mouse Mode"; nos outros aparelhos, segure Menu por 1 segundo. Com um
  jogo de administrador aberto, ele não abre: feche o jogo antes.
- **Gerar relatório** guarda no PC um arquivo para investigar o problema (veja "Problemas", no fim).

### Combos

- **Mudar ou desligar:** na tela **Controle** do app você grava outro combo, muda o tempo, desliga o overlay ou a troca de foco.
  O combo do overlay não pode ser igual ao de fechar o jogo.
- **Gravar pelo próprio overlay:** na aba **Controle**, escolha **Mudar os botões** e depois **Só neste perfil** ou **Em todos os
  perfis**. Solte tudo, aperte e segure os botões novos e solte: **A** salva, **X** grava de novo, **B** cancela (10 s sem apertar
  cancela sozinho). Um combo novo **do overlay** só vale depois de você segurá-lo uma vez, em até 15 s; sem isso, fica o de antes,
  para você não ficar trancado fora.
- **Combo por perfil:** na tela **Perfis**, em **Editar perfil**, a aba **Controle** mostra os combos daquele aparelho. Serve, por
  exemplo, para um celular cujo controle já usa View + Y para parear. O combo gravado ali só vale depois de **Salvar**.
- **Combo que incomoda menos:** os botões do combo também chegam ao jogo no instante em que você aperta. Se isso atrapalhar, grave
  um combo com os gatilhos, como **LT + RT + View**: eles quase nunca fazem algo em menus.

### Foco e tela cheia

- **Foco:** o app põe o overlay na frente e devolve o jogo quando você fecha. Se o Windows recusar, o overlay funciona assim
  mesmo, mas o jogo também pode receber os botões. Sobre um jogo de administrador, é preciso a permissão da tela **Geral**.
- **Jogo em tela cheia exclusiva:** nesse modo o Windows pode esconder o overlay. Se acontecer, use a tela cheia em janela do
  jogo.
- **Sobre o Playnite, sem jogo aberto:** em casos raros o overlay para por até cerca de meio segundo. Os botões apertados nesse
  tempo não se perdem.

## O que o app não cobre

- **Problemas do Sunshine com o monitor.** O app não liga, não acorda nem troca o monitor: ele só muda
  resolução, HDR e limite de FPS do **monitor principal** e devolve tudo no fim. Se o Sunshine precisa que o
  monitor fique ligado ou ativo durante a transmissão (ou deixa a tela em um estado estranho), isso é do Sunshine
  e do Windows, e o app não corrige.
- **Monitor sem HDR.** Se o monitor principal não suporta HDR, a função de HDR não funciona: o app se recusa a
  ligar o HDR com uma mensagem clara, avisa no Painel e no `app.log` e a transmissão continua **sem HDR**. Nesse
  caso, deixe o HDR do perfil como "Deixar como está".
- **Taxa de atualização:** o app não a muda (só resolução, HDR e limite de FPS).
- **Mais de um monitor:** planejado para uma versão futura; até lá, o app age só sobre o monitor principal.
- O que já foi testado, e em que aparelho, está em `docs/testes/INDICE.md`, no GitHub.

## Como saber se funcionou

- No **Painel**: "Transmissão ativa" durante a transmissão e "Nenhuma transmissão ativa" depois.
- A tela **Dispositivos** lista os aparelhos que já conectaram e o perfil de cada um.
- A tela **Log** mostra o registro do app, que fica em `%LOCALAPPDATA%\SunshineHelper\logs` (`app.log`).
- Se o Sunshine for finalizado no meio da transmissão, o app restaura a tela sozinho em poucos segundos.

## Problemas

Abra uma issue no GitHub com o pacote de diagnóstico: um arquivo de texto com o que o app, o Sunshine, o Playnite e o Windows
registraram. Gere-o em **Gerar relatório**, na tela **Log**, no menu da bandeja ou na aba **Problema** do overlay. Nada é enviado
sozinho, e os dados sensíveis são ocultados, mas **leia o arquivo antes de compartilhar**.

- **"O Trigger sumiu":** se o `SunshineHelper.Trigger.exe` que o Sunshine está configurado para rodar não existir mais (o
  antivírus pode tê-lo posto em quarentena), o app mostra uma notificação e um texto no **Painel**. Ele confere ao abrir e a cada
  30 s; só avisa, não restaura nada.
