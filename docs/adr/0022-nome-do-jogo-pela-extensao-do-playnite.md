# 0022. Nome do jogo nos avisos, contado por uma extensão do Playnite

- Status: aceita (2026-11-29); seção 5 substituída pela seção 6 (2026-12-05); quanto à linguagem da extensão, substituída por 0035 (2026-12-11)
- Data: 2026-11-29
- Complementa: 0016 (fechar o jogo e o aviso), 0019 (pausar o jogo) e 0021 (tela Janelas)

## Contexto

O aviso de fechar o jogo, a tela Janelas e o log mostram o **nome do processo** (`jr2-process`, `bravo`).
O autor pediu o nome que o Playnite mostra ("JR2").

A primeira ideia, registrada no roadmap, era **ler a biblioteca do Playnite** (`library\games.db`) e achar o jogo
pelo caminho do processo. A conferência no código aberto do Playnite 10 derrubou a ideia:

- O Playnite abre cada arquivo do banco com o LiteDB 4.1.4 em `Mode=Exclusive`
  (`source/Playnite/Database/Collections/ItemCollection.cs`), e o LiteDB 4.1.4 abre o arquivo com
  `FileShare.None` nesse modo (`LiteDB/Engine/Disks/FileDiskService.cs`). Enquanto o Playnite está aberto, nenhum
  outro programa lê nem copia o arquivo, e durante a transmissão o Playnite está sempre aberto.
- O formato é interno e o Playnite 11 está sendo reescrito do zero (README do Playnite), então mesmo uma leitura que
  funcionasse quebraria sem aviso.

O que o Playnite oferece de forma pública são as **extensões**. Uma extensão em script (PowerShell 5.1, que o
Playnite roda dentro dele, com `ExecutionPolicy Bypass`) recebe o evento `OnGameStarted`, que traz o jogo (`Game.Name`,
`Game.InstallDirectory`) e o número do processo iniciado (`StartedProcessId`, que pode faltar conforme o jeito de
abrir o jogo). As extensões ficam em `%AppData%\Playnite\Extensions` na versão instalada e em `Extensions` dentro da
pasta do programa na versão portátil.

Respostas do autor (2026-11-29):

1. O nome vem de uma **extensão do Playnite** feita para este app.
2. A extensão é instalada por um **botão no app** (tela Geral), com a pasta do Playnite configurável.

## Decisão

### 1. A extensão

- Extensão em script, `SunshineHelper.PlayniteBridge`, com dois arquivos (`extension.yaml` e `SunshineHelper.psm1`),
  dentro do zip do app na pasta `playnite-extension`. Código aberto no repositório, como o resto.
- **`OnGameStarted`:** grava `%LOCALAPPDATA%\SunshineHelper\playnite-game.json` com só isto: `schemaVersion` 1,
  `name` (o nome do jogo no Playnite), `processId` (`StartedProcessId`, 0 quando não vier), `installDirectory` e
  `startedAt` (UTC). Grava num arquivo temporário e troca de nome, para o app nunca ler pela metade.
- **`OnGameStopped`:** apaga o arquivo.
- Tudo dentro de `try/catch`: um erro na extensão **nunca** atrapalha o Playnite (o script roda na linha dele). Não
  lê nem escreve mais nada, não abre rede, não chama programa.

### 2. O app

- Na Application, um leitor do arquivo (falso nos testes) e uma regra pura que diz o nome de um processo:
  1. o registro vale para o processo quando o `processId` é o dele, ou quando o executável dele está dentro de
     `installDirectory` (jogos abertos por um programa intermediário, em que o `StartedProcessId` é o intermediário);
  2. senão, ou sem arquivo, ou com arquivo quebrado, fica o **nome do processo**, como hoje.
- O arquivo é tratado como **dado**, não como ordem: até 4 KB, JSON válido, nome cortado em 80 caracteres e sem
  caracteres de controle. O nome **só aparece**: nunca decide o que é fechado, pausado ou protegido (essas regras
  continuam pelo processo, ADR 0016).
