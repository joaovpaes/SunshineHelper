# 0035. Extensão do Playnite em C# (Playnite 11 remove PowerShell); canal de eventos com o app

- Status: aceita (2026-12-11, "pode seguir" do autor à divisão E12a a E12d e ao canal pelo arquivo)
- Data: 2026-12-11
- Marco: 0.2 (E12)
- Relacionados: 0022 (extensão atual em script; quanto à linguagem, substituída por esta), 0025 (escopo Playnite),
  0034 (transições; nota do spike S2), 0029 (alvo pela extensão)

## Contexto

- A extensão atual (ADR 0022) é um script **PowerShell** que conta o nome do jogo ao app. O **Playnite 11 remove as
  extensões PowerShell**: a extensão precisa ser reescrita em C#.
- O plano das transições (ADR 0034) e do overlay (ADR 0029) depende de avisos que só a extensão pode dar a tempo:
  "jogo iniciando" (no clique em Jogar, antes de o Playnite sair da tela, com origem, pasta de instalação, caminho da
  capa e PID), "início cancelado" e "jogo parou".
- A extensão também aplica e devolve os ajustes de sessão do Playnite (tabela do ADR 0034) e abre o resgate pelo
  Playnite (M10, M11).
- O spike S2 (nota no ADR 0034) mostrou que as opções da sessão só existem nas classes concretas do Playnite, sem
  escrita pelo SDK público.

## Decisão

1. **Plugin genérico em C# para o Playnite 10** (`Type: GenericPlugin`), .NET Framework 4.6.2, compilado contra o
   pacote `PlayniteSDK` 6.20.0 (MIT; o mesmo SDK do Playnite 10.67). O pacote do app leva só a DLL da extensão e o
   `extension.yaml`; o `Playnite.SDK.dll` é do próprio Playnite e nunca é copiado. Mesmo `Id` do manifesto
   (`SunshineHelper_PlayniteBridge`) e mesma pasta, para o instalador do app (ADR 0022, seção 3) reconhecer e
   atualizar a versão em script.
2. **Lógica separada da casca.** Tudo o que a extensão decide e grava fica em `Core/`, sem tipos do Playnite, testado
   num projeto .NET 10 que compila esses arquivos como fonte. A casca (`PlayniteBridgePlugin`) só repassa os eventos e
   engole qualquer erro (roda na thread do Playnite). Quando o Playnite 11 trouxer o SDK novo, troca-se a casca.
3. **Canal: o arquivo `playnite-game.json`** na pasta de dados do app, gravado em arquivo temporário e renomeado
   (opção A do autor). O app já vigia esse arquivo; o aviso vale com o app fechado; não abre entrada nova para outros
   programas (P4, P11). Os avisos novos (E12b) sobem o `schemaVersion` com leitura das duas versões pelo app.
4. **Atualizar com o Playnite aberto não estraga a instalação.** A DLL fica travada enquanto o Playnite roda; o
   instalador primeiro renomeia a pasta antiga (falha inteira, sem mudar nada, se um arquivo estiver em uso) e só então
   copia a nova. O erro aparece na tela como hoje.
5. **Divisão:** E12a (paridade com o script, este ADR), E12b (avisos e capa, atrás de interruptor), E12c (ajustes do
   Playnite durante a sessão, pelo snapshot; primeiro prova no PC se a mudança vale com o Playnite aberto; senão, com o
   Playnite fechado e backup), E12d (abrir o resgate pelo menu do Playnite).

## Alternativas consideradas

- **Canal direto (pipe) até o app:** um pouco mais rápido, mas é mais uma entrada a proteger e o aviso se perde com o
  app fechado. Descartado.
- **Esperar o SDK do Playnite 11:** ainda não publicado; o Playnite 10 é o que as pessoas usam hoje. Descartado.
- **Copiar `Playnite.SDK.dll` do Playnite instalado para compilar:** amarra a compilação ao PC do autor (P9). O pacote
  NuGet oficial resolve na CI.

## Consequências

- O ADR 0022 recebe "quanto à linguagem da extensão, substituída por 0035"; o contrato do arquivo continua o dele.
- A versão da extensão passa a 1.0.0: quem tem a 0.3.0 (script) vê "desatualizada" e atualiza pelo botão de sempre.
- Risco aceito (P5): o plugin amarra-se à versão do SDK; o Playnite recusa plugin compilado com SDK mais novo que o
  dele, por isso o pacote fica no SDK do Playnite 10 mais antigo suportado.
- Prova no PC (2026-12-11, Playnite 10.67): o log do Playnite mostra "Loaded plugin: SunshineHelper bridge, version
  1.0.0" e a extensão apagou a nota antiga na abertura.

## Adendo de 2026-12-11 · E12b: avisos e capa (extensão 1.1.0)

- **Dois arquivos, um por assunto.** `playnite-game.json` continua existindo **só enquanto um jogo roda** (o mudo do
  Playnite e o porteiro dependem disso, ADR 0063): sobe para `schemaVersion` 2 e ganha `coverPath` (caminho da capa que o
  Playnite já guarda; vazio = sem capa). Os avisos vão para um arquivo novo, `playnite-event.json` (`schemaVersion` 1):
  `event` = `starting` (clique em Jogar, antes de o Playnite sair da tela), `cancelled` ou `stopped`, mais nome, pasta,
  origem, `coverPath` e `at`. O app lê os schemas 1 e 2 do registro; o aviso é do tipo `PlayniteNotice`. Gravar o "parou"
  no próprio registro foi descartado: o app trata "o arquivo existe" como "jogo aberto".
- **Interruptor `playnite.notices`** (desligado na primeira preview). A extensão lê a chave do `settings.json` do app a
  cada evento (sem biblioteca JSON no .NET Framework 4.6.2): desligado, grava só o registro do E12a (schema 1, mesmos
  bytes); ligado, vale a partir do próximo jogo, com o Playnite aberto.
- **Capa:** só o caminho de um arquivo que o Playnite já tem (`Database.GetFullFilePath`, conferido que existe); a extensão
  não lê, copia nem baixa imagem, e o caminho não vai ao log (ADR 0060, seção 38.3). Quem usa a capa é a cortina (E23).
- Nada no app consome os avisos ainda: E23 (cortina) e E27 (overlay Início). A extensão passa a 1.1.0.
