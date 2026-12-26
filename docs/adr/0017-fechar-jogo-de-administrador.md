# 0017. Fechar jogos que rodam como administrador: modo elevado do auxiliar

- Status: aceita (2026-12-04, pelo autor); seção 1 (programa único) substituída por 0061
- Data: 2026-11-27 (revista no mesmo dia: sem programa novo, a pedido do autor)
- Complementa: 0016 (seção 6, "Administrador: limite aceito e explicado")

## Contexto

O PR 74 (ADR 0016) foi testado no PC do autor em 2026-11-27:

- com um jogo comum ("Elevado = Não"), o combo fechou o jogo em 1,6 s e o Playnite voltou;
- com `jr2-process.exe` ("Elevado = Sim", mesmo aberto por um Playnite comum), o Windows recusou o pedido de
  fechar (`PostMessage` com acesso negado). Alguns desses jogos *recomp* exigem administrador de verdade.

O Windows não deixa um programa comum mandar mensagens para a janela de um programa elevado nem encerrá-lo (UIPI e a
lista de acesso do processo). É uma proteção proposital, sem atalho: só quem tem o privilégio consegue. O autor pediu
que o app cubra esses jogos **sem um programa separado**; aceitou mudar regra de negócio se preciso.

Fatos que pesaram na escolha:

- Qualquer coisa que rode como administrador **sem UAC** precisa estar numa pasta onde só administradores gravam
  (`Program Files`). Se estiver numa pasta do usuário (a do zip), qualquer programa troca o arquivo e ganha
  administrador sem o usuário ver.
- O app (`SunshineHelper.exe`) é .NET comum com WPF. Um processo assim, elevado, **obedece variáveis de ambiente do
  usuário que mandam carregar DLLs** (`DOTNET_STARTUP_HOOKS`, `CORECLR_ENABLE_PROFILING` com `CORECLR_PROFILER_PATH`,
  `DOTNET_GCName`...), e qualquer programa do usuário pode criá-las. Além disso, o pacote de arquivo único extrai as
  DLLs nativas do WPF para a pasta temporária do usuário (`IncludeNativeLibrariesForSelfExtract`). Rodar **esse**
  `.exe` elevado por uma tarefa abriria um caminho silencioso para administrador.
- O auxiliar de gatilho (`SunshineHelper.Trigger.exe`, ADR 0003) já faz parte do pacote, é **NativeAOT** (código de
  máquina, sem carregador de .NET, sem *startup hooks*, sem *profiler*, sem DLL extraída) e é pequeno.

## Decisão

### 1. Nenhum programa novo: o auxiliar ganha um modo "fechar elevado"

O `SunshineHelper.Trigger.exe` passa a ter um terceiro modo, além de `start` e `end`: `elevated-close`. Nesse modo ele
**só sabe fazer duas coisas** com **um** processo:

- `close`: pedir para fechar as janelas dele (`WM_CLOSE`, o mesmo que clicar no X);
- `kill`: encerrar **só esse processo** (sem a árvore; o app pede um por um, como já faz com a lista de protegidos).
- (desde o ADR 0019) `suspend` e `resume`: congelar e soltar **esse processo** enquanto o overlay está aberto, com as
  mesmas conferências da seção 3.

O usuário continua vendo um programa só (o SunshineHelper), com os mesmos dois arquivos de hoje. O app em si continua
**sem administrador** (ADRs 0008 e 0012 seguem valendo). O modo `elevated-close` não fala com o pipe, não lê
configuração e sai em seguida.

### 2. Como o app chama o modo elevado

- A tarefa `SunshineHelper Close Elevated Game`, na pasta raiz do Agendador de Tarefas (uma tarefa na raiz cujo
  principal é o usuário pode ser iniciada por ele sem elevação), é registrada com: conta = o próprio usuário, "executar só com o usuário
  conectado" (sem senha guardada), **"executar com privilégios mais altos"**, oculta, sem gatilho (só sob demanda),
  limite de 30 s, e "não iniciar outra instância" se uma já estiver rodando.
- A ação é fixa: `"<pasta protegida>\SunshineHelper.Trigger.exe" elevated-close $(Arg0) $(Arg1) $(Arg2)`, com a pasta
  de início também fixa. O app dispara a tarefa pelo Agendador de Tarefas (COM, `IRegisteredTask.RunEx`), passando só
  três valores: a operação (`close` ou `kill`), o PID e o horário de início do processo.
