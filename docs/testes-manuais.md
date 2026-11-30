# Testes manuais

O que o CI não consegue verificar sozinho: Infrastructure e UI, por mexerem em
Windows de verdade (vídeo, HDR, RTSS, processos, janelas), não têm teste
automático até a Fase 2 (`docs/fase1-plano.md`, "Riscos desta fase"). O CI
confirma que o código compila; só a máquina do autor confirma que ele
funciona.

Cada item abaixo corresponde a um PR. Marque quando tiver testado na própria
máquina; um PR com item aqui pendente ainda não está validado de ponta a
ponta, mesmo com o CI verde.

## Pendências (atualizado em 2026-11-23, à tarde)

Rodada de 2026-11-23 no PC do autor (Sunshine 2026.914, RX 9070 XT, tela 2560x1440):

**Passou**
- Tela Perfis (PR 11b), sem transmitir: lista vazia, criar perfil, erro de resolução com `1920`, "Seguir o
  dispositivo" desliga a caixa, renomear mantém o `id`, troca de idioma.
- Launcher, campos da tela Geral (PR 10b): `abc` dá "Atraso inválido"; `Playnite.FullscreenApp.exe` é salvo
  sem `.exe`.
- Tempo de início da transmissão: imagem no celular em ~3 s (portão, item 4).
- App encerrado à força com transmissão ativa: ao abrir o app de novo a tela voltou, o HDR desligou e o
  Playnite foi fechado (portão, item 2).
- PC reiniciado com transmissão ativa: sem problemas no Painel (portão, item 3).
- Aviso de nível de log: aparece com o Sunshine em Info. Só aparece depois de reiniciar o **app**, não só o
  Sunshine (melhoria futura: reler o log quando ele for recriado). O log do Sunshine confirma o formato real:
  `config: 'min_log_level' = 1` é Debug.
- Restaurar ao encerrar a sessão: a tela voltou ao normal e o Playnite fechou depois do `/cancel`.
- **PR 34 (HDR antes da resolução), 2026-11-23 14:26:** perfil 1920x1080 fixo com HDR ligado. Durante a
  transmissão a tela ficou em 1920x1080 com HDR ativado. O `app.log` mostra `hdr` antes de `display` e a releitura
  aos 3 s com "unchanged since" (antes: "SOMETHING CHANGED IT"). Ao encerrar (Quit), `launcher`, `display` e
  `hdr` foram revertidos sem erro e a tela voltou a 2560x1440 sem HDR.
- Atraso do launcher `30001`: aparece "Atraso inválido" (0 a 30000).
- **PR 12d (relatório de diagnóstico), 15:19:** versão `1.0.0` (sem `<ip>`), IP da descrição virou `<ip>`,
  nome de usuário e IPs reais ausentes, `uniqueid` redigido.
- **PR 13a (falha de um módulo vira aviso), 15:49:** sem administrador, perfil 1920x1080 + HDR + FPS 60.
  `apply module 'fps': Failed` (sem permissão), `revert module 'fps': ok`, `with 1 warning(s)`; tela em
  1920x1080 com HDR; Painel com "Não foi aplicado nesta transmissão: Limite de FPS"; RTSS no limite original;
  ao encerrar, só `launcher`, `display` e `hdr` revertidos.
- **PR 13b (sessão anterior presa), 2026-11-23 16:23:** transmissão normal às 16:21; com a tela em 1920x1080 + HDR,
  `sunshinesvc.exe` foi finalizado pelo Gerenciador de Tarefas (sem Undo) e o SunshineHelper ficou aberto. Ao
  iniciar o Sunshine e transmitir de novo, o `app.log` mostra `session-start found a previous session on disk;
  restoring it first`, os 3 `revert module ... ok`, os `apply module` e a resposta `applied` com o aviso "Uma
  sessão anterior que não foi encerrada foi restaurada antes desta.". O Quit seguinte voltou tudo ao normal.
  (Reabrir o app antes, como numa tentativa anterior, testa só a restauração da inicialização, não o 13b.)

- **PR 15a (RTSS só em memória), 18:01:** sem administrador, opção 6 com limite 60 no Death Stranding. O RTSS
  aceitou e a releitura confirmou, mas o jogo seguiu em ~170 FPS e o arquivo `Profiles\Global` não mudou (mesmo
  hash). Conclusão: o caminho só em memória não serve; segue para o 15b (ADR 0012). A ferramenta compilou e rodou.

- **PR 15b-1 (permissão só no perfil global do RTSS, ADR 0012), 18:21:** sem administrador, opção 7 pediu o UAC
  (aceito) e terminou com "seu usuário já pode gravar"; opção 3 com 60: o jogo travou em 60 FPS; opção 5 devolveu
  o limite (estava em 171). A suposição do ADR 0012 (o RTSS regrava o arquivo no mesmo lugar) está confirmada.

- **PR 15b-2 (avisos e botão "Reparar"), ponta a ponta, 2026-11-23 18:40-18:53:** sem administrador, com o app novo.
  Permissão retirada com `icacls ... /remove:g`; em Perfis (FPS "Valor fixo" 60) apareceu o aviso com o botão
  "Reparar"; o UAC pediu uma vez e saiu "Pronto: o app já pode gravar o limite de FPS do RTSS.". Transmissão com o
  RTSS fechado: o Painel avisou que o RTSS não está aberto; com ele aberto o aviso sumiu e o jogo ficou em 60 FPS.
  Ao encerrar (Quit), voltou ao limite anterior (163 FPS no OSD) e à resolução 2560x1440. Observação: a janela do
  RTSS seguiu mostrando 171 no campo "Framerate limit" mesmo com o limite valendo (a janela não relê o perfil);
  não clicar nela durante a transmissão.

- **PR 16 (restaurar sozinho quando o Sunshine encerra, ADR 0013), 19:14-19:15:** transmissão com o perfil "Sala TV 4k"
  (1920x1080, HDR, FPS 60); `sunshine.exe` finalizado pelo Gerenciador de Tarefas com o SunshineHelper aberto. O
  `app.log` mostra `watching 1 Sunshine process(es)` 1 s depois do início, `the Sunshine process of this session is
  gone` e, em seguida, os 4 `revert module ... ok` e `in-process end answered: reason 'sunshine-exited', ok True,
  state 'reverted'`. Tudo voltou em cerca de 4 s, sem reabrir nada, e o Painel mostrou "Nenhuma transmissão ativa". O
  serviço reabriu o Sunshine sozinho com outro PID (27216 para 2088), o caso que a comparação por PID cobre.
  Depois de o Sunshine reabrir, uma transmissão nova com Quit funcionou normalmente.

**Falhou e foi corrigido**
- A resolução do perfil nunca era aplicada. O `app.log` (PR 12c) mostrou que a troca para 1920x1080 funcionava
  e era desfeita logo depois de o HDR ligar. Confirmado com `tools/manual-tests`: ligar o HDR depois de trocar a
  resolução devolve a tela a 2560x1440. Corrigido no PR 34 (HDR antes da resolução, ADR 0010).

**Ícone e iniciar com o Windows (PRs 56 e 57), 2026-11-23, build local no PC do autor:** o ícone novo aparece na
janela, na barra de tarefas e na bandeja; a opção "Iniciar com o Windows, minimizado na bandeja" aparece na tela
Geral e, depois de marcar e reiniciar o PC, o app abriu **só na bandeja**, sem janela. Passou. (Uma cópia antiga já
aberta na bandeja faz a cópia nova sair em silêncio; foi o que confundiu o primeiro teste.)

**Dispositivos e botão "Criar perfil" (PRs 60 e 62), 2026-11-23, `v0.1.0-preview.3` e `.4`:** a tela Dispositivos mostrou
o aparelho com nome, conexões, última vez e perfil. Na preview.4, "Criar perfil para este aparelho" abriu a tela Perfis
com o nome já preenchido, o perfil foi salvo (1920x1080, FPS 120) e a transmissão seguinte usou o perfil novo (`app.log`:
`apply start: profile 'celular'`). Passou.

**Tela Log (PR 64), 2026-11-23, `v0.1.0-preview.5`:** a tela mostrou o fim do `app.log`; com "Mostrar só avisos e erros"
ficaram só as 6 linhas `[WARNING]`/`[ERROR]`, na ordem; Copiar trouxe o mesmo texto. Passou. Ajustes de forma
anotados no backlog (linhas longas sem quebra; botões abaixo da área de texto exigem rolar a página).

**Ainda pendente**
- PR 12d, opcional: gerar o relatório com o caminho do log do Sunshine vazio (a seção diz "not configured").
- Calibração do atraso do launcher (0 / 3000 / 5000 ms, 3 rodadas cada). A resolução já está corrigida e o
  fechamento do Playnite foi confirmado; falta só medir.
- Versão no pacote de pré-lançamento (PR 56): na tela Geral, "Sobre" deve mostrar `0.1.0-preview.2` (no `dotnet run`
  aparece `1.0.0`, o que é normal).
Observação de uso: no Moonlight, só **encerrar a sessão** (Quit) faz o Sunshine rodar o comando Undo. Apenas
sair/desconectar deixa tudo como está, a menos que o perfil tenha "Restaurar a tela ao desconectar".

## PR 5a — Módulo de vídeo: resolução (`PrimaryDisplayModule`)

Ferramenta pronta em `tools/manual-tests/display-module/` — roda o módulo de
verdade (não uma simulação), com um menu interativo.

1. Copie ou clone o repositório na máquina com o monitor de teste.
2. Rode, fora de uma transmissão do Sunshine (não precisa ser administrador):
   ```
   powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\display-module\run.ps1
   ```
   ou dê duplo clique em `tools\manual-tests\display-module\run.bat`.
3. Siga o checklist pelo próprio menu:

- [ ] Opção **1**: confere o modo atual mostrado bate com o que o Windows
      relata em Configurações > Sistema > Vídeo.
- [ ] Opção **2**, depois **3** pedindo uma resolução diferente da atual (ex.:
      3840×2160 se você usa 2560×1440): a tela muda de resolução **sem** mudar
      a taxa de atualização.
