# Game Streaming Helper: como usar

Este guia vale para a `v0.3.0-preview.2`, uma versão **de teste**; a estável mais nova é a `v0.2.0`. Quando uma transmissão do
Sunshine começa, o app aplica o perfil do aparelho (resolução, HDR, limite de FPS pelo RTSS) e, quando ela acaba, devolve tudo
como estava. Durante a transmissão, um painel aberto pelo controle (o **overlay**) deixa você cuidar do PC sem teclado nem mouse.
O app **não é assinado**. Ele vem em zip e, desde a `v0.3.0-preview.1`, também com um **instalador** (`Setup.exe`).

> **O app mudou de nome.** Até a `v0.2.0-rc.1` ele se chamava SunshineHelper. Se você já o usava, siga "Vindo do SunshineHelper",
> logo abaixo: são alguns passos a mais, uma vez só.

## Preview, candidata e estável

São três degraus, como um prato que vai do teste na cozinha até o cardápio:

| Degrau | Nome no GitHub (exemplo) | O que é |
|---|---|---|
| **Preview** (prévia) | `v0.3.0-preview.2` | Versão de teste, publicada para experimentar o que é novo |
| **Candidata** | `v0.2.0-rc.2` | A que pode virar a definitiva; daqui em diante só entram correções |
| **Estável** | `v0.2.0` | A aprovada no teste; é a última candidata, sem mudanças |

## Baixar e instalar

1. No GitHub, abra a página do projeto e clique em **Releases** (coluna da direita).
2. Na versão desejada (as de teste têm o selo **Pre-release**), em **Assets**, clique no arquivo `.zip` para baixar.
3. No PC, feche o Game Streaming Helper que estiver aberto (ícone na bandeja, clique direito, **Sair**).
4. Descompacte o zip **inteiro** na sua pasta do app (por exemplo `C:\Programas\GameStreamingHelper`), substituindo os arquivos e a
   pasta `playnite-extension`, e abra o `GameStreamingHelper.exe`. Deu certo se o ícone volta à bandeja e os seus perfis continuam lá.
   Se nada abrir, confira se o `PresentationFramework.dll` está na mesma pasta: sem ele o app não abre e o Windows não avisa.
5. Na tela **Geral**, se aparecer **Atualizar** ou **Reinstalar** na extensão do Playnite ou na permissão de administrador,
   clique. Depois de atualizar a extensão, reinicie o Playnite.

### Com o instalador (a partir da `v0.3.0-preview.1`)

O instalador põe o app no lugar certo, cria o atalho no Menu Iniciar e aparece em **Aplicativos instalados**, no Windows. Não pede administrador.

1. Em **Assets**, baixe o arquivo que termina em `Setup.exe` e abra-o. Se o Windows mostrar "O Windows protegeu o computador", clique em
   "Mais informações" e "Executar assim mesmo", se você confia na origem.
2. Se você usava o zip, feche antes o app dele (bandeja, **Sair**). Deu certo se o app abre com os seus perfis.
3. Confira os comandos do Sunshine: eles devem apontar para a pasta fixa, como no passo 2 da seção "Pasta fixa para o Trigger e o porteiro". Nunca
   aponte o Sunshine para a pasta `GameStreamingHelperApp`: ela é trocada a cada versão. Depois de uma transmissão completa, você pode apagar
   a pasta do zip.

**Para passar a uma versão mais nova**, há dois caminhos. As configurações e os perfis continuam iguais nos dois.

- **Pelo app:** uma vez por dia, fora da transmissão, ele procura uma versão estável mais nova na página do projeto no GitHub e avisa perto do relógio. Na linha **Atualizações**, também em **Geral**, clique em **Baixar** e depois em **Atualizar
  agora**: o app fecha e abre de novo sozinho. Deu certo se aparece o aviso "App atualizado". Se a versão nova não entrar, a sua continua funcionando.
- **À mão:** baixe e abra o `Setup.exe` da versão nova, sem transmissão no ar. Preview nova é sempre à mão: o app só avisa de versão estável.

### Vindo do SunshineHelper (até a `v0.2.0-rc.1`)

O Windows, o Sunshine e o Playnite ainda conhecem o app pelo nome antigo. Por isso:

1. Feche o app antigo, o SunshineHelper (ícone na bandeja, clique direito, **Sair**). Com ele aberto, o app novo avisa e não abre.
2. Descompacte o zip numa **pasta nova** (por exemplo `C:\Programas\GameStreamingHelper`), sem apagar a antiga, e abra o
   `GameStreamingHelper.exe`. Deu certo se os seus perfis estão lá: o app copia as configurações na primeira abertura.
3. Troque os comandos no Sunshine. O **Painel** mostra cada comando com o nome antigo, onde ele fica e o texto novo, com um
   botão **Copiar**. Deu certo se o aviso some do Painel. **Até trocar, a transmissão começa sem perfil.**