- O modo elevado **não confia em nada disso**: os valores podem vir de qualquer programa do usuário, não só do app (ver
  "Riscos"). Ele confere tudo de novo, sozinho, no Windows.
- O app sabe o resultado olhando o próprio processo (sumiu ou não, como já faz hoje) e lê o código de saída da tarefa
  (`LastTaskResult`) só para escrever o motivo no `app.log`.
- Os modos `start` e `end` continuam iguais e sempre saindo com 0 (ADR 0002). O `elevated-close` usa códigos de saída
  próprios (motivo da recusa), porque quem o chama é a tarefa, não o Sunshine.

### 3. O que o modo elevado confere antes de agir (todas as regras; uma falha basta para recusar)

Ele não lê o `settings.json` nem nenhum arquivo do usuário: tudo vem do próprio Windows ou está fixo no código.

1. **Argumentos exatos:** `elevated-close`, depois `close` ou `kill`, depois dois números inteiros. Qualquer outra coisa
   (a mais, a menos, texto, aspas) é recusada. A tarefa sempre põe `elevated-close` primeiro, então ela não alcança
   nenhum outro modo.
2. **Mesmo processo:** o PID existe e o horário de início é **exatamente** o informado (o Windows reaproveita PIDs).
3. **O processo está elevado.** Se não estiver, recusa: o app consegue fechá-lo sozinho. Isso mantém o poder do modo
   elevado restrito ao buraco que ele cobre.
4. **Mesmo usuário e mesma sessão do Windows:** o dono do processo é o usuário da tarefa, na sessão interativa dele.
   Processos do `SYSTEM`, de serviços ou de outro usuário são recusados.
5. **Foi aberto pelo Sunshine:** subindo pelos pais do processo, com cada pai **estritamente** mais antigo que o filho
   (para não ser enganado por PID reaproveitado), chega-se a um `sunshine.exe` em execução **que roda como SYSTEM ou
   elevado** (o serviço do Sunshine o abre como SYSTEM). Uma cópia de `sunshine.exe` largada e aberta por um programa
   comum não conta (revisão de segurança do D2a). Um pai que já saiu só vale nas condições da seção 9. Tudo o que já estava aberto antes, ou foi
   aberto pelo usuário fora da transmissão (antivírus, ferramentas de administrador, o Playnite aberto à mão), fica de
   fora sem depender de lista nenhuma.
6. **Tem janela visível** de primeiro nível. Programas de fundo e ferramentas sem janela ficam de fora.
7. **Não está na lista fixa de nomes proibidos** (a mesma do ADR 0016: Windows, Sunshine, este app,
   `ApplicationFrameHost`), compilada no auxiliar, mais consoles e instaladores elevados que o próprio Sunshine pode
   rodar (`cmd`, `powershell`, `pwsh`, `WindowsTerminal`, `OpenConsole`, `msiexec`).
8. **Não é um processo crítico do Windows** (`IsProcessCritical`).

Consequências aceitas dessas regras (todas recusam, o que é o lado seguro): um filho do jogo **sem janela** não é
encerrado pelo modo elevado; e um jogo cujo launcher **já fechou** perde o caminho até o Sunshine e também é recusado.

As proteções do usuário (lista do launcher, lista de protegidos, "começou antes da sessão", alvo único, confirmação e
pausa) continuam sendo feitas pelo app, **antes** de chamar a tarefa, como no ADR 0016. O modo elevado não as repete
porque dependeriam do `settings.json`, que qualquer programa do usuário pode alterar; ler um arquivo do usuário num
processo elevado também aumentaria o que pode dar errado lá dentro.

**Nota (2026-12-24, CE1, aceita pelo autor):** a regra 6 continua valendo para o `kill`. O jogo de administrador que ficou preso **sem
janela** não é encerrado: o app avisa e registra. Em 76 pedidos a jogos de administrador (2026-12-10 a 12-24), todos fecharam em até
1,1 s; afrouxar a regra por um caso nunca visto contraria o P4. Reabrir se aparecer.

### 4. O que o modo elevado nunca faz

- **Não escreve em disco.** Nada de log no `%LOCALAPPDATA%`: um processo elevado gravando numa pasta que o usuário
  controla é a porta clássica para um atalho (link simbólico) redirecionar a gravação para um arquivo do sistema. O
  resultado sai só pelo código de saída.