- [ ] Opção **4**: a tela volta exatamente ao que a opção 2 capturou.
- [ ] Opção **5**: pede 7680×4320 (8K) e confirma que falha de forma
      controlada, sem travar a tela num estado estranho.
- [ ] Depois da opção 3, conferir que a resolução aplicada **não** vira
      permanente: feche a ferramenta sem reverter, faça logoff/logon, e veja
      se o Windows volta sozinho à resolução de antes (prova de que
      `dwFlags = 0` não gravou nada no registro). Se não voltar sozinho, rode
      a ferramenta de novo e use a opção 4 para arrumar.

## PR 5b — Módulo de HDR (`HdrModule`)

Ferramenta pronta em `tools/manual-tests/hdr-module/` — roda o módulo de
verdade (não uma simulação), com um menu interativo.

1. Copie ou clone o repositório na máquina com o monitor de teste (precisa
   suportar HDR).
2. Rode, fora de uma transmissão do Sunshine (não precisa ser administrador):
   ```
   powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\hdr-module\run.ps1
   ```
   ou dê duplo clique em `tools\manual-tests\hdr-module\run.bat`.
3. Siga o checklist pelo próprio menu:

- [ ] Opção **1**: confere se o estado mostrado bate com o que Configurações >
      Sistema > Tela > HDR mostra no Windows.
- [ ] Opção **2**, depois **3** (ligar) com o HDR desligado no início: o
      Windows liga o HDR (confirme olhando a tela e/ou o toggle nas
      Configurações).
- [ ] Opção **4** (desligar) com o HDR ligado: o Windows desliga.
- [ ] Opção **5**: o HDR volta exatamente ao estado que a opção 2 capturou.
- [ ] **Comparação pedida pelo autor antes de descartar a ferramenta
      externa**: repita ligar/desligar com o `HDRSwitch.exe` na mesma máquina
      e confirme que o resultado (o que aparece em Configurações > Sistema >
      Tela) é o mesmo nos dois casos. Só depois dessa comparação bater é que
      o `HDRSwitch.exe` deixa de ser necessário como alternativa.
- [ ] Testar com o HDR desligado num monitor que você saiba que **não**
      suporta HDR (se tiver um à mão): a opção 3 (ligar) deve falhar com uma
      mensagem clara, sem travar nada.

## PR 6 — Módulo de FPS via RTSS (`RtssFpsLimitModule`)

Ferramenta pronta em `tools/manual-tests/rtss-module/` — roda o módulo de
verdade (não uma simulação), com um menu interativo.

1. Copie ou clone o repositório na máquina de teste.
2. Rode, fora de uma transmissão do Sunshine:
   ```
   powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\rtss-module\run.ps1
   ```
   ou dê duplo clique em `tools\manual-tests\rtss-module\run.bat`.
   As opções **1** e **2** (só leitura) funcionam num PowerShell comum. As
   opções **3**, **4** e **5** (aplicar/reverter) **precisam de um PowerShell
   como administrador** — o perfil do RTSS fica dentro de `Program Files`,
   que o Windows só deixa gravar com elevação. Isso foi confirmado testando
   na prática: sem administrador, o RTSS "concorda" em mudar o valor (a
   chamada nativa não tem como saber que a gravação falhou), mas o arquivo
   não muda — por isso o módulo confere a permissão antes de tentar, e falha
   com uma mensagem clara em vez de fingir que funcionou.
3. Siga o checklist pelo próprio menu:

- [ ] **Com o RTSS instalado e aberto, administrador**: opção **1** confere
      se o estado mostrado (instalado, limite atual) bate com o painel do
      próprio RTSS.
- [ ] Opção **2**, depois **3** pedindo um limite diferente do atual (ex.: 60):
      o RTSS passa a aplicar esse limite **sem precisar reabrir o programa**
      — confirme no OSD do RTSS durante um jogo, ou no próprio painel do RTSS.
- [ ] Opção **4** ("sem limite", o `0` que é a convenção do próprio RTSS): o
      RTSS para de limitar.
- [ ] Opção **5**: o limite volta exatamente ao que a opção 2 capturou.
- [ ] **Sem administrador**: repita a opção **3** num PowerShell comum — deve
      falhar com uma mensagem explicando que falta permissão de administrador
      para gravar o perfil, e **não** deve dizer "aplicado" com o valor sem
      ter mudado de verdade.
- [ ] **Com o RTSS instalado mas fechado** (processo não rodando), como
      administrador: repita capturar/aplicar/reverter — o módulo tem que
      achar o RTSS pelo registro ou pelo caminho padrão, sem precisar que ele
      esteja em execução, e sem precisar abri-lo.
- [ ] **Sem o RTSS instalado** (desinstale temporariamente, ou teste numa
      máquina sem RTSS): opção **1** e **2** devem dizer claramente "RTSS não
      instalado", sem travar ou lançar erro. Opção **3** (pedir um limite)
      deve falhar com uma mensagem explicando que não há RTSS para aplicar o
      limite — essa é uma falha esperada e controlada, não um bug.

## PR 7 — Auxiliar de gatilho e canal (`SunshineHelper.Trigger` + named pipe)

A parte automática (`tests/SunshineHelper.Infrastructure.Tests`) já cobre o
protocolo e o servidor do pipe com um cliente de verdade. O que só dá para
confirmar na própria máquina é o auxiliar publicado de verdade (NativeAOT) e
a ACL do pipe com contas reais do Windows.

Ferramenta pronta em `tools/manual-tests/trigger-channel/` — hospeda o canal
de verdade (sem mexer em vídeo/HDR/RTSS: o perfil de teste não muda nada na
tela) para o auxiliar de verdade se conectar.

1. Num terminal, deixe o harness rodando:
   ```
   powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\trigger-channel\run.ps1
   ```
2. Em outro terminal (comum, sem administrador):
   ```
   dotnet run --project src\SunshineHelper.Trigger -- start
   echo $LASTEXITCODE
   dotnet run --project src\SunshineHelper.Trigger -- end
   echo $LASTEXITCODE
   ```
3. Siga o checklist:

- [x] Os dois comandos sempre terminam com código de saída **0** — essa é a
      regra que não pode quebrar (`docs/adr/0002-arquitetura-do-nucleo.md`):
      um valor diferente de zero aborta a transmissão de verdade.
      _Confirmado pelo autor em 2026-11-23, com e sem administrador._
- [x] `start` sem nenhuma variável `SUNSHINE_CLIENT_*` definida ainda
      funciona (cai no perfil padrão do harness).
- [x] `end` sem um `start` antes responde sem travar nem demorar (nada para
      reverter).
- [x] Repita `start`/`end` com o terminal do auxiliar aberto **como
      administrador**: deve funcionar igual ao terminal comum — a ACL do
      pipe tem que deixar o usuário interativo e Administradores passarem.
      _Confirmado: mesmo resultado com e sem administrador._
- [x] Com o harness **fechado** (canal não escutando), rode `start`: o
      auxiliar deve desistir em cerca de **2 segundos** e sair com código **0**
      de qualquer forma. Esse tempo é o que o Sunshine esperaria antes de
      começar a transmissão com o app desligado, então se demorar muito mais
      que isso é bug.
- [ ] Publique o auxiliar de verdade em NativeAOT e repita o passo 2 com o
      `.exe` publicado em vez de `dotnet run` (o CI já faz esse publish a
      cada execução, mas vale confirmar que o binário também roda na sua
      máquina):
  ```
  dotnet publish src\SunshineHelper.Trigger --configuration Release --runtime win-x64 -p:PublishAot=true
  ```

## PR 8 — Leitor do log do Sunshine

Sem passo manual. Diferente dos módulos acima, ler o log do Sunshine é I/O comum
(abrir arquivo, ler linhas) — não precisa de monitor, driver nem Win32, então a
cobertura inteira é automática: `tests/SunshineHelper.Domain.Tests/Monitoring/`
(reconhecimento das linhas, incluindo as fixtures reais de
`tests/fixtures/sunshine/`), `tests/SunshineHelper.Application.Tests/Monitoring/`
(o que fazer com cada evento) e `tests/SunshineHelper.Infrastructure.Tests/Monitoring/`
(acompanhar um arquivo de verdade crescendo, sendo truncado, ainda não existindo). Ver
`docs/adr/0004-leitor-do-log.md`.

## PR 9a — Casca da interface (janela principal, temas e idiomas)

O CI confirma que o app compila e que as cores e os textos estão coerentes
(`tests/SunshineHelper.Domain.Tests/Ui/`); só você vê se a janela ficou como
deveria. Abra o app (`dotnet run --project src\SunshineHelper.App`):

- [ ] A janela abre sem erro, com o menu lateral (Painel, Perfis, Dispositivos,
      Log, Geral) e o título e a descrição de cada tela mudando ao clicar.
- [ ] O item selecionado do menu tem a barra azul à esquerda (não só mudança de cor).
- [ ] **Tema:** com o Windows no modo escuro a janela é escura; mude o Windows para
      o modo claro (Configurações > Personalização > Cores) com o app aberto: a
      janela passa para o claro sozinha, sem reabrir, e o texto continua legível.
- [ ] **Idioma:** com o Windows em português a janela fala português; em inglês,
      inglês. (Outro idioma qualquer cai em inglês.)
- [ ] Nenhum texto fica cortado ou vazio em nenhuma das quatro combinações
      (escuro/claro x português/inglês).

## PR 9b — App ligado, bandeja e Painel

O CI só prova que compila e que a lógica do estado está certa. Abra o app
(`dotnet run --project src\SunshineHelper.App`) e confira:

- [ ] Aparece um ícone na bandeja (perto do relógio). Clique direito: **Abrir** e **Sair**
      (em inglês: Open / Exit, conforme o idioma do Windows).
- [ ] Clicar no X da janela só esconde; duplo clique no ícone (ou **Abrir**) traz de volta.
- [ ] **Sair** fecha de verdade e o ícone some da bandeja.
- [ ] Abrir o app uma segunda vez não abre outra janela nem outro ícone.
- [ ] Painel mostra "Nenhuma transmissão ativa." e "Leitor do log desligado" (ainda não há
      como definir o caminho; isso é o 9c).