4. Se você usa a extensão do Playnite: feche o Playnite, também na bandeja (perto do relógio: clique direito, **Sair**), e, na tela
   **Geral**, clique em **Atualizar**. A antiga sai e a nova entra.
5. Se você permitiu fechar jogos de administrador: na tela **Geral**, clique em **Reinstalar** e confirme o aviso do Windows. A
   tarefa e a cópia antigas são apagadas junto.
6. Depois de uma transmissão completa sem problemas, você pode apagar a pasta antiga do app e a pasta `%LOCALAPPDATA%\SunshineHelper`.
   Se ainda quiser poder voltar à versão anterior, guarde as duas.

**Iniciar com o Windows** se acerta sozinho. O Windows pode mostrar de novo o aviso do SmartScreen, porque para ele os programas
são novos.

### Vindo da `v0.1.0`

Siga também os passos acima, porque a `v0.1.0` usa o nome antigo.

- O arquivo de configurações é convertido para um formato novo, que a `v0.1.0` não lê. Uma cópia de antes da conversão fica em
  `%LOCALAPPDATA%\GameStreamingHelper\backups\settings-v2-antes-da-migracao.json`. O original continua na pasta antiga.
- O app passa a cuidar de mais coisas durante a transmissão: esconde o mouse, a barra de tarefas e a área de trabalho, silencia
  o Playnite enquanto um jogo roda e abre a Steam em silêncio. Tudo volta no fim, e cada item pode ser desligado na tela
  **Geral** (veja "Ligar e desligar recursos").

## Marcar o teste (a issue)

Uma **issue** é um cartão de anotações no GitHub; dá para marcar pelo celular.

1. No GitHub, abra **Issues** e a issue **Teste da** seguida do nome da versão que você instalou (por exemplo, **Teste da
   v0.3.0-preview.2**).
2. Toque nas caixas do que funcionou e escreva o aparelho usado e as observações.
3. Algo falhou: **New issue** › **Problema / Bug**. Teve uma ideia: **New issue** › **Ideia / Feature request**.

## Ligar e desligar recursos

Na tela **Geral**, estes recursos têm uma chave. Ela vale na hora, sem reiniciar o app:

- **Recursos:** silenciar o Playnite enquanto um jogo roda, ocultar a barra de tarefas, a tela preta atrás de tudo e esconder o
  mouse.
- **Lojas de jogos:** quais lojas o app abre em silêncio no começo da transmissão. Só a Steam vem ligada.
- **Debug:** ferramentas para investigar um problema.
- **Recursos em teste:** só aparece quando há um recurso novo que ainda não terminou os testes. Agora não há nenhum.

Os sete que estavam ali na `v0.3.0-preview.1` terminaram os testes e vêm ligados: a pasta fixa para os programas que o Sunshine abre, o aviso de
versão nova, os cartões **Programas** e **Configuração do Sunshine**, a tela **Saúde** com o assistente, o modo resgate e o perfil para aparelho
novo. Os principais têm uma seção abaixo. Nenhum instala programas ou muda o Sunshine sem o seu clique. Quem tinha desligado um deles continua com ele desligado.

A lista completa, com o que cada chave faz, fica em `docs/interruptores.md`, no GitHub.

### Jogo que não deve ser pausado

O overlay sempre congela o jogo enquanto está aberto (a tela **Controle** mostra "Obrigatório"). Jogos online podem cair, e
alguns com anticheat não podem ser congelados. Um programa de loja (Steam, Battle.net, Xbox) nunca é congelado: se o jogo ainda está
abrindo, o overlay aparece sem pausar nada. Para um jogo específico não ser congelado:

1. Feche o Game Streaming Helper (bandeja, **Sair**) e abra `%LOCALAPPDATA%\GameStreamingHelper\settings.json` no Bloco de Notas.
2. Dentro de `"controller"` › `"overlay"`, ponha o nome do programa do jogo (como no Gerenciador de Tarefas, sem `.exe`):
   `"pauseExceptions": ["MeuJogo"]`.
3. Salve e abra o Game Streaming Helper. Deu certo se a tela **Controle** mostra "1 jogo" em **Exceções**.

## Voltar à versão anterior

As versões até a `v0.2.0-rc.1` têm o nome antigo, SunshineHelper, e usam a pasta de configurações antiga. O que você mudou
depois de atualizar não está nela.

1. Na tela **Geral** do app novo, desmarque **Iniciar com o Windows** e clique em **Remover** na permissão de administrador e na
   extensão do Playnite, se você as usa.
2. Feche o app novo (bandeja, **Sair**): os dois não abrem juntos.
3. Abra o `SunshineHelper.exe` da pasta antiga. Se você a apagou, não dá para voltar: as versões com o nome antigo
   não estão mais na página **Releases**.
4. No Sunshine, troque `GameStreamingHelper` pelo nome antigo, `SunshineHelper`, nos comandos, e ajuste o caminho da pasta.
5. Na tela **Geral** do app antigo, ligue de novo o que você usava: iniciar com o Windows, extensão e permissão de administrador.

