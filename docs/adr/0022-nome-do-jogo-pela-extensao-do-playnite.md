# 0022. Nome do jogo nos avisos, contado por uma extensão do Playnite

- Status: proposta (2026-11-29)
- Data: 2026-11-29
- Complementa: 0016 (fechar o jogo e o aviso), 0019 (pausar o jogo) e 0021 (tela Janelas)

## Contexto

O aviso de fechar o jogo, a tela Janelas e o log mostram o **nome do processo** (`SuperOdysseyRecomp`, `wonder`).
O autor pediu o nome que o Playnite mostra ("Super Mario Odyssey").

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
  'Super Mario Odyssey'?") e o log, junto do processo (`'Super Mario Odyssey' (SuperOdysseyRecomp)`). Nome de jogo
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
- Um script do app roda dentro do Playnite. Ele é curto, aberto e só escreve um arquivo do próprio app.
- No Playnite 11 a API de extensões pode mudar; se a extensão parar, o app volta ao nome do processo sem erro, e o
  ADR é revisto.