- [ ] **Canal de verdade:** com o app aberto, rode o auxiliar (`SunshineHelper.Trigger`) com o
      argumento `start` (defina antes `SUNSHINE_CLIENT_NAME=Sala` no terminal) e um perfil no
      `settings.json`; o Painel passa a "Transmissão ativa"
      com o nome do dispositivo e o perfil. O argumento `end` volta a "Nenhuma transmissão".
- [ ] **Restauração na abertura:** com uma sessão ativa, encerre o app pelo Gerenciador de
      Tarefas (encerrar tarefa), abra de novo: o ambiente volta ao que era sozinho.
- [ ] `settings.json` com texto quebrado (apague uma chave `}`): o app abre mesmo assim e o
      Painel lista o problema.

## PR 9c — Tela Geral (idioma e caminho do log)

Abra o app e vá em **Geral**:

- [ ] O seletor de idioma mostra "Seguir o Windows" (ou o que foi salvo). Escolha
      **English**: a janela inteira passa para inglês na hora, sem reabrir. Feche o app
      (**Sair** na bandeja), abra de novo: continua em inglês. Volte para "Seguir o Windows".
- [ ] Digite um caminho sem letra do disco (por exemplo `sunshine.log`) e clique **Salvar**:
      aparece "Caminho inválido" e nada é salvo.
- [ ] Cole o caminho completo do `sunshine.log` do seu Sunshine (pode colar com aspas) e
      clique **Salvar**: aparece "Salvo". No **Painel**, "Leitor do log ativo." (sem reabrir).
- [ ] "Procurar..." abre a janela de arquivo e preenche a caixa com o que você escolher.
- [ ] Esvazie a caixa e **Salvar**: "O leitor do log está desligado" e o Painel volta a dizer
      que está desligado.
- [ ] Com o caminho salvo, abra `%LOCALAPPDATA%\SunshineHelper\settings.json`: tem `language`
      e `sunshineLogPath` com o que você escolheu. O resto do arquivo não foi estragado.
- [ ] **Leitor de verdade:** com o caminho certo e o app aberto, conecte pelo Moonlight com um
      perfil configurado e desconecte/retome: o log do app (ou o Painel) acompanha. (Só vale
      se você já tem um perfil no `settings.json`.)

## PR 10b — launcher (tela Geral e calibração)

> **PENDÊNCIA (adiada pelo autor em 2026-11-23):** este roteiro e a tabela de calibração ainda
> **não foram feitos**. Fazer quando estiver em casa, no PC com o Sunshine. Até lá o atraso
> padrão fica em 0 e o launcher só é fechado se a lista de nomes for preenchida.

Pré-requisito: `settings.json` com um perfil e o Sunshine configurado para chamar o
SunshineHelper no Prep Command.

- [ ] Em **Geral**, role a página: aparecem "Programas a fechar" e "Atraso". Em inglês, o
      mesmo, traduzido.
- [ ] Digite o atraso `abc` e **Salvar**: aparece "Atraso inválido". Digite `30001`: também.
- [ ] Digite `Playnite.FullscreenApp.exe` (com `.exe`) e **Salvar**: a caixa passa a mostrar
      `Playnite.FullscreenApp`. Em `settings.json`: `launcher.processNames` com esse nome.
- [ ] Escreva `explorer` e Salvar: o app aceita a tela, mas o módulo nunca o fecha (nomes
      proibidos são ignorados). Depois apague.
- [ ] **Já aberto não fecha:** abra o launcher à mão, inicie e encerre uma transmissão: ele
      continua aberto.
- [ ] **Fecha o que a transmissão abriu:** com o launcher fechado, inicie pelo Moonlight e
      encerre (/cancel): ele fecha sozinho. Anote se foi educado ou à força.
- [ ] **Desconectar sem encerrar** (com "reverter ao desconectar"): a tela volta, mas o
      launcher continua; ao retomar o stream, o app dele ainda está lá.

### Calibração do atraso (anote os resultados)

Repita 3 vezes cada valor (0, 3000, 5000 ms) e veja se o launcher abre direito na
transmissão e fecha no fim:

| Atraso | Abriu certo? | Fechou no fim? | Observação |
|-------:|:------------:|:--------------:|------------|
| 0      |              |                |            |
| 3000   |              |                |            |
| 5000   |              |                |            |

Passe a tabela preenchida: o padrão do atraso só muda com esses números.

## PR 11b — tela Perfis

- [ ] Abra **Perfis**. Sem nenhum perfil, a lista mostra só "(novo perfil)" e **Excluir** está
      desligado.
- [ ] Preencha: nome "Sala TV 4K", dispositivo (o nome do seu Moonlight), Resolução "Valor fixo"
      `3840x2160`, HDR "Valor fixo" ligado, FPS "Valor fixo" `60`. **Salvar perfil**: aparece
      "Perfil salvo" e o nome entra na lista.
- [ ] Abra `%LOCALAPPDATA%\SunshineHelper\settings.json`: o perfil tem `id` `sala-tv-4k` e os
      valores digitados. O resto do arquivo não foi estragado.
- [ ] Mude "Seguir o dispositivo" em Resolução: a caixa da resolução fica desligada.
- [ ] Digite `1920` (sem altura) com "Valor fixo" e salve: mensagem de resolução inválida e
      nada é salvo.
- [ ] Renomeie o perfil e salve: o `id` no arquivo continua o mesmo.
- [ ] Marque "Usar como perfil padrão", salve, feche e abra o app: continua marcado.
- [ ] **Excluir** pede confirmação; "Não" não apaga; "Sim" apaga e limpa o padrão.
- [ ] Troque o idioma em Geral: os textos da tela Perfis mudam na hora.
- [ ] **De ponta a ponta (fecha a pendência do launcher e do nível de log):** com um perfil que
      case com o seu Moonlight, conecte, confira que a resolução/HDR/FPS mudam, desconecte e
      confira que voltam.

## PR B do ADR 0015 — leitor do controle (XInput)

Ainda sem tela: o combo só aparece como linha no `app.log` (aba **Log** do app). O "fechar o jogo" vem
**desligado** de fábrica, então este teste começa ligando-o à mão no `settings.json` (a caixa na tela Geral vem
no PR D).

Antes: no Sunshine, deixe a opção `gamepad` em `x360` (um controle virtual no estilo PlayStation não é visto
pelo XInput). Feche o app. Abra `%LOCALAPPDATA%\SunshineHelper\settings.json` e, no fim, antes da última
chave, acrescente (ou edite, se já existir) esta parte, com uma vírgula depois da seção anterior:

```json
"controller": {
  "closeGame": { "enabled": true }
}
```

- [ ] Abra o app e **sem transmitir** segure Select + Y por 10 s num controle ligado ao PC: nada aparece no
      `app.log` (o app só lê o controle durante a transmissão).
- [ ] Inicie uma transmissão pelo Moonlight. No `app.log` aparecem
      `watching the controllers for 1 combo(s): closeGame` e `controller 0 connected (Xbox-style, read by XInput)`
      (o número pode ser outro).
- [ ] Pelo Moonlight, segure Select + Y por 5 s: aparece **uma** linha
      `combo 'closeGame' fired on controller 0 (held 5000 ms)`. Continue segurando por mais 10 s: nenhuma linha nova.
- [ ] Solte tudo e segure de novo por 5 s: aparece outra linha.
- [ ] Segure Select + Y e, antes dos 5 s, aperte X também: não dispara. Solte o X e segure o combo certinho por 5 s:
      dispara.
- [ ] Segure Select + Y por 3 s e solte: não dispara.
- [ ] Encerre a transmissão e segure o combo no controle do aparelho de novo (se ainda estiver ligado ao PC): nada
      no log.
- [ ] Veja o uso de CPU do app no Gerenciador de Tarefas durante a transmissão (esperado: menos de 1%).
- [ ] Se o controle virtual for do tipo PlayStation: confirme que **não** aparece a linha "connected". Isso é o
      limite conhecido (ADR 0015).

Depois do teste, desligue (`"enabled": false`) ou apague a seção `controller` se não quiser o combo ligado.

## PR D do ADR 0016 — fechar o jogo pelo controle

Agora a função existe de verdade: a caixa **Fechar o jogo com o controle** fica na tela **Geral** (desligada de
fábrica). O combo padrão é Select + Y por 5 s. Os textos de cada passo estão no `app.log` (aba **Log**), em
linhas que começam com `closeGame`.

Antes: no Sunshine, `gamepad` em `x360`. No app, na tela **Geral**, ponha o nome do launcher na lista de
programas (por exemplo `Playnite.FullscreenApp`) e marque **Fechar o jogo que está na frente...**. A mudança vale
na hora, sem reiniciar o app. Use um jogo que **não** rode como administrador (veja o último item).

- [x] **Jogo com menu "Sair" ou que fecha normal** (2026-11-27, Mortal Shell 2: fechou em 1,6 s e o Playnite voltou;
      o log disse que o Windows não deixou trazer o Playnite para a frente, mas ele já estava na frente): abra o jogo pelo Playnite numa transmissão e segure Select + Y
      por 5 s. O jogo fecha, o Playnite volta para a frente e o log mostra `asked '<jogo>' to close`, depois
      `'<jogo>' closed` e `brought 'Playnite...' to the front`.
- [ ] **Playnite em tela cheia com o foco** (o primeiro teste, em 2026-11-27, falhou aqui: o log dizia
      `'Playnite.FullscreenApp' is protected (it is the launcher)` com o jogo na tela): abra o jogo pelo Playnite e
      segure o combo. Agora o log deve dizer `'Playnite.FullscreenApp' (the launcher) is in front; closing the game it
      started, '<jogo>'` e o jogo fecha. Se aparecer `started 2 programs with a window ... (nomes)` ou
      `started no game with a window`, mande a linha: ela diz o que o app viu.
- [ ] **O Playnite não fecha junto:** logo depois de o jogo fechar, segure o combo de novo, de propósito, com o
      Playnite na frente. Nada pode fechar: o log mostra `combo ignored: pause after the last round` (primeiros 5 s)
      ou `'Playnite...' is protected (it is the launcher)`.