- Onde o nome aparece: o aviso de fechar o jogo (ADR 0016), as confirmações da tela Janelas (ADR 0021, "Finalizar
  'JR2'?") e o log, junto do processo (`'JR2' (jr2-process)`). Nome de jogo
  não é dado pessoal como título de janela, então pode ir para o log.
- Sem a extensão, tudo funciona como hoje.

### 3. O botão na tela Geral

- Seção **Extensão do Playnite**: a pasta de dados do Playnite (já preenchida com `%AppData%\Playnite` quando existe;
  na versão portátil, a pasta do programa), **Instalar ou atualizar** e **Remover**, e a situação (não instalada,
  instalada, versão antiga).
- O app só escreve em `<pasta>\Extensions\SunshineHelper.PlayniteBridge\` e só aceita uma pasta que pareça a do
  Playnite (tem `config.json` ou a pasta `library`). Depois de instalar, avisa: "reinicie o Playnite".
- Configuração nova opcional no `settings.json` (`playnite.folder`); o `schemaVersion` continua 1.

### 4. PRs

| PR | O que entra | Nível |
|---|---|---|
| L1 | A extensão (dois arquivos) no repositório e no zip; na Application, o leitor do registro e a regra do nome, com testes; o nome no aviso de fechar o jogo, nas confirmações da tela Janelas e no log | Sonnet · médio |
| L2 | A seção da tela Geral (pasta, instalar, remover, situação), textos em pt-BR e en, README, guia e roteiro de teste | Sonnet · médio |

### 5. Adendo (2026-11-30, aceito pelo autor): a extensão silencia a música do modo tela cheia durante o jogo

**Problema (teste da `preview.19` no PC, 2026-11-30):** com um jogo aberto pelo Playnite em tela cheia, trocar o HDR
(pelo overlay) faz a música de fundo do Playnite voltar a tocar por baixo do jogo. O log mostra o overlay na frente
antes, 1 s e 3 s depois da troca (`focus: …`), e o Sunshine não registra nada de áudio: não é o foco, é o próprio
Playnite reiniciando a música quando a tela muda de modo.

**Decisão:** a extensão usa a opção pública do Playnite `ApplicationSettings.Fullscreen.IsMusicMuted` (a mesma do botão
de silenciar a música do modo tela cheia):

1. **`OnGameStarted`**, só no modo tela cheia (`ApplicationInfo.Mode`): se a música **não** está silenciada, grava a nota
   `%LOCALAPPDATA%\SunshineHelper\playnite-music-muted.json` (`schemaVersion` 1 e a hora) e depois silencia. A nota vem
   antes, para que uma falha no meio deixe no máximo uma nota com a música ainda ligada, o que não faz mal.
2. **`OnGameStopped`:** se a nota existe, liga a música de novo e apaga a nota.
3. **`OnApplicationStarted`:** o mesmo, para o caso de o Playnite fechar ou cair com o jogo aberto.
4. **A escolha da pessoa fica:** música já silenciada antes do jogo não ganha nota e não é ligada depois. Se a pessoa
   silenciar durante o jogo, a música volta ao fechar o jogo (não dá para separar as duas coisas; aceito).
5. **Dois jogos ao mesmo tempo:** o segundo não mexe em nada (a música já está silenciada); a música volta quando o
   primeiro fechar. Caso raro, aceito.
6. Nada muda no app: ele não lê a nota. A extensão passa para a versão 0.2.0, e a tela Geral mostra **Atualizar**.

**Alternativas:** o app pausar ou silenciar o processo do Playnite pelo mixer de volume do Windows (mexe num programa que
não é o jogo e no áudio do sistema); tirar a música nas configurações do Playnite (a pessoa perde a música no menu).

### 6. Adendo (2026-12-05, aceito pelo autor): a causa é a opção "Silenciar quando em segundo plano"; a extensão para de mexer na música

**Problema (D-MUSICA-TELA):** com a extensão 0.2.0, a música continuou voltando ao trocar resolução e HDR pelo overlay
(`preview.22`). O registro de quem passa pela frente (F-5) mostrou que o Playnite **não** vem para a frente na troca, e o
`playnite.log` registra `Detected screen settings changes` no mesmo instante.

**Causa, pelo código público do Playnite 10:**
- Ao abrir um jogo em tela cheia, o próprio Playnite já silencia a música (`GamesEditor`, `IsMusicMuted = true`). A nota
  `playnite-music-muted.json` nunca apareceu: a extensão 0.2.0 encontrava a música já silenciada e não fazia nada.
- Na troca de tela, o Playnite só reposiciona a janela (`SetViewSizeAndPosition`). Com a opção **Silenciar quando em
  segundo plano** (`MuteInBackground`) marcada, a mudança de "app ativo" religa a música **sem olhar** o `IsMusicMuted`
  (`FullscreenApplication`, `PropertyChanged` de `IsActive`). Ativo para o Playnite não é estar na frente.
- **Prova no PC (2026-12-05, AP2):** com a opção desmarcada, a troca de resolução e HDR não trouxe a música de volta.

**Decisão:**
1. A extensão passa para a **0.3.0** sem o código de música (seções 5.1 a 5.5 deixam de valer). No `OnApplicationStarted`
   ela só apaga uma nota velha da 0.2.0, sem mexer na música. O nome do jogo segue igual.
2. O contorno é do usuário: desmarcar **Silenciar quando em segundo plano** (Playnite em tela cheia › Configurações ›
   Áudio). O guia e as notas da versão explicam. Efeito colateral: sem jogo aberto, a música segue tocando com o Playnite
   atrás de outra janela.
3. O defeito é do Playnite: com a licença do autor, o projeto abre um aviso (issue) no repositório do Playnite.

**Alternativas:** o app desmarcar a opção sozinho pelo assistente, com antes, depois e Desfazer (P8): exige editar
`fullscreenConfig.json` com o Playnite fechado; fica como ideia para um marco futuro. A extensão silenciar de novo depois
de cada troca: a API pública só tem `IsMusicMuted`, que precisaria ir a falso e voltar a verdadeiro, com um "pulo" de
música a cada troca; descartada. Ler a opção por reflexão dentro do Playnite: não é meio oficial (P5); descartada.

**Riscos:** quem não ler o guia continua ouvindo a música na troca (sem dano ao PC; P2 intacto). Uma versão futura do
Playnite pode corrigir o defeito; o contorno então deixa de ser necessário.

### 7. Adendo (2026-12-06, M11, aceito pelo autor): campo `source` e PID conferido

1. O arquivo ganha `source`: a biblioteca de onde o Playnite abriu o jogo (`game.Source.Name`; vazio quando não há).
   Campo **aditivo**: `schemaVersion` continua 1 e leitores antigos o ignoram. É só informação, não decide nada.
2. `GameNameResolver.ConfirmedProcessId()` devolve o PID do arquivo **somente** se o processo existe e começou até 1 minuto
   depois de `startedAt` (o Playnite nem sempre informa um PID válido, e o número pode ser reaproveitado). Senão devolve
   nulo e quem chama usa a árvore de processos. Nada é feito ao processo; o uso para congelar é do Q2 (ADR 0029).

## Alternativas consideradas

- **Ler o `games.db`:** impossível com o Playnite aberto (trancado), e o formato é interno. Ver o contexto.
- **Copiar o banco ao abrir o app ou pelo backup automático do Playnite:** ficaria velho e depende de o Playnite estar
  fechado ou de uma opção do usuário.
- **Descrição do executável** (Detalhes do arquivo): sem configurar nada, mas muitos jogos deixam o campo vazio ou
  genérico. Pode virar uma segunda reserva depois, se fizer falta.
- **Título da janela do jogo:** quase sempre o nome, às vezes com versão ou nome técnico, e não pode ir para o log.
- **Extensão em C# (plugin):** mais recursos, mas exige compilar contra o SDK do Playnite e uma DLL a mais no zip.
  O script basta para dois eventos.
- **Cópia manual da extensão:** mais simples no app, mas o autor preferiu o botão.

## Consequências

- Quem usa o Playnite e instala a extensão vê o nome do jogo nos avisos; os outros, nada muda.
- O app passa a escrever numa pasta do Playnite, só quando a pessoa aperta o botão, e só na pasta da extensão.
- Um script do app roda dentro do Playnite. Ele é curto, aberto e só escreve arquivos do próprio app; desde o adendo
  da seção 5, também liga e desliga o "silenciar a música" do modo tela cheia, e só a música que ele mesmo silenciou.
- No Playnite 11 a API de extensões pode mudar; se a extensão parar, o app volta ao nome do processo sem erro, e o
  ADR é revisto.

## Adendo (2026-12-12, E23c)
Processo cujo nome é o nome do jogo do registro sem espaços e sinais (`ALPHAResonant` = "ALPHA Resonant") também é o jogo:
em jogo de loja o registro pode apontar para o programa da loja e a pasta pode não bater. Só letras e números, nome
inteiro igual; vale só para o texto mostrado.