- **Não lê configuração**, não monta caminho a partir de variável de ambiente e não carrega DLL de pasta do usuário. As
  DLLs do Windows só vêm da System32, e o CI roda o auxiliar publicado com as variáveis que mandariam o .NET carregar
  outro GC, um *startup hook* ou um *profiler*, para provar que o NativeAOT as ignora.
- **Não encerra árvores**, não inicia processos e não aceita caminho, nome ou comando como argumento.

### 5. Instalar no PC: o auxiliar vai para uma pasta protegida

- **Pasta protegida:** `%ProgramFiles%\SunshineHelper\`, onde só administradores gravam. A tarefa só aponta para a
  cópia de lá. Esta é a regra mais importante do desenho.
- **Instalar:** na tela Geral, seção "Fechar o jogo", um botão **"Permitir fechar jogos de administrador"**. Ele pede UAC
  **uma vez**; o passo elevado copia o `SunshineHelper.Trigger.exe` do pacote para a pasta protegida e registra a
  tarefa. Quem faz isso é o próprio auxiliar no modo `install`, que **só é alcançado pelo UAC** (a tarefa sempre passa
  `elevated-close` primeiro, regra 1).
- **O Sunshine pode usar a mesma cópia.** Depois de instalar, a tela mostra o caminho novo do auxiliar para o Do/Undo
  Command do Sunshine. Não é obrigatório (a cópia da pasta do zip continua funcionando para `start` e `end`), mas evita
  ter duas cópias com versões diferentes.
- **Remover:** botão **"Remover"** no mesmo lugar (UAC de novo): apaga a tarefa e a cópia. Manualmente:
  `schtasks /delete /tn "SunshineHelper Close Elevated Game" /f` e apagar a pasta.
- **Versão:** a tela compara a versão do auxiliar instalado com a do pacote. Se o app for atualizado e o auxiliar
  mudar, aparece **"Atualizar"** (UAC de novo). Uma cópia antiga continua segura: só faz menos.
- Este é o primeiro passo do instalador que está no backlog; quando ele existir (já rodando como administrador), faz o
  mesmo, e o botão fica para quem usa o zip.
- Conta sem administrador: "privilégios mais altos" não eleva nada. A tela avisa que a função não está disponível.

### 6. O que muda no app (fluxo do ADR 0016)

- Pedir para fechar: se o Windows recusar (`Denied`) **e** a tarefa estiver instalada, o app pede `close` pela tarefa e
  segue igual (espera o teto, confirmação pendente, pausa).
- Encerrar (segunda segurada ou "encerrar sem pedir confirmação"): o app monta a lista como hoje (o jogo e os filhos,
  sem os protegidos) e pede `kill` de um em um pela tarefa para os que estiverem elevados.
- Sem a tarefa instalada: o aviso do log passa a dizer "o jogo roda como administrador; na tela Geral, use 'Permitir
  fechar jogos de administrador'".
- **Como o app acha o jogo (D2c):** o Windows não deixa o app abrir um processo elevado, então o .NET não lê a hora de
  início. O app lê PID, nome e hora de início da lista de processos do Windows (`NtQuerySystemInformation`), que não
  abre nenhum processo, e confere as proteções dele (launcher, lista protegida, aberto antes da transmissão) como
  para qualquer jogo. Um jogo elevado na frente vai direto pela tarefa; um jogo comum cujo pedido o Windows recusar
  também. Esperar o jogo sumir usa a mesma lista (mesmo PID e mesma hora de início).
- **Encerrar pela tarefa encerra só o jogo:** a tarefa age num processo com janela, e o app não consegue abrir os
  filhos de um processo elevado. Filhos sem janela ficam (na prática, somem com o jogo ou não atrapalham).
- **Resposta da tarefa:** o app dispara com `RunEx` e lê `LastTaskResult` quando a tarefa termina (até 12 s). O
  número vira o motivo no `app.log` ("the process was not started by Sunshine", etc.). Sem resposta a tempo, o app
  segue olhando o próprio processo. Os códigos ficam duplicados no app (`ElevatedCloseReason`) e no auxiliar; um
  teste mantém as duas listas iguais.
- A função "fechar o jogo" continua desligada de fábrica, e a permissão de administrador também (não instalada).

### 7. Adendo (2026-11-30, aceito pelo autor): a tarefa pede a frente para o overlay

**Problema (teste no PC, 2026-11-30, `preview.18`):** com um jogo de administrador na frente, o Windows quase nunca
deixa o app (sem administrador) pegar a frente. As formas que o app usa para pedir o foco (uma tecla sem uso enviada
com `SendInput`, ligar a fila de entrada com `AttachThreadInput`) são barradas pela proteção do Windows entre níveis de
integridade (UIPI): um programa comum não manda tecla nem se liga a um programa elevado. O log mostra o overlay abrindo
"sem o foco" várias vezes seguidas com o `bravo` elevado na frente, e o Windows recusando trazer outras janelas para a
frente pela tela Janelas. Com jogos comuns isso não acontece. O mesmo vale depois de uma troca de HDR com o overlay
aberto sem foco: o app não consegue devolver a frente.

**Decisão:**

1. **Uma operação nova na tarefa: `focus`.** Os mesmos três valores de sempre: `focus`, o PID e o horário de início.
   O alvo é **só o próprio app**:
   - o processo se chama `SunshineHelper`;
   - é do mesmo usuário e da mesma sessão;
   - **não** roda como administrador (o app nunca roda);
   - PID e horário de início batem exatamente.
   A tarefa traz para a frente a janela visível de primeiro nível desse processo que está "sempre por cima" (o overlay).
   Ela não aceita outra janela, e as regras da seção 3 para `close`/`kill`/`suspend`/`resume` não mudam.
   - (P1) A janela tem de ser **a única** visível, habilitada e "sempre por cima" do processo, com ou sem dono (o WPF
     dá um dono oculto às janelas fora da barra de tarefas). Com zero ou duas (o overlay e o aviso do fechar o jogo
     ao mesmo tempo), a tarefa recusa em vez de escolher. A regra 5 (aberto pelo Sunshine) não vale aqui: o app é
     aberto pelo usuário.
   - (P1) Recusas novas: nome errado ou app elevado saem com o código **19** ("não é o app"); sem a janela única, com
     o 18; o resto usa os códigos de sempre.
2. **Como a tarefa pede a frente:** ela roda elevada, então pode mandar a mesma tecla sem uso (`0xE8`, que não faz nada)
   para a janela que estiver na frente (normalmente o jogo elevado, mas pode ser qualquer programa) e, em seguida,
   pedir a frente para a janela do overlay. Ela confere se a janela ficou na frente e
   devolve "feito" ou "recusado" pelo código de saída. A tecla é só essa e só uma vez; nenhuma outra entrada é enviada.
3. **Quando o app usa a tarefa:** só quando o pedido normal falha **e** o programa da frente roda como administrador. Com
   o overlay na frente, o resto já funciona sem a tarefa: a tela Janelas traz qualquer janela à frente, e o fechar do
   overlay devolve a frente ao jogo. Por isso um pedido só (para o overlay) cobre:
   - abrir o overlay com um jogo de administrador na frente;
   - a tela Janelas;
   - a volta do jogo à frente depois de uma troca de HDR.
4. **Ordem com a pausa:** com a pausa ligada, o app primeiro pausa o jogo (pela tarefa, como hoje) e depois pede a frente
   pela tarefa. Com o jogo congelado, o botão apertado nesse meio tempo não chega a ele. A tarefa não roda duas vezes ao
   mesmo tempo, e o app já espera 1,1 s entre duas chamadas. A frente chega cerca de 1,5 s depois de abrir o overlay
   nesse caso, e logo depois sem a pausa.
5. **Devolver a frente depois de uma troca de HDR ou resolução:** se, 1 s depois da troca, o programa da frente for o
   launcher e antes era o jogo, o app devolve a frente ao jogo ao fechar o overlay, como já faz. A linha
   `focus: in front before the change…` (PR de diagnóstico, 2026-11-30) confirma no PC se isso basta.

**Riscos:**
- Qualquer programa do usuário pode disparar a tarefa (seção "Riscos aceitos"). Com `focus`, ele não fecha nada, não
  abre nada e não ganha acesso a processo nenhum. Mas um programa que se chame `SunshineHelper` (em qualquer pasta)
  e tenha uma janela "sempre por cima" consegue, pela tarefa, **tirar o foco do teclado da janela da frente, mesmo de
  uma elevada** (um console de administrador, o Gerenciador de Tarefas), e ler o que a pessoa digitar em seguida. Sem
  a tarefa, o Windows quase sempre impede isso. Risco aceito (revisão de segurança do P1): o programa já roda como o
  usuário, e a tarefa só existe depois do "Permitir" na tela Geral. Endurecer (recusar janela transparente ou muito
  pequena) fica como opção se aparecer abuso.
- A tecla `0xE8` vai para a janela da frente, seja qual for. Ela não tem função no Windows e é a mesma que o app já
  usa com jogos comuns.

**PRs:**
- **P1** (Opus · alto, com revisão de segurança por um agente separado):
  - a operação `focus` no auxiliar, com as regras numa parte pura testada;
  - o novo código de saída;
  - `SECURITY.md`.
  Como o auxiliar instalado muda, a tela Geral mostra **Atualizar** (um UAC).
- **P2** (Opus · alto): o app usa a tarefa ao abrir o overlay quando o pedido normal falha com um jogo de administrador
  na frente; ordem com a pausa; roteiro de teste.

**Feito no P2:** o app pede a frente pela tarefa ao abrir o overlay, só quando o pedido normal foi recusado e o programa
da frente roda como administrador (o app não consegue abri-lo), depois da pausa quando ela está ligada. Depois de uma
troca de HDR ou resolução pelo overlay, 1 s depois, se o overlay pegou o foco ao abrir e não está mais na frente, o app
pede a frente de novo (pela tarefa quando o programa da frente roda como administrador); assim fechar o overlay ainda
devolve o jogo. Um auxiliar instalado antes do P1 responde "pedido malformado" e o log pede para clicar em
**Atualizar**.

**Sobre a recusa "not started by Sunshine" (o outro bug do mesmo teste):** a seção 3 já aceita que um jogo cujo
launcher fechou perde o caminho até o Sunshine e é recusado. O PR de diagnóstico mostra no log onde a família quebra.
Qualquer mudança na regra 5 fica para depois dessa leitura, em adendo próprio.

### 8. Adendo (2026-12-16, João, opção A): congelar o jogo e trazer o overlay numa só rodada

Com o jogo de administrador, o app chamava a tarefa duas vezes seguidas (`suspend` e depois `focus`), e a segunda
esperava até 1,1 s (o Windows guarda a hora da última execução em segundos inteiros). Medido no AP4 (2026-12-16,
5 aberturas, `v0.2.0-preview.4`): o overlay só pegava a frente entre 0,8 e 1,1 s depois do combo, com a animação de
entrada já terminada.

- Operação nova, `suspend-focus`: `elevated-close suspend-focus <pid do jogo>:<pid do app> <início do jogo>:<início do app>`.
  São os mesmos três valores de antes, então a definição da tarefa não muda (o auxiliar copiado em `Program Files`
  muda: o botão "Atualizar", com um UAC). Um auxiliar antigo responde `BadArguments` e não faz nada.
- Antes de congelar, o jogo passa por todas as regras da seção 3 e o app pelas regras do `focus` sobre quem ele é
  (nome, não elevado, mesmo usuário e sessão, PID e horário de início). Uma falha e nada é feito.
- Depois de congelar, o auxiliar espera até 500 ms a única janela sempre por cima do app (o app a abre enquanto a
  tarefa começa) e a traz para a frente como no `focus`. Se não der, o jogo **fica congelado** e o código de saída é o
  novo `FrozenNotInFront` (21); quem desfaz é o registro `paused.json` do app, como em qualquer congelamento (P2).
- O alcance não cresce: são o `suspend` e o `focus` que já existiam, com as mesmas regras, numa rodada só.

**No app (PR 2), atrás de `overlay.freezeAndFrontInOneRun` (ligada por padrão desde 2026-12-18, decisão do João, opção A; provada no AP4: frente em 179 a 197 ms; auxiliar antigo cai nas duas chamadas de antes):** vale com o overlay pegando o foco, a
pausa obrigatória (`overlay.freezeFirst`) e jogo de administrador à frente. A janela abre sem nada para ver e sem
ativar, e o painel entra quando a tarefa responde, ou aos 1,5 s. Enquanto está assim, os botões do controle não
escolhem nada. Sem a frente, o app a pede à parte, como antes; auxiliar antigo ou recusa caem no `suspend` sozinho.

### 9. Adendo (2026-12-26, João, opção A): um pai que já saiu continua valendo enquanto o Windows o conhece

**Problema (D-PAUSA-ADMIN-PLAYNITE-BACKUP):** teste livre do João no Xbox, 2026-12-26. Com a cópia de segurança automática do
Playnite ligada (de fábrica vem desligada), a primeira abertura do dia faz a cópia, e o Playnite abre outro dele mesmo e sai. O jogo
de administrador fica com a linhagem partida: `jogo <- Playnite.FullscreenApp <- (gone)`. A regra 5 recusou as 6 pausas e os 2 pedidos
de fechar, e o jogo recebeu os comandos do overlay até o fim da transmissão. A saída do adendo 8 do ADR 0062 não alcança o caso: o
porteiro abriu o Playnite certo, e foi o próprio Playnite que se trocou.

**Decisão:**
1. Na subida da regra 5, um pai que **já saiu** vale como degrau, e só como degrau, enquanto o Windows ainda diz quem o abriu e
   quando. Isso dura enquanto algum programa mantém aberto o processo que saiu, e nesse tempo ninguém mais recebe o número dele.
2. O resto da regra não muda: cada pai é estritamente mais antigo que o filho, e no topo está um `sunshine.exe` **em execução**, como
   `SYSTEM` ou elevado. Um `sunshine.exe` que já saiu não vale. As outras regras da seção 3 ficam iguais, e o alvo tem de estar em execução.
3. Quem mantém aberto é o porteiro, que já dura a transmissão inteira (ADR 0062, adendo 14).
4. O auxiliar pergunta quem é o pai ao próprio processo aberto (`NtQueryInformationProcess`), e não mais à lista de processos do Windows,
   que não mostra quem já saiu. A Microsoft avisa que essa chamada pode mudar: sem resposta, o pedido é recusado.
5. **Sem interruptor:** é correção, e o caminho antigo é o próprio defeito. Operações, argumentos, códigos de saída e tarefa não mudam.

**Riscos:** o alcance continua o da seção "Riscos aceitos": um programa elevado, com janela, do próprio usuário, aberto pelo Sunshine.
Qualquer programa do usuário pode manter aberto um processo que saiu e, com isso, fazer uma ligação verdadeira durar mais. Ele não muda o
pai de um programa que já existe. O que ele abre pode nascer com outro pai, como o porteiro ou o Playnite: isso já era assim, com os pais em
execução. Um jogo cujo launcher já fechou segue recusado, a não ser que algum programa mantenha aberto o launcher que saiu.

**Para quem já deu a permissão:** o auxiliar mudou, então a tela Geral pede **Atualizar** (um UAC). Até lá, o antigo segue funcionando, sem
esta correção.

**Prova na CI:** as regras com processos falsos, cada recusa inclusive; o Windows de verdade com um processo que saiu; e a cadeia inteira com
os programas publicados, com um Playnite de mentira que se reabre (`scripts/ci-smoke-launchwait.ps1`, parte 5): aceita com o porteiro e
recusada sem ele. Revisão de segurança por um agente separado em 2026-12-26: nenhum tipo novo de alvo; só passa a alcançar o jogo cujo
pai do meio já saiu.

## Riscos aceitos

- **Qualquer programa rodando como o usuário pode disparar a tarefa.** O Windows não deixa restringir isso só ao app. O
  pior que esse programa consegue é fechar ou encerrar um programa **elevado, com janela, do próprio usuário, aberto
  pelo Sunshine**. Na prática, um jogo ou o launcher durante a transmissão: perda de progresso, sem ganho de acesso.
  Não abre caminho para rodar código elevado nem para atingir o Windows, serviços, outros usuários ou o que o usuário
  abriu por conta própria.
- **Quem já é administrador** pode fazer tudo isso sem a tarefa; fica fora do escopo, como no `SECURITY.md`.
- **A cópia na instalação:** no instante do UAC, o auxiliar é copiado da pasta do zip. Um programa malicioso que já
  esteja no PC poderia trocar o arquivo antes; é o mesmo risco de qualquer instalador que o usuário aprova, e o UAC
  mostra o nome do programa. A assinatura de código (backlog) reduz isso.

## Suposição a confirmar no PC antes do código

A regra 5 supõe que o jogo descende do `sunshine.exe` (Sunshine abre o Playnite, que abre o jogo). Se o Sunshine abrir
o Playnite por um atalho ou URL, o pai pode ser outro (por exemplo o `explorer`). Conferência: com uma transmissão e o
jogo elevado abertos, rodar no PowerShell (comum, sem administrador):

```powershell
$p = Get-CimInstance Win32_Process -Filter "Name='jr2-process.exe'"
for ($i = 0; $p -and $i -lt 10; $i++) { "{0} ({1})" -f $p.Name, $p.ProcessId; $p = Get-CimInstance Win32_Process -Filter "ProcessId=$($p.ParentProcessId)" }
```

Se a lista chegar a `sunshine.exe`, a regra fica como está. Se não, este ADR é revisto antes do código (a reserva seria
"descende de um processo da lista do launcher", mais fraca porque a lista vem do `settings.json`).

## Dividido em PRs

- **Este PR:** só o ADR, para aprovação.
- **D2a:** o modo `elevated-close` no auxiliar, com as regras da seção 3 numa parte pura testada no CI com processos
  falsos (o auxiliar continua sem referência a Application nem Infrastructure).
- **D2b:** instalar/remover/atualizar pelo UAC e a situação na tela Geral, `SECURITY.md`, guia e roteiro em
  `docs/testes-manuais.md`. Pela revisão de segurança: a pasta instalada é recusada se for um link e recebe
  permissões explícitas (só administradores gravam); uma tarefa de mesmo nome criada antes por outro programa é
  apagada antes de criar a nova; e o app manda o SID da conta que clicou, para a instalação recusar se o UAC for
  aprovado por outra conta de administrador.
- **D2c:** a chamada pelo Agendador de Tarefas e a ligação no `CloseGameService`, com o jogo elevado identificado
  pela lista de processos do Windows (seção 6).
- Todos com Opus · esforço alto e **revisão de segurança por um agente separado** antes de mesclar.

## Alternativas consideradas

- **O próprio `SunshineHelper.exe` num modo elevado** (primeira forma do U1, escolhido pelo autor): é .NET comum com
  WPF; elevado, ele obedece variáveis de ambiente do usuário que carregam DLLs e extrai DLLs nativas na pasta temporária
  do usuário. Seria um caminho silencioso para administrador. Trocado pelo auxiliar NativeAOT, que já está no pacote.
- **Programa novo só para isso** (primeira versão deste ADR): funcionaria igual ao modo no auxiliar, mas o autor não quer
  outro programa, e o auxiliar já tem tudo o que é preciso (NativeAOT, pequeno, sem tela).
- **App inteiro como administrador (U2):** qualquer erro da interface, do leitor do log ou do pipe passaria a ter poder
  total no PC, e tudo o que o app abrisse (pasta do log, navegador) abriria elevado. Contraria os ADRs 0008 e 0012.
  Rejeitada pelo autor.
- **Serviço do Windows rodando como `SYSTEM`:** mais poder do que o necessário, sempre rodando e escutando, e precisa de
  instalador. Rejeitada.
- **Pedir UAC a cada fechamento:** a janela do UAC aparece na área segura do Windows, ruim de responder com o controle
  pela transmissão. Rejeitada.
- **Modo elevado que encerra a árvore inteira ou recebe nome do processo:** dá mais poder a quem dispara a tarefa sem
  necessidade. Rejeitada.
- **Rodar o jogo sem administrador** (desmarcar na aba Compatibilidade, ou `RunAsInvoker`): resolve os jogos que só
  foram marcados assim, e continua sendo a primeira orientação do guia, mas não os que exigem administrador.
- **Não tratar (só o aviso):** era a decisão do ADR 0016; o autor pediu que o app cubra esses jogos.

## Consequências

- Jogos de administrador abertos pelo Sunshine passam a fechar pelo combo, depois de um UAC único.
- O app continua sem administrador e com os mesmos dois arquivos. O único código que roda elevado é o modo
  `elevated-close` do auxiliar, sem estado, numa pasta protegida.
- O auxiliar deixa de ter um único papel (o gatilho do Sunshine); os modos ficam separados no código e nos testes.
- `SECURITY.md` ganha o modo elevado no escopo, com o risco aceito acima.
- O ADR 0016 (seção 6) passa a apontar para este.