- [ ] **Combo com o Playnite na frente desde o começo** (sem jogo aberto): nada fecha e o log diz que o launcher é
      protegido.
- [ ] **Jogo sem menu "Sair" ou que ignora o pedido:** segure o combo; passados 5 s o log diz
      `did not close; hold the combo again within 15 s to end it`. Segure de novo dentro de 15 s: o jogo é
      encerrado (`ended '<jogo>'`) e o Playnite volta.
- [ ] **Segunda segurada depois dos 15 s:** espere mais de 15 s e segure: o log diz que a confirmação expirou e
      recomeça do zero (pede para fechar de novo, não encerra direto).
- [ ] **Jogo que pergunta "tem certeza?":** segure o combo, responda a pergunta com o controle. Se confirmar, o jogo
      fecha como no primeiro item.
- [ ] **Programa que já estava aberto antes da transmissão** (navegador, por exemplo) deixado na frente: o combo
      não fecha nada e o log diz `it was open before the stream began`.
- [ ] **Sem transmissão:** com a função ligada, segure o combo no controle do PC: nada acontece (o app só lê o
      controle durante a transmissão).
- [ ] **Função desligada:** desmarque a caixa e segure o combo: nada acontece e não há linha `fired` no log.
- [ ] **Encerrar sem pedir confirmação** (marque só para testar): num jogo que ignora o pedido, o jogo é encerrado
      sozinho depois de 5 s, sem segunda segurada. Desmarque depois.
- [ ] **Jogo que roda como administrador** (por exemplo aberto pelo Playnite elevado no Sunshine): o app não
      consegue fechá-lo e o log traz o aviso `... runs as administrator ... untick 'Run as administrator'`. No
      Sunshine, desmarque "Run as elevated" no app do Playnite e repita o teste do primeiro item.
- [ ] Esvazie a lista de programas do launcher e marque a caixa de novo: a tela mostra o aviso de que, sem o nome
      do launcher, o combo pode fechá-lo.

Anote o que acontecer de diferente (principalmente o Playnite não voltar para a frente, que o Windows pode
recusar: nesse caso o log diz `could not bring ... to the front (it may already be in front)`; isso não é erro se o Playnite já estava na frente).

## PR D2a do ADR 0017 — modo `elevated-close` do auxiliar (chamado à mão)

Ainda sem tarefa agendada nem botão (vêm no D2b). Aqui o modo é chamado direto, de um terminal **de administrador**,
para provar que ele fecha um jogo que roda como administrador e que recusa o resto. O código de saída diz o que
aconteceu: `0` feito, `11` não achou (PID ou horário errados), `13` nome proibido, `15` não está elevado, `17` não veio
do Sunshine, `18` sem janela, `20` o Windows recusou, `30` erro inesperado.

Antes: atualize o código (`git pull`) e abra o **PowerShell como administrador** na pasta do projeto. Abra uma
transmissão e, nela, o SuperOdyssey pelo Playnite.

```powershell
$g = Get-Process SuperOdysseyRecomp
dotnet run --project src\SunshineHelper.Trigger -- elevated-close close $g.Id $g.StartTime.ToFileTime(); $LASTEXITCODE
```

- [x] **Fechar o jogo elevado** (2026-11-28, MKW Recomp aberto como administrador: `0` e fechou): o comando acima mostra `0` e o jogo fecha (como clicar no X). Se o jogo não fechar
      mas o código for `0`, troque `close` por `kill` e repita: o jogo é encerrado.
- [ ] **Horário errado:** repita com `($g.StartTime.ToFileTime() + 1)` no lugar do horário: mostra `11` e nada fecha.
- [x] **Programa comum** (2026-11-28, MKW Recomp comum: `15`): troque o jogo pelo Playnite (`$g = Get-Process Playnite.FullscreenApp`): mostra `15` (o app
      fecha programas comuns sozinho) e nada fecha.
- [ ] **Nome proibido:** `$g = Get-Process explorer | Select-Object -First 1`: mostra `13` e nada fecha.
- [ ] **Fora do Sunshine:** abra o Bloco de Notas como administrador, fora da transmissão
      (`$g = Get-Process notepad`): mostra `17` e nada fecha.

## PR D2b do ADR 0017 — permitir e remover (tela Geral)

Passou no PC do autor em 2026-11-28 (todos os itens; a tarefa rodou num PowerShell comum, sem aviso, e deu `10`).

O botão precisa do `SunshineHelper.Trigger.exe` ao lado do app, então este teste usa o **pacote de prévia** que o
próprio PR gera (link no PR). Feche o SunshineHelper que estiver aberto (bandeja → Sair), descompacte o pacote
numa pasta sua e abra o `SunshineHelper.exe` de lá. Não precisa de transmissão.

- [x] **Situação inicial:** em Geral → "Jogos que rodam como administrador" aparece "Não permitido." e o botão
      **Permitir fechar jogos de administrador** está ligado; **Remover** está desligado.
- [x] **Cancelar:** clique em Permitir e responda **Não** no aviso do Windows: aparece "Cancelado no aviso do
      Windows. Nada mudou." e a situação continua "Não permitido.".
- [x] **Permitir:** clique de novo e responda **Sim**: aparece "Pronto: permitido.", a situação vira "Permitido.",
      Permitir desliga e Remover liga.
- [x] **O que foi criado:** existe `C:\Program Files\SunshineHelper\SunshineHelper.Trigger.exe`, e o Agendador de
      Tarefas (`taskschd.msc`, pasta "Biblioteca do Agendador de Tarefas") mostra "SunshineHelper Close Elevated
      Game". O app continua **sem** administrador (Gerenciador de Tarefas → Detalhes → Elevado = Não).
- [x] **A tarefa roda sem administrador (o teste que importa para o próximo PR):** num PowerShell **comum**:
      ```powershell
      schtasks /Run /TN "SunshineHelper Close Elevated Game"
      schtasks /Query /TN "SunshineHelper Close Elevated Game" /V /FO LIST | Select-String "Resultado|Result"
      ```
      O primeiro responde "ÊXITO" (ou "SUCCESS"), sem aviso do Windows. O segundo mostra o último resultado `10`:
      a tarefa rodou e recusou, de propósito, porque foi chamada sem jogo.
- [x] **Remover:** clique em Remover e responda Sim: aparece "Removido…", a pasta e a tarefa somem e a situação
      volta a "Não permitido.".

## PR D2c do ADR 0017 — o combo fecha jogos de administrador

Use o **pacote de prévia** do PR, com a permissão ligada (Geral → "Jogos que rodam como administrador" →
Permitir). O "fechar o jogo" precisa estar ligado. Use um jogo que roda **como administrador** e foi aberto pelo
Sunshine (pelo Playnite), por exemplo o MKW Recomp elevado. Depois de cada item, veja a tela **Log**.

- [x] **Fecha pedindo:** (passou em 2026-11-28, com o Playnite como administrador no Sunshine) com o jogo na frente, segure Select + Y por 5 s. O jogo fecha como se você clicasse no X,
      o Playnite volta, e o log diz "asked '…' (runs as administrator) to close through the scheduled task" e
      "'…' closed".
- [ ] **Segunda segurada encerra:** (ainda não testado) com um jogo que não fecha pelo X (ou que pede confirmação), segure o combo: o
      log diz "did not close; hold the combo again". Segure de novo em até 15 s: o jogo é encerrado e o log diz
      "ended '…' (runs as administrator) through the scheduled task".
- [ ] **Sem a permissão:** clique em Remover, abra o jogo de novo e segure o combo: nada fecha, e o log diz "runs as
      administrator, and closing such games is not allowed yet; on the General screen, use 'Allow closing
      administrator games'". (Depois, Permitir de novo.)
- [x] **Playnite sem administrador e jogo com administrador:** passou em 2026-11-28 (05:11). A cadeia medida foi
      jogo → Playnite (sem administrador) → `sunshine.exe` (SYSTEM), e o modo elevado rodado à mão deu `0`. Uma recusa
      "not started by Sunshine" às 04:43 ficou sem explicação; se voltar, rodar na hora o script da cadeia de processos
      (ADR 0017, "Suposição a confirmar").
- [ ] **Jogo aberto fora do Sunshine:** com a transmissão já começada, abra um jogo de administrador **direto no
      Windows** (clique duplo e "Sim" no aviso), não pelo Playnite, e segure o combo com ele na frente: nada fecha,
      e o log diz "the scheduled task did not close '…': the process was not started by Sunshine".
- [ ] **Jogo comum continua igual:** um jogo sem administrador fecha como antes, sem passar pela tarefa (o log não
      fala em "scheduled task").

## PR E do ADR 0015 — tela Controle (gravar os combos)

Use o **pacote de prévia** do PR. Precisa de um controle visto pelo Windows (um controle de verdade no PC, ou o
virtual do Sunshine numa transmissão com `gamepad` em `x360`).

- [ ] **Menu:** aparece **Controle** entre Dispositivos e Log. Com um controle ligado, a tela diz "Controle
      conectado."; sem nenhum, "Nenhum controle visto agora.".
- [ ] **Combos de fábrica:** "Fechar o jogo" mostra "Select + Y" e 5,0 s; "Abrir o overlay" mostra "L3 + R3" e 3,0 s.
- [ ] **Barra do tempo:** segure exatamente Select + Y: a barra enche em 5 s e diz "Pronto: é esse o tempo.". Soltar,
      ou apertar um botão a mais, zera a barra. (Teste fora de transmissão, ou com o combo desligado na tela Geral,
      senão segurar até o fim fecha o jogo de verdade.)
- [ ] **Gravar:** clique em Gravar no "Fechar o jogo", segure, por exemplo, LB + RB + A e solte tudo: aparece
      "Salvo: LB + RB + A. Vale na hora." Feche e abra o app: o combo continua. Numa transmissão com o combo ligado, o
      novo combo fecha o jogo e o antigo não.