## Desinstalar

Se você usou o **instalador**, siga os mesmos passos e, no lugar de apagar a pasta do app, use Configurações do Windows › **Aplicativos** ›
**Aplicativos instalados** › **Game Streaming Helper** › **Desinstalar**. Se houver uma transmissão no ar, o app devolve o PC antes de sair (só uma
loja, como a Steam, pode continuar aberta: feche-a por ela mesma). As configurações e a pasta fixa ficam: enquanto os comandos estiverem no
Sunshine, a transmissão continua abrindo, sem perfil.

1. Na tela **Geral**, se você ligou: desmarque **Iniciar com o Windows** e clique em **Remover** na permissão de jogos de
   administrador e na extensão do Playnite. Se o app ajustou o Sunshine, clique em **Desfazer** no cartão **Configuração do Sunshine**.
2. Feche o app pela bandeja (**Sair**).
3. Se ainda estiverem lá, no Sunshine, apague de **Command Preparations** os dois comandos do `GameStreamingHelper.Trigger.exe` (e os opcionais que
   abrem o app, se você os colocou). Se você usou o porteiro, recoloque no campo **Command** do app o caminho do
   Playnite.
4. Apague a pasta do app e a pasta `%LOCALAPPDATA%\GameStreamingHelper` (configurações e registros). Se você usou o app com o nome
   antigo, apague também a pasta `%LOCALAPPDATA%\SunshineHelper`.
5. Se você usou o botão **Reparar** do limite de FPS: clique com o botão direito no arquivo `Profiles\Global`, na pasta
   do RTSS, abra **Propriedades** › **Segurança** e remova a entrada da sua conta.

## O que muda o PC, e com o quê