- [ ] **Avisos, sem salvar:** grave só um botão ("um combo precisa de pelo menos 2 botões"), cinco botões, Start +
      Select juntos, e os mesmos botões do outro combo. Em todos o combo antigo fica como estava.
- [ ] **Tempo:** os botões **−** e **+** mudam de 0,5 em 0,5 s, de 0,5 a 10 s, e o valor fica salvo.
- [ ] **Voltar ao padrão:** devolve os botões e o tempo de fábrica daquele combo.
- [ ] **Cancelar:** clique em Gravar e depois em Cancelar: nada muda. Sem controle visto, Gravar diz
      "Nenhum controle visto. Conecte um…".
- [ ] **Idiomas:** a tela segue o idioma escolhido na tela Geral (nomes dos botões incluídos).

## PR F do ADR 0015 — janela do overlay (L3 + R3)

Use o **pacote de prévia** do PR, **numa transmissão de verdade** (o overlay só abre durante a transmissão), com o
controle do aparelho visto pelo Windows (`gamepad` em `x360` no Sunshine). Depois de cada item, veja a tela **Log**.

- [ ] **Abrir:** segure **L3 + R3** por 3 s: aparece uma faixa escura na **direita da tela**, com a tela mais escura ao
      redor, por cima do jogo. O topo diz "Transmitindo para <aparelho> · perfil <perfil>". As linhas Perfis,
      Ajustes e Janelas aparecem apagadas com "EM BREVE"; **Atalhos** (a partir do PR H) está acesa; **Restaurar agora** está selecionada. No log:
      `overlay: opened`.
- [ ] **Foco:** com "Tirar o foco do jogo…" ligada (tela Controle), os botões do controle **não** devem mexer no jogo
      enquanto o overlay está aberto. Se o jogo reagir, veja no log a linha "opened without the focus" e conte aqui
      (é o risco R8 do ADR).
- [ ] **Fechar com B:** apertar **B** fecha o overlay e o jogo volta a ficar na frente (o foco é devolvido). Nada mudou
      na tela nem na resolução.
- [ ] **Não reabre sozinho:** com o overlay aberto, segurar L3 + R3 de novo não abre outro.
- [ ] **Restaurar agora, cancelar:** **A** em "Restaurar agora" abre a pergunta; **B** cancela e volta ao menu (não
      fecha o overlay).
- [ ] **Restaurar agora, confirmar:** **A** de novo: a resolução, o HDR e o limite de FPS voltam ao que eram antes da
      transmissão, **a transmissão continua** e o **launcher continua aberto**. O overlay mostra "Pronto…" e "Ambiente
      restaurado · a transmissão continua"; "Restaurar agora" fica apagada. Depois disso os combos param até a próxima
      transmissão (é de propósito).
- [ ] **Fim da transmissão:** com o overlay aberto (sem ter restaurado), encerre a transmissão: o overlay fecha sozinho
      e a tela volta ao normal.
- [ ] **Desligar:** na tela Controle, desmarque "Abrir o overlay segurando este combo…": segurar L3 + R3 não abre mais.
      Marque "Tirar o foco…" desligada e abra de novo: o overlay abre sem tirar o foco do jogo.
- [ ] **Fechar o jogo ainda funciona** (Select + Y) com o overlay ligado.

## PR G3 do ADR 0018 — Perfis e Ajustes no overlay

Use o **pacote de prévia** do PR, **numa transmissão de verdade**, com pelo menos **dois perfis** na tela Perfis do app
(por exemplo um com resolução e FPS fixos e outro "Seguir o dispositivo"), o RTSS instalado e o app com a permissão do
perfil do RTSS (ADR 0012). Anote a resolução, o HDR e o limite de FPS de **antes** de conectar. Depois de cada item, veja a
tela **Log** (linhas `overlay: change…` e `orchestrator: change…`).

- [ ] **Telas ligadas:** abra o overlay (L3 + R3): **Perfis** e **Ajustes** agora estão acesas e **Perfis** vem
      selecionada; Janelas continua apagada ("EM BREVE").
- [ ] **Lista de perfis:** **A** em Perfis mostra todos os perfis com um resumo ("1920×1080 · HDR ligado · 60 FPS"). O
      que está valendo tem a marca "EM USO" e o escolhido para este aparelho, "DESTE APARELHO". **B** volta.
- [ ] **Trocar de perfil:** escolha o outro perfil e aperte **A** (sem pergunta). O overlay mostra "Aplicando…" e depois
      "Pronto: os valores novos estão valendo". A resolução, o HDR e o FPS passam a ser os do novo perfil (confira na
      tela, no Windows e no RTSS). A marca "EM USO" muda de lugar e o topo mostra o novo perfil. A transmissão continua.
- [ ] **Valor que o novo perfil não mexe:** troque para um perfil que deixa a resolução "sem mudança": a resolução volta
      ao **original de antes da transmissão** (não fica a do perfil anterior).
- [ ] **HDR no meio da transmissão (o risco do ADR):** troque entre um perfil com HDR ligado e um com HDR desligado. A tela
      pisca; **anote** quantos segundos o Sunshine leva para voltar a mandar imagem e se a imagem no aparelho fica certa
      (cores, HDR/SDR). Se ficar ruim, conte aqui: a tela Ajustes pode avisar ou esconder o HDR.
- [ ] **Só o FPS:** em Ajustes, mude só o limite de FPS e aperte **A**: a tela **não** pisca (resolução e HDR não são
      pedidos ao Windows de novo; no log, "already the current mode, nothing sent to Windows").
- [ ] **Ajustes:** **A** em Ajustes mostra três linhas (Resolução, HDR, Limite de FPS) com o valor em uso. Esquerda e
      direita mudam o valor, e a linha mudada fica "PENDENTE" (a seta apaga no fim da lista). **B** sai e descarta o que
      ficou pendente. Entre de novo: mostra os valores de antes.
- [ ] **Aplicar tudo junto:** mude os três valores e aperte **A**: os três mudam numa só vez e o topo passa a dizer
      "ajustado". A lista de resoluções traz as que a sua tela aceita (na taxa de atualização atual), mais a do aparelho
      e a dos perfis.
- [ ] **Original e Sem limite:** escolha **Original** num valor: ele volta ao de antes da transmissão. Em FPS, **Sem
      limite** tira o limite do RTSS.
- [ ] **Y, valores do perfil:** depois de ajustar, **Y** põe de volta os valores do perfil em uso (ficam pendentes até o
      **A**); ao aplicar, o topo deixa de dizer "ajustado".
- [ ] **Valor que falha:** peça uma resolução que a tela recusa (ou tire a permissão do RTSS): aparece o aviso
      "Aplicado, com avisos…", o valor que falhou volta sozinho e a transmissão continua com o resto.
- [ ] **Fim da transmissão depois de trocas:** troque de perfil e ajuste duas vezes, encerre a transmissão: a resolução,
      o HDR e o limite de FPS voltam **ao que eram antes de conectar** (a anotação do começo), não ao do último perfil.
- [ ] **Restaurar agora depois de trocas:** o mesmo, mas com "Restaurar agora" no meio da transmissão.
- [ ] **Queda no meio:** troque de perfil e, antes de o overlay dizer "Pronto", encerre o app pelo Gerenciador de Tarefas;
      abra o app de novo: ele restaura sozinho e o ambiente volta ao de antes da transmissão.
- [ ] **Painel:** na tela Painel, o perfil mostrado é o que está valendo agora, não o do começo.

## PR H1 do ADR 0015 — Atalhos no overlay

Use o **pacote de prévia** do PR, **numa transmissão de verdade**, com um jogo (ou o Bloco de Notas) em primeiro plano.
Depois de cada item, veja a tela **Log** (linhas `shortcut: …`). Os atalhos de fábrica são Fechar janela (Alt + F4),
Trocar de janela (Alt + Tab), Mostrar a área de trabalho (Win + D) e Escape (Esc). A tela do app para criar, editar,
apagar e restaurar os atalhos vem no H2; por enquanto só dá para mudar no `settings.json` (seção `shortcuts`).

- [ ] **Tela:** abra o overlay (L3 + R3): **Atalhos** está acesa. **A** nela mostra os quatro atalhos, cada um com as
      teclas ("Alt + Tab") à direita. **B** volta ao Início.
- [ ] **Trocar de janela:** com o Bloco de Notas e outra janela abertos, **A** em "Trocar de janela": o overlay fecha, a
      outra janela vem para a frente. No log: `shortcut: sent 'Trocar de janela' (Alt + Tab)`.
- [ ] **Mostrar a área de trabalho:** **A** em "Mostrar a área de trabalho" mostra a área de trabalho (Win + D).
- [ ] **Escape:** com um menu aberto no jogo, **A** em "Escape" fecha o menu.
- [ ] **Fechar janela:** com o Bloco de Notas na frente, **A** em "Fechar janela" fecha o Bloco de Notas (ele pergunta se
      salva, se houver texto).
- [ ] **Jogo de administrador:** com um jogo aberto como administrador, os atalhos **não** chegam a ele (o Windows ignora
      teclas de um programa sem administrador). No log aparece `Windows accepted 0 of … key events`. É o limite
      esperado; anote se o jogo reagiu mesmo assim.
- [ ] **Depois de "Restaurar agora":** a tela Atalhos continua acesa e funcionando.
- [ ] **Lista própria:** no `settings.json`, em `shortcuts`, ponha `"items": [ { "id": "meu", "name": "Gerenciador de tarefas", "keys": ["Ctrl", "Shift", "Esc"] } ]`,
      reabra o overlay: só esse atalho aparece. Com `"items": []`, aparece "Nenhum atalho ainda" e **A** não faz nada.

## PR H2 do ADR 0015 — tela Atalhos no app

Abra o app (não precisa de transmissão) e vá em **Atalhos** (menu da esquerda, depois de Controle).

- [ ] **Lista de fábrica:** aparecem Fechar janela (Alt + F4), Trocar de janela (Alt + Tab), Mostrar a área de trabalho
      (Win + D) e Escape (Esc), cada um com as teclas embaixo do nome.
- [ ] **Adicionar:** **Adicionar atalho**, nome "Gerenciador de tarefas", marque Ctrl e Shift e escolha **Esc** na lista:
      embaixo aparece "Ctrl + Shift + Esc". **Salvar** põe o atalho no fim da lista ("Salvo."). O `settings.json` ganha a seção
      `shortcuts` com os cinco atalhos.
- [ ] **Gravar as teclas:** **Adicionar atalho** → **Gravar as teclas** → aperte Ctrl + Shift + T: o botão volta ao normal,
      Ctrl e Shift ficam marcados e a lista mostra **T**. Clicar de novo em "Gravar" enquanto espera cancela.
      (Atenção: gravar **Alt + F4** pode esconder a janela do app; use a lista para essa tecla.)
- [ ] **Win:** marque **Win** na mão e escolha **D**: "Win + D".
- [ ] **Erros:** salvar sem nome (atalho novo), sem tecla principal ou com Ctrl + Alt + Shift + Win + tecla mostra o aviso e
      não salva. Com 30 atalhos, **Adicionar** avisa que a lista está cheia.
- [ ] **Editar:** **Editar** num atalho de fábrica mostra o nome na língua em uso; mudar as teclas e salvar funciona. Deixar o
      nome como veio mantém o nome de fábrica (troque a língua em Geral e volte aqui: o nome acompanha).
- [ ] **Ordem:** ▲ e ▼ mudam a posição; ▲ do primeiro e ▼ do último ficam apagados. A ordem vale no overlay.
- [ ] **Apagar:** **Apagar** tira o atalho sem perguntar ("Apagado. Você pode restaurar…"). Apagando todos, aparece "Nenhum
      atalho" e o overlay mostra a tela vazia.
- [ ] **Restaurar:** **Restaurar os atalhos de fábrica** pergunta antes; **Sim** volta aos quatro de fábrica e o
      `settings.json` fica com `shortcuts` sem `items`. Com a lista já de fábrica, avisa "já é a de fábrica".
- [ ] **No overlay:** numa transmissão, a tela Atalhos do overlay mostra a mesma lista, na mesma ordem.

## Foco firme do overlay (depois da `preview.7`)

Use o **pacote de prévia** do PR, numa transmissão, com "Tirar o foco do jogo…" ligada (tela Controle). Abra e feche o
overlay umas 10 vezes, em jogos diferentes (pelo menos um Unreal, como o God of War ou o Mortal Shell 2), e veja a tela **Log**.

- [ ] **Abrir:** cada abertura tem `overlay: took the focus (…)` dizendo o caminho (`first request`, `after an unassigned
      key press` ou `after joining the input…`). Anote quantas vezes aparece `opened without the focus`; o esperado é nenhuma
      ou quase nenhuma (antes eram 2 de 6).
- [ ] **Fechar:** cada fechamento tem `gave the focus back to the game (…)`, e o jogo volta a responder ao controle.
- [ ] **Por jogo:** anote em quais jogos os botões **param** de chegar ao jogo com o overlay aberto e em quais continuam
      chegando (o Super Mario Odyssey Recomp continua; é o caso da pausa, que vem depois).
- [ ] **Nada estranho no jogo:** a tecla sem uso que o app manda (código 0xE8) não deve fazer nada no jogo nem no Windows.

## PR I1 do ADR 0019 — pausar o jogo com o overlay aberto

Use a versão de testes com este PR, numa transmissão. Na tela **Controle**, marque **"Pausar o jogo enquanto o overlay está
aberto"** (vem desmarcada). Depois de cada item, veja a tela **Log** (linhas `pause: …`).

- [ ] **Pausa:** com um jogo comum (não de administrador) na frente, abra o overlay: o jogo **para** (imagem e som) e os
      botões do controle **não** mexem mais nele. O topo do overlay diz "… · jogo pausado". No log:
      `pause: paused '<jogo>' while the overlay is open`.
- [ ] **Volta com B:** feche com **B**: o jogo volta exatamente de onde parou, com som. No log: `resumed '<jogo>' (overlay closed)`.
- [ ] **Atalho:** com o jogo pausado, mande um atalho (Alt + Tab): o jogo volta **antes** de as teclas chegarem.
- [ ] **Troca de perfil pausado:** troque de perfil (resolução diferente) com o jogo pausado e feche o overlay: anote se o
      jogo se ajusta à resolução nova, fica estranho ou fecha.
- [ ] **Áudio:** anote se dá um estalo ao pausar ou ao voltar.
- [ ] **Launcher na frente:** com o Playnite em tela cheia na frente e um jogo aberto por ele, o overlay pausa o **jogo**,
      nunca o Playnite.
- [ ] **Nada a pausar:** sem jogo (só o Playnite), o overlay abre normal e o log diz `not paused: … is the launcher…`.
- [ ] **Jogo de administrador (PR I2):** veja o roteiro "PR I2 do ADR 0019".
- [ ] **Fim da transmissão:** com o jogo pausado e o overlay aberto, encerre a transmissão no celular: o overlay fecha e o
      jogo volta.
- [ ] **Fechar o jogo:** com o jogo pausado, segure Select + Y: o jogo volta e o pedido de fechar funciona.
- [ ] **Sair do app:** com o jogo pausado, saia do app pela bandeja: o jogo volta.
- [ ] **Queda:** com o jogo pausado, encerre o app pelo Gerenciador de Tarefas: o jogo **fica parado**. Abra o app: o jogo
      volta sozinho. No log: `resumed '<jogo>' (found paused when the app started)`.
- [ ] **Limite de 10 minutos:** deixe o overlay aberto com o jogo pausado por 10 minutos: o jogo volta sozinho e o overlay
      mostra "O jogo voltou: estava pausado havia 10 minutos."
- [ ] **Desmarcado:** com a opção desmarcada, nada é pausado (comportamento de antes).

## PR I2 do ADR 0019 — pausar jogos de administrador

Precisa da permissão da tela Geral ("Permitir fechar jogos de administrador"). Se ela já estava dada, a tela mostra
**Atualizar**: clique (o Windows pede confirmação uma vez). Com "Pausar o jogo…" marcada na tela Controle, numa transmissão
com o Super Mario Odyssey Recomp aberto **pelo Sunshine/Playnite**:

- [ ] **Pausa:** abra o overlay: o jogo para e os botões não chegam a ele. No log: `paused 'SuperOdysseyRecomp' while the
      overlay is open`. O topo do overlay diz "· jogo pausado".
- [ ] **Volta:** feche com **B**: o jogo volta. No log: `resumed 'SuperOdysseyRecomp' (overlay closed)`. Anote quanto tempo
      leva para voltar (a tarefa agendada leva um instante).
- [ ] **Queda:** com o jogo pausado, encerre o app pelo Gerenciador de Tarefas e abra de novo: o jogo volta.
- [ ] **Sem a permissão:** clique em Remover na tela Geral e abra o overlay: o jogo **não** pausa e o log diz
      `use 'Allow closing administrator games' to pause it too`.
- [ ] **Permissão antiga:** (se der para testar) com a permissão de uma versão anterior, sem clicar em Atualizar, o log diz
      `use 'Update'` e o jogo não pausa.
- [ ] **Jogo aberto fora do Sunshine:** o jogo não pausa; o log diz `did not act on … not started by Sunshine`.
- [ ] **Fechar o jogo** continua funcionando depois de atualizar a permissão.

## PR I3 do ADR 0019 — LT e RT no combo

Na tela **Controle**, com o controle ligado (não precisa de transmissão para gravar; precisa para testar o overlay):

- [ ] **Gravar com gatilhos:** em "Abrir o overlay", clique em Gravar e segure **LT + RT + Select**: aparece "Salvo: Select +
      LT + RT". Os gatilhos só contam apertados **além da metade**.
- [ ] **Dica:** a tela mostra a dica de que os botões do combo também chegam ao jogo e ao launcher.
- [ ] **Escolher o combo de fábrica novo:** numa transmissão com o Playnite na frente, experimente segurar cada candidato e
      anote qual **não** faz nada no Playnite nem nos menus do jogo: **LT + RT + Select**, **LT + RT**, e algum outro que você
      queira. O escolhido vira o combo de fábrica num PR pequeno.
- [ ] **Fechar o jogo** também aceita gatilhos (por exemplo LT + RT + Y), e os dois combos continuam não podendo ser iguais.

## Checklist da preview.15 — combos por perfil e gravação pelo overlay

Faça nesta ordem; os detalhes de cada item estão nos três roteiros logo abaixo (PR J1, J3 e J4). Anote o que falhar e mande o `app.log`.

1. [ ] **Abrir o app já atualizado** (substituindo os dois `.exe`): ele abre sem erro e os perfis continuam como estavam. (J1)
2. [ ] **Perfil do celular com combo próprio** (tela Perfis → Combos do controle neste perfil → Gravar para este perfil, ou pelo overlay): LB + RB + Y fecha o jogo e Select + Y não. (J4, J1)
3. [ ] **Salvar o perfil** depois disso não apaga o combo dele. (J4)
4. [ ] **Transmissão pelo celular:** o log mostra `closeGame (profile 'celular'), overlay (global)`; trocar de perfil pela tela Ajustes do overlay volta ao combo global em até 1 s. (J1)
5. [ ] **Overlay → Controle:** a entrada aparece, mostra os combos e de onde vêm; esquerda/direita muda o tempo e aparece "Salvo." (J3)
6. [ ] **Gravar pelo overlay** o combo de fechar o jogo (para este perfil e para todos): solte, aperte, solte; A salva, X grava de novo, B cancela. Gravar Select + Y não fecha o jogo; gravar L3 + R3 não fecha o overlay. (J3)
7. [ ] **Recusas:** um botão só, Start + Select e combo igual ao outro são recusados com o motivo. (J3)
8. [ ] **Combo do overlay:** depois de Salvar, segurar o combo novo confirma; não segurar por 15 s mantém o de antes; fechar o overlay no meio mantém o de antes. (J3)
9. [ ] **Sem apertar nada por 10 s** cancela; **tirar a pilha do controle** no meio cancela. (J3)
10. [ ] **Usar o global** e **Voltar ao padrão (todos)** funcionam; ligar/desligar o fechar o jogo funciona; não há como desligar o combo do overlay pelo overlay. (J3)
11. [ ] **Com a pausa do jogo ligada,** o jogo fica pausado durante a gravação e volta ao fechar o overlay. (J3)
12. [ ] **Tela Controle do app** avisa quais perfis têm combo próprio. (J4)
13. [ ] **Nada do que já funcionava quebrou:** fechar o jogo, Restaurar agora, Perfis e Ajustes do overlay, atalhos, a barra de tarefas sobre o Playnite (preview.14).