- O **Playnite** é o único launcher (a "estante" que abre os jogos) com que o app trabalha.
- O **RTSS** é o único limitador de FPS usado.
- **Planejado, ainda não existe:** vários monitores e monitor virtual.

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
(um perfil por aparelho e um overlay para mudar do sofá) e um guia: [Guia de ajuste](https://github.com/joaovpaes/GameStreamingHelper/wiki/Ajuste-por-jogo).

**Um exemplo real (o setup do autor).** Um PC com monitor QHD 180 Hz com HDR (FPS travado em 171 no RTSS, jogos no
máximo e com geração de quadros quando existe) transmitido para uma TV 4K 60 Hz pelo Moonlight no Xbox (4K 60 Hz,
cerca de 80 Mbps, HDR10, áudio 5.1). Em cada jogo, o autor coloca 4K, deixa o perfil do Game Streaming Helper limitar a
transmissão a 60 FPS para ter bom ritmo de quadros e desliga a geração de quadros, que fica ruim com FPS limitado. O
seu conjunto vai pedir os próprios testes.

## O que vem no zip

- `GameStreamingHelper.exe`: o app (fica na bandeja do Windows). Não precisa instalar o .NET.
- `PresentationFramework.dll`: parte do app, da Microsoft. Precisa ficar na mesma pasta do `GameStreamingHelper.exe`. Ela vai separada
  para o RTSS reconhecer o app e não aplicar no overlay o limite de quadros do jogo.
- `GameStreamingHelper.Trigger.exe`: o auxiliar que o Sunshine chama no começo e no fim da transmissão.
- `GameStreamingHelper.Elevated.exe`: usado só se você permitir fechar jogos de administrador (veja mais abaixo); o Sunshine nunca o executa.
- `GameStreamingHelper.LaunchWait.exe`: o porteiro, que abre o Playnite e faz a transmissão acabar quando ele fecha (veja "Fechar o
  Playnite encerra a transmissão" abaixo).
- `playnite-extension`: a extensão que liga o Playnite ao app (veja "Extensão do Playnite" abaixo).
- `LICENSE`, `THIRD_PARTY_LICENSES.md` (licenças do que vem junto) e este `LEIA-ME.md`.

Confira o zip com o `SHA256SUMS.txt` da página da versão (no PowerShell: `Get-FileHash .\arquivo.zip`; o valor
tem de ser igual ao do arquivo).

## Limites desta versão (leia antes)

- **Sem assinatura de código:** o Windows mostra "O Windows protegeu o computador" (SmartScreen). Clique em
  "Mais informações" e "Executar assim mesmo", se você confia na origem.
- **Com o zip:** descompacte numa pasta sua (por exemplo `C:\Programas\GameStreamingHelper`) e abra o
  `GameStreamingHelper.exe`.
- **O app precisa estar aberto antes da transmissão.** Se estiver fechado, o auxiliar desiste em 2 s e a
  transmissão começa sem perfil. Para abrir junto com o Windows, já na bandeja, marque na tela **Geral** a opção
  **Iniciar com o Windows** (não precisa de administrador; também dá para desligar em
  Configurações do Windows, Aplicativos, Inicializar). Se você já tinha um atalho em `shell:startup`, apague-o.
  Atenção: o Windows abre o app a partir da pasta em que ele está; se você mover a pasta, abra o `.exe` de lá
  uma vez e o app corrige o caminho sozinho.
- **Só o monitor principal** é tratado: resolução, HDR e telas de espera.
- **Jogo em tela cheia exclusiva:** a imagem pode piscar quando a resolução muda, e a tela pode cair para a resolução do PC. Quando
  o jogo fecha, a resolução da transmissão volta (na `v0.2.0`, só na próxima transmissão). O PC volta ao normal no fim. Para evitar, deixe o jogo em janela sem borda (passo 7 de **Configurar**).
- **Overlay sobre jogo a 60 quadros por segundo:** em monitor de taxa variável (como o FreeSync), o painel às vezes entra menos
  fluido, a cerca de 75 quadros por segundo. A saída, os botões e a pausa do jogo não mudam.
- Testado até agora só em Windows 11 com o Sunshine para Windows, RTSS 7.3.x e Playnite.

## Configurar (uma vez)

1. Abra o `GameStreamingHelper.exe`. Na tela **Geral**, informe o caminho do `sunshine.log` do Sunshine (botão
   **Procurar...**). No Sunshine, em **Configuration** › **General**, o nível de log deve ser **Debug** (o app avisa no Painel se
   estiver baixo).
2. Na tela **Perfis**, crie um perfil (nome do aparelho como aparece no Moonlight, resolução, HDR, limite de FPS).
   Um perfil marcado como padrão vale quando nenhum nome bate.
3. No Sunshine (página web, **Applications**, o app que abre o Playnite, **Command Preparations**), adicione:
   - **Do:** `"C:\caminho\da\pasta\GameStreamingHelper.Trigger.exe" start`
   - **Undo:** `"C:\caminho\da\pasta\GameStreamingHelper.Trigger.exe" end`

   Coloque os dois só nesse app. Sem eles, a transmissão de outro app do Sunshine (a área de trabalho, por exemplo) não
   aciona o Game Streaming Helper.
   O auxiliar lê sozinho o nome e as configurações do aparelho que o Sunshine envia. Funciona com ou sem
   a caixa **Elevated** (coluna **Run as Admin**).
   **Opcional, para o caso de esquecer o app fechado:** acrescente, **antes** do `Trigger start`, um comando
   **Do** que abre o app sem travar o Sunshine (que espera cada comando terminar):
   `cmd /c if exist "C:\caminho\da\pasta\GameStreamingHelper.exe" start "" "C:\caminho\da\pasta\GameStreamingHelper.exe"` (deixe a caixa
   **Elevated** desmarcada, para o app abrir na sua conta; o `if exist` evita que a transmissão falhe se o app não estiver mais lá). Com o instalador, a
   pasta é `C:\Users\SEU_USUARIO\AppData\Local\GameStreamingHelperApp\current`. O app abre em alguns segundos e o auxiliar só espera 2 s, então, se o app estava fechado,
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
7. **Recomendado nos jogos (boa prática, não obrigatório):** antes de transmitir, instale o jogo pela loja dele, abra-o uma vez no PC e
   deixe-o em **janela sem borda**, com a frequência (Hz) do monitor do PC se ele oferecer essa opção nesse modo. O passo a passo e os
   motivos estão em `docs/ajuste-por-jogo.md`, no GitHub.

## Ajuste do Sunshine por marca da placa de vídeo

- **AMD (recomendado):** o cartão **Configuração do Sunshine**, na tela Geral, faz isto por você (veja "Deixar o app ajustar o Sunshine"). À mão: na página do Sunshine, em **Configuration**, ponha `6400000` em **AMF Max AU Size (bits)**, na parte **AMD AMF Encoder**, e em **AV1 Support**,
  na parte **Advanced**, escolha a opção que não anuncia o AV1. Salve e aplique. Serve para a imagem falhar menos quando a rede perde dados. É o que o autor usa, numa
  RX 9070 XT. Para voltar, apague o número e escolha a opção marcada como recomendada.
- **NVIDIA:** deixe no padrão. Só se a imagem congelar e o som continuar: desligue o **Agendamento de GPU acelerado por hardware**, nas configurações de vídeo do Windows, e
  reinicie o PC.
- **Intel:** deixe no padrão (não testado pelo autor). Se a transmissão ficar lenta depois de atualizar o driver, escolha **HEVC** no Moonlight.

## Fechar o Playnite encerra a transmissão (porteiro, opcional)

O porteiro é um programa pequeno que abre o Playnite no lugar do Sunshine e só sai quando não sobrar nenhum Playnite em tela
cheia aberto. Assim, fechar o Playnite encerra a transmissão, mesmo que ele já estivesse aberto antes.

Ele é opcional, mas é por ele que o app sabe que a transmissão é a do Playnite. **Sem o porteiro, estes recursos não
funcionam:** esconder o mouse, a barra de tarefas e a área de trabalho, **Encerrar sessão** e **Modo desktop**.

O app faz a troca por você: veja "Deixar o app ajustar o Sunshine". À mão:

1. No Sunshine (página web, **Applications**, o app do Playnite, **Edit**), no campo **Command**, troque o caminho do
   Playnite por (as duas partes entre aspas):

   `"C:\caminho\da\pasta\GameStreamingHelper.LaunchWait.exe" "C:\Users\SEU_USUARIO\AppData\Local\Playnite\Playnite.FullscreenApp.exe"`

   Argumentos que você já usava no Playnite vão depois do segundo caminho. Não mude a **Working Directory**.
   No lugar do caminho do Playnite, você também pode escrever `--playnite`: o porteiro o encontra sozinho, mesmo que ele mude de pasta.
2. Confira em **Command Preparations** que **Do** termina em `GameStreamingHelper.Trigger.exe" start` e **Undo** em
   `GameStreamingHelper.Trigger.exe" end`, sem aspas depois de `start` e de `end`.
3. Salve.

Se o Playnite já estiver aberto quando a transmissão começa, sem jogo rodando, o porteiro pede para ele fechar e o abre de novo
em tela cheia. Se ele estava em modo janela, a área de trabalho pode aparecer por alguns segundos, e o modo janela volta no fim,
alguns segundos depois de a tela cheia fechar.

Para voltar ao que era, recoloque no campo **Command** só o caminho do Playnite. No `app.log` o porteiro grava uma
linha `launchWait:` ao abrir e outra ao sair. Se o Playnite não aparecer em 30 s, ele sai e a transmissão acaba. Se
você mover a pasta do app, corrija o caminho no Sunshine.

## Pasta fixa para o Trigger e o porteiro

O app guarda uma cópia do Trigger e do porteiro numa pasta que não muda e a atualiza sozinho, nunca durante a transmissão. Com os comandos do
Sunshine apontando para ela, você não precisa corrigi-los a cada versão. O cartão **Configuração do Sunshine** faz essa troca por você; para fazer à mão:

1. Com o app aberto, aperte **Windows + R**, cole `%LOCALAPPDATA%\GameStreamingHelper\bin` e tecle **Enter**. Deu certo se a pasta tem o
   `GameStreamingHelper.Trigger.exe` e o `GameStreamingHelper.LaunchWait.exe`. Se ela não abrir, espere a transmissão acabar e tente de novo.
2. No Sunshine, em **Applications**, clique em **Edit** no app que abre o Playnite, troque a pasta nos comandos (use o nome do seu usuário), deixe a
   caixa **Elevated** (coluna **Run as Admin**) desmarcada e clique em **Save**:
   - **Do:** `"C:\Users\SEU_USUARIO\AppData\Local\GameStreamingHelper\bin\GameStreamingHelper.Trigger.exe" start`
   - **Undo:** `"C:\Users\SEU_USUARIO\AppData\Local\GameStreamingHelper\bin\GameStreamingHelper.Trigger.exe" end`
   - **Command**, se você usa o porteiro: `"C:\Users\SEU_USUARIO\AppData\Local\GameStreamingHelper\bin\GameStreamingHelper.LaunchWait.exe"`,
     seguido do caminho do Playnite, como já estava.

Para voltar atrás, volte os comandos para a pasta do app. A cópia pode continuar lá.

## Conferir se o PC está pronto: tela Saúde

A tela **Saúde** diz, item por item, o que está certo e o que falta para transmitir, com um botão para corrigir.

1. Abra **Saúde**, no menu, entre **Atalhos** e **Geral**. Um número amarelo no menu diz quantos itens precisam de atenção. Um item azul é só informação: nada está errado.
2. Clique no botão do item. **Corrigir**, **Instalar** e **Atualizar** resolvem ali mesmo; **Ver mudanças** abre o cartão do Sunshine, com o antes e o depois;
   **Abrir o Playnite** leva ao que só você pode escolher lá dentro: a configuração inicial ou o controle da tela cheia. Deu certo se o item passa a mostrar **Ok**.

O app confere ao abrir, quando você abre a tela, depois de cada conserto e 10 segundos depois de cada transmissão. Durante a transmissão, nada é conferido nem
mudado. "Não deu para conferir" não é um problema: só diz que o Windows não respondeu.

## Deixar o PC pronto de uma vez: assistente (opcional)

O assistente junta num lugar só o que a tela Saúde conserta item por item. Nada muda antes de você clicar em **Aplicar**.

1. Abra **Saúde** e clique em **Rodar o assistente**. Deu certo se abre a janela **Vamos deixar tudo pronto**.
2. Siga os passos **Detectar**, **Componentes** e **Propor**. Eles mostram o que foi achado, o que falta e o que mudaria no Sunshine, com o valor de hoje e o novo.
   Se nenhum aplicativo do Sunshine abre o Playnite, o assistente propõe criar um: é ele que aparece no Moonlight.
3. Clique em **Aplicar** e responda **Sim** ao Windows. Ele pergunta uma vez só. Deu certo se cada linha termina com **Pronto**.

4. Em **Verificar**, clique em **Testar**: a tela principal muda para 1280 × 720 por 10 segundos e volta sozinha, como numa transmissão. Deu certo se você viu a
   troca; clique em **Sim, mudou**. O teste é opcional.
5. A conclusão diz se falta algo que só você pode fazer, e se atualiza quando você volta para ela. Dali também saem o tema Solaris (opcional) e o
   [guia do Playnite](https://github.com/joaovpaes/GameStreamingHelper/wiki/Guia-do-Playnite): bibliotecas, capas, controle e extensões.

O assistente também abre sozinho uma vez, na primeira vez que a janela do app aparece. Feche-o se não quiser usá-lo agora: nada muda.

**Desfazer**, na linha do Sunshine, devolve a configuração de antes. Os programas instalados ficam; para tirar um deles, use os Aplicativos instalados do Windows.
Se uma parte não funcionar, a linha diz o motivo. Clique em **Voltar** e aplique de novo: o app só repete o que falta.

Se o assistente instalou o Sunshine agora, falta criar o usuário e a senha na página dele. Se instalou o Playnite, abra-o uma vez e siga a configuração inicial: antes
dela, a tela cheia não abre na transmissão. Se você já usa o Playnite portátil, informe a pasta dele na tela
**Geral** antes de começar; sem isso, o app instala outro.

## HDR na transmissão

O HDR precisa de três partes, e a linha **HDR** da tela Saúde só informa a primeira:

1. **Uma tela com HDR no PC.** Sem ela, a transmissão funciona, mas sem HDR.
2. **O perfil do aparelho** com o HDR em **Ligar** ou **Seguir o cliente**. O app liga o HDR do Windows no começo e o devolve ao que era no fim.
3. **HDR ligado no Moonlight**, num aparelho com tela HDR.

Cores lavadas ou escuras demais? Desligue o HDR no Moonlight e compare. O app não mexe no codificador de vídeo do Sunshine.

## Instalar e atualizar Playnite, Sunshine, controle virtual e RTSS (opcional)

O app pode instalar os quatro programas com que trabalha e avisar quando sair uma versão nova já conferida pelo projeto.

1. Na tela **Geral**, ache o cartão **Programas**, logo abaixo de **Mais opções**.
2. Falta algum? Clique em **Instalar** na linha dele, ou em **Instalar o que falta**. Se o Windows pedir permissão de administrador, escolha **Sim**. Deu
   certo se a linha mostra **Instalado**.
3. Se o Sunshine foi instalado agora, clique em **Abrir a página** e crie o usuário e a senha dele. O navegador avisa que a página não é segura: é normal,
   porque ela é deste PC.

**Versão nova:** o app avisa perto do relógio. No cartão, clique em **Baixar** e depois em **Atualizar agora**. Nada é baixado nem instalado durante a
transmissão. O RTSS precisa estar fechado, e os jogos também.

**"O site não respondeu":** o endereço de onde o programa vem está fora do ar. Se outros sites abrem, não é problema do seu PC. Os outros programas são
instalados mesmo assim; tente de novo mais tarde.

**O que o app não faz:** não desinstala esses programas (use **Aplicativos**, nas Configurações do Windows), não troca um Sunshine que veio do instalador
antigo e não atualiza um Playnite portátil. Nesses dois casos, a linha explica o que fazer.

## Deixar o app ajustar o Sunshine (opcional)

O app mostra o que falta mudar no Sunshine para os dois trabalharem juntos, com o valor de antes e o de depois, e faz a mudança quando você clica.

1. Na tela **Geral** do app, ache o cartão **Configuração do Sunshine**, em **Mais opções**.
2. Leia o que muda e desligue o que você não quiser. Clique em **Aplicar** e escolha **Sim** no aviso do Windows. O Sunshine fecha e abre de novo. Deu
   certo se o cartão diz **Tudo certo**.
3. No aparelho, abra o Moonlight e escolha **Playnite**. Deu certo se ele abre em tela cheia.

**O que ele muda, e só isso:** o Sunshine deixa de mexer na tela, porque quem faz isso é o perfil do aparelho. Se nenhum aplicativo do Sunshine abre o Playnite em tela
cheia, o app cria um, chamado **Playnite**. Se já existe, ele passa a abrir pelo porteiro (veja "Fechar o Playnite encerra a transmissão") e a avisar o app quando
a transmissão começa e termina. Se você já tinha esses comandos em outra pasta, eles passam para a pasta fixa. O controle criado pelo Sunshine passa a ser sempre o de Xbox
360, pelo ViGEmBus, que é o que o overlay lê; sem o ViGEmBus no PC, o cartão avisa. O registro do Sunshine passa a anotar mais detalhes, porque é nele que o app vê quando
o aparelho sai e volta. Com uma placa AMD, o cartão também recomenda um ajuste de vídeo (veja "Ajuste do Sunshine por marca da placa de vídeo"), só com o que você ainda
não escolheu.

O Playnite precisa estar no PC. Se o seu é portátil, informe a pasta dele antes, na tela **Geral**, em **Extensão do Playnite**. Se o Sunshine já tem um aplicativo chamado
Playnite que abre outra coisa, o cartão pede para você mudar o nome dele.

**Capas no Moonlight:** no mesmo cartão, escolha a imagem do **Playnite** e do **Resgate (Rescue)** entre três desenhos. No Playnite, a imagem que você já usa continua até você
escolher outra, e o botão **Escolher imagem…** aceita uma sua (PNG, JPG ou WebP). A imagem só muda quando você clica em **Aplicar**. Deu certo se ela aparece no Moonlight; se a
antiga continuar lá, feche o Moonlight e abra de novo.

**Para voltar atrás:** clique em **Desfazer** no mesmo cartão. O que você mudou no Sunshine depois continua como está. Uma cópia dos arquivos de antes fica
em `C:\Program Files\GameStreamingHelper\sunshine` até você desfazer.

Nada é mudado durante a transmissão. Se o Sunshine não voltar a abrir com a mudança, o app devolve os arquivos sozinho e avisa.

## Travou e você está longe do PC: modo resgate (opcional)

O modo resgate é um segundo aplicativo na lista do Moonlight, para quando o jogo, o Playnite ou este app trava. Ele devolve o PC ao normal mesmo com o app travado.

1. Na tela **Geral** do app, no cartão **Configuração do Sunshine**, deixe ligado **Pôr o modo resgate no Moonlight**.
2. Clique em **Aplicar** e escolha **Sim** no aviso do Windows. Deu certo se o Moonlight mostra **Resgate (Rescue)** ao lado do Playnite.
3. Travou? No Moonlight, **encerre** a transmissão que está aberta e abra **Resgate (Rescue)**. Uma tela mostra cada passo; no fim, use o controle para
   abrir o Playnite, fechar o que travou, gerar um relatório ou sair.

**O que ele faz:** solta o jogo pausado, devolve a tela, o HDR, o som e o limite de quadros ao que eram, e abre o app de novo. Ele não fecha o seu jogo nem o Playnite
sem você pedir. O item **Restaurar o PC**, no menu do Playnite (em tela cheia: **View** › **Extensões** › **Game Streaming Helper**), abre a mesma tela. **O que ele não faz:** não reinicia o PC e não conserta um Sunshine parado; sem o Sunshine, o Moonlight não conecta.

**Para tirar:** clique em **Desfazer** no cartão **Configuração do Sunshine**. O Desfazer tira tudo o que o app pôs no Sunshine.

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
  é. Com a permissão da seção abaixo, o combo fecha esses jogos também. Se o app do Playnite está com **Run as Admin** marcado no
  Sunshine, os jogos dele ficam todos elevados; se o jogo não precisa disso, o melhor é desmarcar **Run as Admin**
  nesse app, no Sunshine.
- **Mudar o combo ou o tempo:** na tela **Controle** (menu à esquerda) clique em **Gravar**, segure os botões do novo combo
  e solte tudo. O app avisa se a combinação não vale (de 2 a 4 botões, nunca Start + Select juntos, nunca igual à
  do outro combo). Os botões **−** e **+** mudam o tempo de segurar, e a barra mostra, ao vivo, quanto você já segurou.
  Se houver transmissão e o combo estiver ligado, segurar até o fim faz mesmo o que o combo faz.

### Fechar jogos de administrador (opcional)

Alguns jogos só abrem como administrador. Para o app conseguir fechá-los e congelá-los sem ele mesmo virar administrador, na
tela **Geral**, em **Jogos que rodam como administrador**, clique em **Permitir fechar jogos de administrador** e
confirme o aviso do Windows (uma vez só).

- **O que isso faz:** copia o `GameStreamingHelper.Elevated.exe` para `C:\Program Files\GameStreamingHelper` e cria uma
  tarefa agendada chamada "GameStreamingHelper Close Elevated Game". Ela só roda quando o app pede, e só age sobre um jogo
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
  `GameStreamingHelper.Elevated.exe` ao lado dele; `42` não deu para copiar ou apagar em `Program Files` (feche o que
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
- acrescenta ao menu do Playnite o item **Game Streaming Helper › Restaurar o PC** (em tela cheia, dentro de **Extensões**), que devolve a tela, o HDR e o limite de FPS. Com o modo resgate ligado, ele abre a tela do resgate.

Ela troca arquivos pequenos com o app em `%LOCALAPPDATA%\GameStreamingHelper`, não usa a rede e só roda dentro do Playnite. O app só
escreve na pasta `Extensions\GameStreamingHelper.PlayniteBridge`, e nunca em uma pasta de mesmo nome que não seja a dele.

**Música do Playnite:** enquanto um jogo aberto pelo Playnite roda na transmissão, o app silencia o Playnite no volume por
aplicativo do Windows, e tira o mudo quando o jogo fecha ou a transmissão acaba. Se você já o tinha silenciado, nada muda. Se
preferir desligar esse recurso (tela **Geral**, **Recursos**) e a música voltar por baixo do jogo depois de uma troca de
resolução ou HDR, desmarque no Playnite em tela cheia: menu › **Configurações** › **Áudio** › **Silenciar quando em segundo
plano**.

## Overlay pelo controle (L3 + R3)

Durante uma transmissão, segure **L3 + R3 por 3 segundos** (apertar os dois analógicos), e um painel abre na esquerda da tela, por
cima do jogo. Ele vem **ligado** e se controla só pelo controle: o direcional move, **LB** e **RB** trocam de aba, **A** escolhe
e **B** volta ou fecha. Enquanto ele está aberto, o jogo fica congelado (imagem e som) por até 10 minutos.

| Aba | O que tem |
|---|---|
| **Início** | O jogo aberto e há quanto tempo a transmissão dura. **Voltar ao Playnite**, **Fechar o jogo** e **Encerrar sessão**. Se o perfil limita o FPS e o RTSS está fechado, a linha **RTSS fechado** o abre |
| **Perfis** | Troca de perfil na hora, sem pergunta. **Criar perfil para este aparelho** aparece quando o aparelho não tem perfil próprio |
| **Ajustes e recursos** | Resolução, HDR, limite de FPS (com a dica de quais ficam regulares no monitor do PC), **Telemetria do RTSS** (os números de desempenho sobre o jogo) e **Mouse** (mostrar ou esconder) |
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
15 segundos (25 ao conectar), ela mostra uma saída no **B** ("Voltar ao Playnite" ou "Ver a tela"). Para continuar esperando, não
aperte nada.

### Perfis e ajustes

- **Ajustes:** esquerda e direita mudam o valor, **A** aplica tudo junto, **Y** volta aos valores do perfil e **B** sai sem
  aplicar. **Original** é como estava antes da transmissão. Trocar o HDR com a transmissão rolando faz a tela reconectar: a
  imagem pode demorar alguns segundos para voltar.
- **Salvar no perfil:** depois de aplicar com **A**, o **X** grava no perfil em uso só o que você mudou à mão, para valer nas
  próximas transmissões. Ele mostra cada mudança e pergunta antes. "Original" vira "Deixar como está", e "Sem limite" de FPS fica
  de fora, porque o perfil não guarda esse valor.
- **Criar perfil para este aparelho**, a última linha de **Perfis**, cria um perfil com o que está em uso. O perfil padrão não
  muda. Com o perfil padrão em uso, o **X** de **Ajustes e recursos** faz o mesmo. Depois, teste o aparelho com um jogo por
  10 minutos e ajuste o jogo: essa parte fica com você ([guia](ajuste-por-jogo.md)).
- O fim da transmissão sempre volta ao estado de antes de conectar, qualquer que seja o perfil ou o ajuste em uso.

### Janelas e atalhos

- **Janelas:** **A** traz a janela à frente, **X** pede para ela fechar, como clicar no X, e **Y** finaliza o programa. X e Y
  perguntam antes; quando um botão não vale, a tela diz por quê. O X não vale para o Windows, o Sunshine, este app e o Playnite.
  O Y também não vale para a sua lista de protegidos nem para programas de administrador abertos antes da transmissão.
  No próprio jogo, o overlay sai da tela e o Playnite volta, como no **Fechar o jogo**.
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
- **Jogo em tela cheia exclusiva:** nesse modo o Windows pode esconder o overlay. Se acontecer, use a janela sem borda do jogo (ou
  "tela cheia em janela").
- **Logo depois de abrir:** em casos raros o overlay para uma vez por até cerca de meio segundo, quase sempre sobre o Playnite sem jogo
  aberto. Os botões apertados nesse tempo não se perdem.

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
- A tela **Log** mostra o registro do app, que fica em `%LOCALAPPDATA%\GameStreamingHelper\logs` (`app.log`).
- Se o Sunshine for finalizado no meio da transmissão, o app restaura a tela sozinho em poucos segundos.

## Problemas

Abra uma issue no GitHub com o pacote de diagnóstico: um arquivo de texto com o que o app, o Sunshine, o Playnite e o Windows
registraram. Gere-o em **Gerar relatório**, na tela **Log**, no menu da bandeja ou na aba **Problema** do overlay. Nada é enviado
sozinho, e os dados sensíveis são ocultados, mas **leia o arquivo antes de compartilhar**.

- **"O Trigger sumiu":** se o `GameStreamingHelper.Trigger.exe` que o Sunshine está configurado para rodar não existir mais (o
  antivírus pode tê-lo posto em quarentena), o app mostra uma notificação e um texto no **Painel**. Ele confere ao abrir e a cada
  30 s; só avisa, não restaura nada. Na pasta fixa é igual: o app não põe de volta o arquivo que o antivírus tirou. Depois de
  resolver no antivírus, feche o app, apague a pasta `%LOCALAPPDATA%\GameStreamingHelper\bin` e abra o app de novo.