## PR J1 do ADR 0020 — combos por perfil (sem tela ainda)

Ainda não há tela para isso (vem nos PRs J3 e J4); o teste é editando o `settings.json` com o app fechado.

- [ ] Com o app fechado, em `%LOCALAPPDATA%\SunshineHelper\settings.json`, no perfil do celular, acrescente
      `"controller": { "closeGameCombo": { "buttons": ["leftShoulder", "rightShoulder", "y"], "holdMs": 5000 } }`.
      Abra o app: ele abre sem erro.
- [ ] Numa transmissão pelo celular, o log mostra
      `watching the controllers for 2 combo(s): closeGame (profile 'celular'), overlay (global)`.
- [ ] **Select + Y** (o do pareamento) **não** fecha o jogo; **LB + RB + Y** por 5 s fecha.
- [ ] Pela tela Ajustes do overlay, troque para um perfil sem `controller`: em até 1 s o log mostra
      `closeGame (global)`, e Select + Y volta a fechar o jogo.
- [ ] Ponha no perfil um `closeGameCombo` igual ao combo do overlay (`leftThumb`, `rightThumb`): o app recusa o arquivo com
      "No perfil 'celular', o combo de fechar o jogo e o do overlay não podem ter os mesmos botões."

## PR J3 do ADR 0020 — tela "Controle" no overlay

Precisa de uma transmissão com o controle do celular. O app ainda não tem a parte de perfis (PR J4); aqui o teste é só no overlay.

- [ ] No overlay aparece a entrada **Controle** (entre Atalhos e Restaurar agora). Com **A** abre a tela, com **B** volta.
- [ ] A tela mostra os dois combos (Fechar o jogo, Abrir o overlay) com os botões, o tempo e "global" ou "deste perfil: ...".
- [ ] **Esquerda/direita** na linha de um combo muda o tempo de 0,5 em 0,5 s; aparece "Salvo." e a tela do app mostra o valor novo.
- [ ] **Gravar para todos** no combo de fechar o jogo: pede para soltar tudo, depois para apertar e segurar. Aperte LB + RB + Y e solte: aparece o combo novo com Salvar (A), Gravar de novo (X) e Cancelar (B). Salvar grava na hora.
- [ ] Durante a gravação o overlay não navega e gravar Select + Y **não** fecha o jogo; gravar L3 + R3 **não** fecha o overlay.
- [ ] Grave só **um** botão ou Start + Select: o combo é recusado com o motivo; A ou X grava de novo, B cancela.
- [ ] Grave um combo igual ao do outro (ex.: L3 + R3 para fechar o jogo): recusado com "o outro combo já usa estes botões".
- [ ] Sem apertar nada por 10 s: cancela sozinho, nada muda.
- [ ] **Gravar para todos** no combo do **overlay**: depois de Salvar, a tela pede para segurar o combo novo (barra de progresso). Segurando até o fim: salvo. Sem segurar por 15 s (ou fechando o overlay): fica o combo de antes, com a mensagem "não confirmado".
- [ ] Depois de salvar o combo novo do overlay, feche o overlay e abra de novo com ele.
- [ ] **Voltar ao padrão (todos)** só aparece quando o combo global não é o de fábrica, e volta ao de fábrica.
- [ ] **Fechar o jogo pelo controle** liga e desliga (global). Não existe opção de desligar o combo do overlay.
- [ ] Com a pausa do jogo ligada, o jogo fica pausado durante a gravação e volta ao fechar o overlay.
- [ ] Tire a pilha do controle no meio da gravação: cancela com "o controle desconectou", nada muda.

## PR J4 do ADR 0020 — combos por perfil na tela Perfis

Precisa de um controle ligado ao PC para gravar pelo app (ou grave pelo overlay, roteiro do PR J3).

- [ ] Na tela **Perfis**, com um perfil existente selecionado, aparece **Combos do controle neste perfil** com os dois combos ("Usa o global: ... · segurar ... s"). Com "Novo" (perfil ainda não salvo), aparece "Salve o perfil antes de gravar combos para ele".
- [ ] **Gravar para este perfil** no combo de fechar o jogo: solte tudo, aperte e segure LB + RB + Y, solte: a linha passa a "Combo deste perfil: LB + RB + Y" e a mensagem diz "Salvo". Os outros perfis e a tela **Controle** (global) não mudam.
- [ ] **−** e **+** mudam o tempo só do combo deste perfil (ficam apagados enquanto o perfil usa o global).
- [ ] **Usar o global** apaga o combo do perfil e a linha volta a "Usa o global".
- [ ] Gravar um combo igual ao outro combo em vigor no perfil (ex.: L3 + R3 para fechar o jogo): recusado, com o motivo.
- [ ] Gravar o combo do **overlay** pelo app: depois de gravar pede para segurar o combo novo (mostra a porcentagem); sem segurar, cancela e fica o de antes.
- [ ] **Salvar** o perfil (nome, resolução...) **não apaga** o combo próprio dele.
- [ ] Na tela **Controle** do app, aparece a linha "Perfis com combo próprio: ..." quando algum perfil tem; some quando nenhum tem.
- [ ] Em transmissão pelo celular com o combo próprio no perfil dele: Select + Y não fecha o jogo; o combo do perfil fecha. Trocar para outro perfil (tela Ajustes do overlay) volta ao combo global em até 1 s.
- [ ] Trocar de tela com uma gravação em andamento cancela sem salvar.

## PR K2 do ADR 0021 — tela Janelas do overlay

Numa transmissão, com um jogo aberto pelo launcher e, se puder, um navegador aberto **antes** da transmissão.

- [ ] A entrada **Janelas** não está mais "em breve"; A abre a tela e B volta.
- [ ] A lista mostra as janelas como o Alt+Tab, a da frente primeiro (o jogo), com etiquetas: LAUNCHER no Playnite, ABERTO ANTES no navegador, MINIMIZADA numa minimizada, ADMINISTRADOR num programa de administrador. O overlay e o próprio app não aparecem.
- [ ] **A** numa janela: o overlay fecha e essa janela vem para a frente (restaurada, se minimizada). O log mostra `brought '...' to the front`.
- [ ] **X** no navegador: pergunta "Fechar 'chrome'?"; B cancela; A confirma e o navegador fecha (ou pergunta se quer salvar). A lista atualiza.
- [ ] **Y** no navegador: não pergunta e mostra "Aberto antes da transmissão: dá para fechar (X), não finalizar". O botão Y aparece apagado no rodapé.
- [ ] **X** e **Y** no launcher: recusados ("O launcher não é fechado por aqui").
- [ ] **Y** no jogo: pergunta "Finalizar ...?"; A confirma e o jogo fecha; o overlay continua aberto na lista.
- [ ] Jogo de administrador (com a permissão da tela Geral): X e Y funcionam pela tarefa. Sem a permissão: a tela diz para permitir na tela Geral.
- [ ] Com a pausa do jogo ligada: X ou Y no jogo pausado funciona (o jogo volta a rodar antes).
- [ ] Abra uma janela nova com o overlay aberto (por exemplo pelo Alt+Tab no PC): em até 2 s ela aparece na lista, e a seleção continua na mesma janela.
- [ ] No `app.log`, as linhas de `windows` mostram o nome do programa, **nunca o título da janela**.

## Adendo do ADR 0021 — pausa mantida e foco com o overlay aberto

Com a **pausa do jogo** ligada, um jogo aberto pelo launcher e o navegador aberto.

- [ ] Overlay → Janelas → A no navegador: o navegador vem à frente e o jogo **continua pausado** (não reage ao
      controle). O log mostra `the game stays paused while 'msedge' is in front`.
- [ ] Volte ao jogo por Alt+Tab ou pelo mouse no PC: em até 1 s ele volta a rodar (`resumed '...' (the game is in front again)`).
- [ ] Repita, mas volte pelo overlay: Janelas → A no jogo. O jogo despausa e vem à frente, sem ler o A como aperto dele.
- [ ] Com o jogo pausado atrás do navegador, abra e feche o overlay (B): o jogo continua pausado, e nada novo é pausado.
- [ ] X no navegador com o jogo pausado: o navegador fecha e o jogo continua pausado.
- [ ] Odyssey (ou outro jogo em que o overlay abre sem o foco): A numa janela deixa o overlay aberto com "O Windows não
      deixou trazer essa janela para a frente. Use Alt+Tab no PC."
- [ ] Wonder: o log não mostra mais "did not bring" quando a janela veio à frente.

## PR L1 do ADR 0022 — nome do jogo pela extensão do Playnite

Instale a extensão pelo botão do L2 (roteiro logo abaixo) ou à mão: copie a pasta
`playnite-extension\SunshineHelper.PlayniteBridge` (do repositório ou do zip) para
`%AppData%\Playnite\Extensions\` (na versão portátil, `Extensions` dentro da pasta do Playnite) e **reinicie o Playnite**.

- [ ] Abra um jogo pelo Playnite e, no PC, veja o arquivo `%LocalAppData%\SunshineHelper\playnite-game.json`: tem o nome do jogo, o `processId` e a pasta de instalação.
- [ ] Feche o jogo: o arquivo some.
- [ ] Numa transmissão, segure o combo de fechar o jogo: o aviso diz o nome do Playnite (por exemplo "Super Mario Odyssey"), não o do processo. O resultado ("fechado") também.
- [ ] Overlay → Janelas → X ou Y no jogo: a pergunta usa o nome do Playnite ("Finalizar 'Super Mario Odyssey'?").
- [ ] Jogo de administrador (wonder, Odyssey): o nome também aparece.
- [ ] No `app.log` aparece uma vez `'wonder' is the game '...' in Playnite`.
- [ ] Sem a extensão (apague a pasta e reinicie o Playnite): tudo como antes, com o nome do processo.
- [ ] No Playnite, nenhum erro ou aviso novo por causa da extensão (`%AppData%\Playnite\playnite.log`).

## PR L2 do ADR 0022 — botão da extensão do Playnite na tela Geral

Com o app que vem no zip (a pasta `playnite-extension` ao lado do `SunshineHelper.exe`).

- [ ] Tela **Geral**, seção **Extensão do Playnite**: com o Playnite instalado, a pasta vem preenchida (`%AppData%\Playnite`) e o estado diz "Não instalada."
- [ ] **Instalar**: a mensagem pede para reiniciar o Playnite; existe `%AppData%\Playnite\Extensions\SunshineHelper.PlayniteBridge` com `extension.yaml` e `SunshineHelper.PlayniteBridge.psm1`. O estado vira "Instalada." e **Remover** fica ativo.
- [ ] Feche e abra o app: a pasta continua preenchida (ficou salva) e o estado continua "Instalada."
- [ ] Reinicie o Playnite e abra um jogo: aparece `%LocalAppData%\SunshineHelper\playnite-game.json` (roteiro do L1).
- [ ] Digite uma pasta qualquer (por exemplo `C:\Windows`): o estado diz que não parece a pasta do Playnite, e **Instalar** fica apagado.
- [ ] **Escolher…** abre a janela de pastas e preenche a caixa.
- [ ] Se tiver o Playnite portátil: aponte para a pasta dele e instale; a extensão vai para `Extensions` dentro dela.
- [ ] **Remover**: a pasta da extensão some e o estado volta a "Não instalada."
- [ ] Crie à mão uma pasta `Extensions\SunshineHelper.PlayniteBridge` com outro `extension.yaml` (Id diferente): o estado diz que já existe uma pasta que não é a nossa, e **Instalar** e **Remover** não mexem nela. Apague a pasta depois.
- [ ] Idioma em inglês: os textos da seção aparecem em inglês.

## PR M1 do ADR 0023 — salvar no perfil pelo overlay

Durante uma transmissão, com um perfil em uso, abra o overlay e entre em **Ajustes**.

- [ ] Sem mudar nada: o **X** aparece apagado no rodapé; apertar X diz "Nada para salvar".
- [ ] Mude a resolução com a direita e **não** aplique: X diz "Aplique antes com A".
- [ ] Aplique com **A** e aperte **X**: aparece "Salvar no perfil <nome>?" com só a linha da resolução (do valor do perfil para o novo). **B** cancela e volta à tela Ajustes sem gravar.
- [ ] X de novo e **A**: aparece "Salvo no perfil <nome>." e o X apaga. No `app.log`: `adjust: saved to profile '<nome>': resolution …`.
- [ ] Na tela **Perfis** do app, o perfil mostra a resolução nova em "Valor fixo"; HDR e FPS continuam como estavam (por exemplo "Seguir o dispositivo").
- [ ] Mude o HDR para **Original** e o FPS para outro valor, aplique e salve: o HDR vira "Deixar como está" e o FPS vira valor fixo.
- [ ] Escolha **Sem limite** no FPS, aplique e aperte X: se for a única diferença, a tela diz que "Sem limite" não pode ser salvo; com outra mudança junto, a pergunta avisa que ele fica de fora.
- [ ] Com a tela **Perfis** do app aberta nesse perfil e sem edição: salve pelo overlay; a tela mostra os valores novos e o aviso de que o perfil foi alterado fora dela.
- [ ] Com a tela **Perfis** aberta e uma edição não salva no formulário: salve pelo overlay; a tela só avisa e não apaga a sua edição.
- [ ] Fim da transmissão: resolução, HDR e FPS voltam ao que eram antes de conectar (o salvar não muda a volta). Na próxima transmissão, o perfil já aplica os valores salvos.
- [ ] Sessão sem perfil (valores à mão, sem perfil em uso): X diz que não há perfil em uso.
- [ ] Idioma em inglês: textos do X, da pergunta e dos avisos em inglês.

## Diagnóstico do jogo de administrador e do foco (2026-11-30)

Não muda o que o app faz; só acrescenta linhas no `app.log` para achar a causa de dois problemas.

- [ ] Quando a tarefa de administrador recusar um jogo por "not started by Sunshine", a linha termina com `(ancestry: …)`: o jogo e cada processo acima dele até o `sunshine`, ou até onde a família quebra (`(gone)` quando o processo de cima já fechou, ou "started after its child").
- [ ] Depois de mudar HDR ou resolução pela tela Ajustes (ou de trocar de perfil pelo overlay), aparece 3 s depois uma linha `focus: in front before the change: '…'; 1 s after: '…'; 3 s after: '…'` com os nomes dos programas.
- [ ] Se o problema do HDR (Playnite tocando música) ou da recusa voltar, mande o relatório de diagnóstico com essas linhas.

## PR P1 do adendo do ADR 0017 — a tarefa de administrador ganha a operação `focus`

Ainda não muda nada no uso normal: o app só passa a usar a operação no P2. Este teste confere que o auxiliar novo
foi instalado e responde.

- [ ] Na tela **Geral**, seção "Fechar o jogo", aparece **Atualizar** (o auxiliar mudou). Clique, aceite o UAC e o
      botão volta para o estado normal.
- [ ] Com o app aberto e o overlay **fechado**, rode no PowerShell (sem administrador):

      ```powershell
      $p = Get-Process SunshineHelper | Select-Object -First 1
      $svc = New-Object -ComObject Schedule.Service; $svc.Connect()
      $t = $svc.GetFolder('\').GetTask('SunshineHelper Close Elevated Game')
      $null = $t.RunEx(@('focus', "$($p.Id)", "$($p.StartTime.ToFileTime())"), 0, 0, '')
      Start-Sleep 3; $t.LastTaskResult
      ```

      O resultado é **18** (o app não tem o overlay aberto, então não há janela para trazer). Trocar `focus` por
      `close` na mesma linha dá **13** (o app nunca é fechado pela tarefa).
- [ ] Fechar, pausar e "Janelas" com um jogo de administrador continuam iguais ao roteiro do D2c e do PR I2.

## PR P2 do adendo do ADR 0017 — o overlay pega a frente sobre um jogo de administrador

Antes: clicar em **Atualizar** na tela Geral (roteiro do P1). Use um jogo aberto como administrador pelo Playnite
durante a transmissão (o `wonder` serve).

- [ ] Sem a pausa: abra o overlay (L3 + R3). Ele vem para a frente em cerca de 1 s, e os botões do controle mexem no
      overlay, não no jogo. No `app.log`: `opened without the focus: the program in front runs as administrator; asking
      the administrator task for the front` e depois `took the front over '…' through the administrator task (when it opened)`.
- [ ] Com a pausa ligada: o jogo congela primeiro e o overlay vem para a frente logo depois (cerca de 1,5 s). Feche com
      **B**: o jogo volta a rodar e fica na frente.
- [ ] Tela **Janelas**: com o overlay na frente, **A** traz outra janela (o Playnite, por exemplo) para a frente.
- [ ] Mude o HDR pela tela **Ajustes**. Se o Playnite pegar a frente, 1 s depois aparece `took the front back after the
      change (…)` ou, com o jogo de administrador na frente, `… through the administrator task (after the change)`.
      Feche o overlay: o jogo volta para a frente, sem precisar trocar de janela. A linha `focus: in front before the change…`
      continua mostrando os programas.
- [ ] Sem a permissão (clique em **Remover** na tela Geral, e depois em **Permitir** de novo no fim): o overlay abre sem a
      frente, como antes, e o log diz para usar "Permitir fechar jogos de administrador".
- [ ] Com um jogo comum, nada muda: o log não fala da tarefa de administrador.

## Adendo do ADR 0022 — a extensão silencia a música do Playnite durante o jogo

Antes: tela **Geral** → seção **Extensão do Playnite** → **Atualizar** (versão 0.2.0) e reinicie o Playnite. Use o
Playnite em **tela cheia**, com a música de fundo ligada.

- [ ] Abra um jogo pelo Playnite: a música para. Troque o HDR pelo overlay (ou com **Win + Alt + B**): a música **não**
      volta.
- [ ] Feche o jogo: a música do Playnite volta.
- [ ] Silencie a música no Playnite antes de abrir o jogo, abra e feche o jogo: a música continua silenciada.
- [ ] Com um jogo aberto, feche o Playnite à força (Gerenciador de Tarefas) e abra de novo: a música volta.
- [ ] O nome do jogo continua aparecendo nos avisos, como na extensão 0.1.0.
- [ ] (0.2.1) No `%AppData%\Playnite\playnite.log` aparecem as linhas `SunshineHelper bridge:`: `loaded, version 0.2.1,
      mode 'Fullscreen'` ao abrir o Playnite, `game started: music muted (now muted: True)` ao abrir o jogo e `music turned
      back on` ao fechar. Se a música tocar depois de trocar o HDR, mande esse arquivo junto do `app.log`.

## Automatizar isto (pendência, sem PR ainda)

Pedido do autor: transformar estes itens em testes automáticos de verdade, em
vez de checklist manual. Para isso precisa de um jeito de rodar código contra
um Windows real no CI — hoje o `windows-latest` do GitHub Actions roda os
testes de Domain/Application, mas um teste que troque a resolução da tela
precisaria de um runner com monitor (self-hosted, ou aceitar que só valida a
leitura/API sem mudar o modo de verdade). Decidir a abordagem (e se vale a
pena antes da Fase 2, que é quando o `fase1-plano.md` já previa isso) fica
para quando este item for puxado.

## Aviso de nível de log

- [ ] Com o Sunshine em **Debug** e o caminho do log salvo, o **Painel** só diz "Leitor do log
      ativo." (sem aviso).
- [ ] Mude o nível de log do Sunshine para **Info**, reinicie o Sunshine e o SunshineHelper: o
      Painel mostra o aviso de nível baixo. Volte para Debug depois.
