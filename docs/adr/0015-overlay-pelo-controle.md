# 0015. Overlay pelo controle: leitura do controle, combo e janela (Fase 2)

- Status: aceita (2026-12-04, pelo autor)
- Data: 2026-11-23 (revista em 2026-11-27 com as respostas do autor)

## Contexto

O plano técnico pede um overlay aberto por um combo do controle (RF7 a RF10): trocar de perfil, ajustar
resolução, HDR e limite de FPS na hora, listar e fechar janelas e processos e disparar atalhos de teclado,
tudo de longe, só com o controle. O autor definiu: combo e tempo de segurar configuráveis, e **Start + Select
não pode ser o atalho**. A tabela de modelo e esforço põe a máquina de estados do combo (Fase 2) e a proteção e o
encerramento de processos (Fase 3) em Opus · esforço alto.

Respostas do autor (2026-11-24) que mudaram esta proposta:

- **Select + Y segurando 5 s fecha o jogo em foco** (combo e tempo configuráveis). A ideia veio do AutoHotkey
  que ele usa hoje para fechar o jogo e voltar ao Playnite. Esse comando **não pode vazar** para outro programa
  (fechar o Playnite sem querer logo depois de fechar o jogo), e há jogos sem menu "Sair". Essa ação ganhou ADR
  próprio, o [0016](0016-fechar-jogo-pelo-controle.md), e vem **antes** das telas do overlay.
- O overlay abre com **outro combo**, também configurável.
- Combinação exata (um botão a mais cancela): confirmada.
- Na v1, o controle só é lido durante a transmissão: confirmado.

Fatos que pesam na decisão:

- Durante a transmissão, o controle do aparelho chega ao PC como um **controle virtual** criado pelo Sunshine
  (ViGEmBus). Ele é do sistema: o jogo em primeiro plano também recebe os botões (risco R8 do plano).
- A opção `gamepad` do Sunshine, em `auto`, segue o tipo de controle que o cliente informa e pode criar um
  controle no estilo **PlayStation (DualShock 4)** quando o cliente informa sensor de movimento ou touchpad
  ([documentação de configuração do Sunshine](https://docs.lizardbyte.dev/projects/sunshine/master/md_docs_2configuration.html)).
  O XInput só enxerga controles no estilo Xbox.
- Em tela cheia exclusiva de verdade, uma janela por cima pode não aparecer na imagem transmitida (risco R7).
- O botão Guide no Xbox abre a guia do console e não chega ao Moonlight; Start + Select + LB + RB é o atalho do
  Moonlight para encerrar a transmissão.

## Decisão

### 1. Leitura do controle: XInput, só durante a sessão

- O app lê os controles por **XInput** (`XInputGetState` de `xinput1_4.dll`, por P/Invoke gerado pelo CsWin32),
  nos quatro índices, em um serviço em segundo plano (Infrastructure).
- A leitura acontece **só enquanto há sessão ativa** (o mesmo estado que o Painel mostra), a cerca de 60 vezes por
  segundo (a cada 16 ms). Fora da sessão o serviço não consulta nada, para não gastar CPU (meta do plano: menos de
  1% em repouso).
- O botão Guide não é lido (exigiria a função não documentada `XInputGetStateEx`) e não pode fazer parte do combo.
- **Limite aceito na v1:** controle virtual no estilo PlayStation não é visto. O guia explica como resolver no
  Sunshine (opção `gamepad` em `x360`). Ler esses controles (HID ou Windows.Gaming.Input) fica para depois, com
  ADR próprio.

### 2. Máquina de estados do combo (Domain, pura e testada)

O detector recebe "botões apertados agora + instante" de cada controle e decide quando o combo dispara. Fica no
Domain, sem relógio nem Windows, para ser testado com sequências inventadas.

- Estados por controle: **Ocioso** → **Segurando** (exatamente os botões do combo apertados; marca o instante) →
  **Disparou** (passou o tempo de segurar; o evento sai **uma vez**) → **Esperando soltar** (só volta a Ocioso
  quando todos os botões do combo forem soltos).
- **Combinação exata:** o combo só conta se os botões apertados forem exatamente os do combo, nem mais nem
  menos. Apertar um botão a mais durante a contagem cancela (volta a Ocioso). Isso evita disparo no meio do jogo,
  quando o jogador aperta vários botões juntos.
- Soltar qualquer botão do combo antes do tempo cancela. Controle desconectado no meio cancela e zera o estado
  daquele controle.
- Os gatilhos analógicos (LT e RT) e os direcionais analógicos **não** entram no combo na v1: só botões digitais
  (A, B, X, Y, LB, RB, Start, Back, L3, R3 e o direcional).
- Cada controle tem o seu estado; qualquer um dos quatro pode disparar.
- **Progresso da segurada (acrescentado em 2026-11-29):** além de "disparou", o detector conta quando uma
  contagem **começa** (exatamente os botões de um combo ficaram apertados) e quando é **cancelada** (soltou,
  apertou botão a mais, o controle saiu, o combo foi desligado ou mudou, ou a sessão acabou), com quanto tempo
  tinha sido segurado. Toda contagem que começa termina em "disparou" ou "cancelou". Serve para mostrar a
  segurada na tela (o aviso ao segurar Select + Y) e para a gravação de combos pelo overlay. Cancelamentos com
  mais de 0,5 s segurados vão para o `app.log`; apertos mais curtos são jogo normal e não entram.
- O mesmo detector vigia **vários combos** (hoje dois: "fechar o jogo" e "abrir o overlay"); cada um tem o seu
  tempo de segurar. Como a combinação é exata, Select + Y e Select + Y + X são combos diferentes e não disparam
  um ao outro.

Regras de validação de cada combo (o app recusa salvar e diz por quê):

- de **2 a 4 botões**;
- **não pode conter Start e Back juntos** (cobre Start + Select e o atalho de encerrar do Moonlight);
- tempo de segurar de **500 a 10000 ms**;
- os dois combos não podem ter os mesmos botões (mesmo com o "fechar o jogo" desligado, para não surpreender quem ligar depois).

Padrões (no `settings.json`, seção `controller`). A seção é opcional: um arquivo antigo carrega os padrões, sem subir o `schemaVersion`, como já acontece com `launcher` e `language`:

| Combo | Botões | Segurar | Ligado de fábrica |
| --- | --- | --- | --- |
| Fechar o jogo (ADR 0016) | Select (Back) + Y | 5000 ms | não: o usuário liga com uma caixa de marcar |
| Abrir o overlay | L3 + R3 | 3000 ms | sim, quando a janela existir (PR F) |

O padrão do overlay é **proposta**: L3 + R3 quase nunca é apertado junto de propósito, e abrir o overlay não
destrói nada, então pode segurar menos que o "fechar o jogo". O autor confirma ou troca.

### 3. Janela do overlay

- Janela WPF própria, sem borda, sempre no topo, fora do Alt+Tab (`WS_EX_TOOLWINDOW`), **sempre escura**,
  ancorada à direita com cerca de um terço da largura e o resto da tela levemente escurecido (layout do plano).
- A navegação vem do mesmo leitor XInput (direcional, A, B, X, Y), então a janela **não precisa de foco** para
  funcionar.
- Para reduzir o risco R8 (botões chegando ao jogo), ao abrir o overlay o app **tenta trazê-lo para o primeiro
  plano** e, ao fechar, **devolve o foco à janela que estava antes**. O Windows pode recusar essa troca para um
  programa em segundo plano; se recusar, o overlay funciona assim mesmo, o app registra no `app.log` e o jogo pode
  receber os botões. A opção fica configurável ("Tirar o foco do jogo ao abrir", ligada por padrão). A solução
  completa (controle virtual intermediário com ViGEm e HidHide) continua na Fase 4, opcional.
- Enquanto o overlay está aberto, o combo não o reabre; **B** na tela inicial fecha.

**Navegação: o padrão do controle de Xbox (decisão do autor, 2026-11-27).** Em todas as telas e janelas de
confirmação:

- **A confirma** (abre, aplica, dispara, confirma) e **B volta** (sobe um nível, cancela e, na tela inicial, fecha o
  overlay). Nunca o contrário, nem em telas novas.
- O direcional (ou o analógico esquerdo) move o foco; esquerda e direita trocam o valor onde há valor.
- **X** e **Y** são ações secundárias da tela e aparecem sempre no rodapé, com a cor do botão (A verde, B vermelho,
  X azul, Y amarelo). Hoje: Janelas (X fecha, Y finaliza) e Ajustes (Y desfaz).
- Uma confirmação de ação destrutiva mostra só **A Confirmar** e **B Cancelar**.

O protótipo navegável do overlay (artifact, 2026-11-27) foi **aprovado pelo autor** como referência visual; a janela
real (PR F) o segue.

### 4. O que entra em cada PR (ordem)

Primeiro o "fechar o jogo" (pedido do autor), depois o overlay.

| PR | O quê | Modelo |
| --- | --- | --- |
| A | Domain: detector de combo (vários combos) e validação; `settings.json` com a seção `controller` e migração; testes | Opus · alto |
| B | Infrastructure: leitor XInput só durante a sessão; quando um combo dispara, só uma linha no `app.log`. Teste no PC: segurar Select + Y numa transmissão | Sonnet · médio |
| C | Application: regras do "fechar o jogo" (ADR 0016: alvo, proteção, confirmação, pausa), com testes | Opus · alto |
| D | Infrastructure e tela: janela em foco, pedido de fechar, encerrar, devolver o foco ao launcher; caixa "Fechar o jogo com o controle" na tela Geral. Teste no PC com jogos de verdade | Sonnet · médio |
| E | Tela de configurações "Controle": gravar os combos ("Aperte os botões...") com a barra do tempo de segurar e os avisos das regras | Sonnet · médio |
| — | Protótipo navegável do overlay (artifact HTML) para o autor aprovar antes da janela, como o plano pede | Sonnet · médio |
| F | Janela do overlay: tela Início, navegação, "Restaurar agora", foco | Sonnet · médio |
| G | Telas Perfis e Ajustes: trocar de perfil e ajustar no meio da sessão. Decidido no [ADR 0018](0018-trocar-perfil-no-meio-da-sessao.md), dividido em G1 (núcleo, Opus · alto), G2 e G3 (Sonnet · médio) | Opus · alto |
| H | Tela Atalhos: combinações de teclado criadas pelo usuário (SendInput), dividida em H1 (overlay, seção `shortcuts`, envio das teclas) e H2 (tela do app para criar, editar, apagar e restaurar) | Sonnet · médio |

O que resta da **Fase 3** (lista de janelas e processos no overlay, combo de emergência, tela cheia exclusiva)
terá ADR próprio, em Opus · alto, e reaproveita a lista de proteção do ADR 0016.

### Decisões do PR H (atalhos de teclado)

Respostas do autor (2026-11-28):

- Os atalhos são criados e editados numa **tela nova do app** (H2); o overlay só os dispara.
- Ao escolher um atalho no overlay, o overlay **fecha, o foco volta ao jogo e só então** as teclas são enviadas
  (cerca de 250 ms depois), porque o `SendInput` entrega as teclas à janela em primeiro plano.
- De fábrica há quatro, os mesmos do protótipo: **Fechar janela** (Alt + F4), **Trocar de janela** (Alt + Tab),
  **Mostrar a área de trabalho** (Win + D) e **Escape** (Esc). Todos podem ser editados, apagados e **restaurados ao
  padrão de fábrica**.

Como ficou:

- A seção `shortcuts` do `settings.json` é opcional (sem subir o `schemaVersion`). `items` ausente ou `null` quer dizer
  "lista de fábrica"; `[]` é a escolha do usuário de ter apagado tudo e é respeitada. O nome é opcional: sem nome, a
  interface mostra o nome de fábrica do `id` na língua em uso.
- Cada atalho tem de 1 a 4 teclas conhecidas e distintas, com **exatamente uma tecla principal** (Ctrl, Alt, Shift e Win
  só acompanham). Até 30 atalhos; nome de até 40 caracteres.
- A tela Atalhos **não depende da sessão**: continua acesa depois de "Restaurar agora".
- A tela **Atalhos do app** (H2) edita a lista: a tecla principal vem de uma lista ou é gravada ao apertar (o
  Windows engole quase toda combinação com Win, então Win é uma caixa de marcar), e Ctrl, Alt e Shift são caixas
  também. Dá para reordenar, apagar e **restaurar os de fábrica** (volta `items` a ausente, com confirmação).
  Atalho de fábrica sem nome próprio segue a língua em uso. As regras (criar, trocar, apagar, mover, ids) são
  puras e testadas em `ShortcutsEditor`; a janela só desenha.
- **Limite conhecido (UIPI):** um jogo aberto como administrador ignora teclas enviadas por um programa sem
  administrador. O app avisa no log quando o Windows aceita menos eventos do que o enviado; não há contorno na v1.

### Adendo (2026-12-11, aceito pelo autor): painel à esquerda, no estilo do Guia do Xbox (E19a)

- **Problema:** o protótipo de telas (PDF do autor, telas 26 a 34) põe o painel à **esquerda**, com abas no topo e
  rodapé fixo; o texto acima dizia direita, um terço da largura.
- **Decisão:** a janela passa a ancorar à esquerda com 40% da largura (o resto da tela escurecido), com a faixa de
  abas (Início, Perfis, Ajustes, Janelas, Atalhos) mostrando onde o usuário está, linhas com ícone, foco com
  contorno branco, rodapé fixo com os botões do controle e confirmação em cartão no centro. Continua **sempre
  escura**, agora com as cores, tamanhos e raios do Sunrise DS (nada solto no código). A navegação **não mudou**
  (direcional, A, B, X, Y); as abas por LB/RB e as ações rápidas do Início vêm no E19b, e os chips "Jogo congelado"
  e "Playnite silenciado" junto com elas.
- **Riscos:** nenhum novo para o jogo: a janela continua sem foco obrigatório e o orçamento de abrir (< 150 ms) vale;
  a animação de entrada (200 ms) respeita "reduzir animações" do Windows.

### Adendo (2026-12-11, aceito pelo autor): abas por LB/RB, ações rápidas e chips no Início (E19b)

- **Problema:** o Início listava as telas como linhas; o protótipo (telas 26 a 34) as põe como **abas** (LB/RB) e deixa
  o Início para ações rápidas. Controle e Marcar problema não aparecem no PDF; o autor decidiu: Controle continua no
  overlay e Marcar problema vira uma aba própria, as duas no mesmo desenho.
- **Decisão:** sete abas na ordem Início, Perfis, Ajustes, Janelas, Atalhos, Controle e Problema (a última só com o
  interruptor `diagnostics.markProblem` ligado). LB volta e RB avança, **sem dar a volta**, pulando a aba que não
  funciona agora; ficam paradas enquanto há uma pergunta aberta (restaurar, finalizar, salvar no perfil), uma troca
  em andamento ou uma gravação de combo. B numa aba volta ao Início; no Início, fecha. O Início traz as ações
  Voltar ao Playnite, Fechar o jogo, Restaurar agora e Gerar relatório (o pacote de diagnóstico), e os chips
  "Jogo congelado" e "Playnite silenciado" (este lê só a nota do ADR 0063, sem tocar no mixer).
- **Fica para o E19c:** "Voltar ao Playnite" e "Fechar o jogo" aparecem com a etiqueta EM BREVE. Fechar com o jogo
  congelado mexe em congelamento e encerramento de processo (retomar, escolher o alvo sem a janela da frente) e pede
  plano próprio antes do código.
- **Riscos:** nenhum novo para o jogo; as teclas LB/RB só valem com o overlay aberto.

## Alternativas consideradas

- **Windows.Gaming.Input** em vez de XInput: enxerga também controles no estilo PlayStation, mas o
  comportamento com a janela sem foco e em segundo plano precisa ser medido no PC. Fica como caminho para ler o
  DualShock 4 depois, não como base da v1.
- **Raw Input / HID direto:** mais trabalho (um formato por fabricante) sem ganho para o controle Xbox, que é o
  caso comum no Moonlight.
- **Combo "contém" (aceitar botões a mais):** mais fácil de acertar, mas dispara por acidente no meio do jogo.
- **Ler o controle o tempo todo:** permitiria o overlay fora da transmissão, mas gasta CPU sempre. Pode virar
  opção depois, se houver pedido.
- **Janela que nunca toma o foco (`WS_EX_NOACTIVATE`):** não incomoda o jogo, mas deixa os botões chegarem a ele
  com certeza. Preferido tentar tomar o foco, com a opção de desligar.
- **Bloquear os botões no jogo já na v1 (ViGEm + HidHide):** resolve o R8, mas exige instalar drivers de
  terceiros. Fica para a Fase 4.

## Consequências

- O detector de combo é testável no CI sem controle nenhum; o leitor XInput e a janela só se validam no PC do autor
  (roteiros em `docs/testes-manuais.md`).
- `settings.json` ganha a seção `controller`; versões antigas do arquivo continuam abrindo com os padrões.
- Quem usa controle no estilo PlayStation precisa pôr o `gamepad` do Sunshine em `x360` até haver suporte; o guia
  e o README dizem isso.
- O risco R8 continua aberto na v1: o guia explica que, se o Windows recusar a troca de foco, o jogo pode receber
  os botões enquanto o overlay está aberto.
- **Teste da `preview.7` (2026-11-29):** em 2 de 6 aberturas o Windows recusou o foco (o app só pedia uma vez). Nas
  outras 4 o overlay pegou o foco e, mesmo assim, o JR2 continuou recebendo os botões: há jogos
  que leem o controle (XInput) em segundo plano, então o foco reduz o R8 só nos jogos que param de ler sem foco (é o
  padrão do Unreal e do SDL, por exemplo). O app passou a insistir no foco em três passos (pedido simples; o mesmo
  depois de mandar uma tecla sem uso, porque o Windows deixa o programa que mandou a última entrada trocar o foco; e
  juntar por um instante a entrada da janela da frente) e registra no log qual passo funcionou. Pausar o jogo enquanto
  o overlay está aberto fica para um ADR próprio.
- A troca de perfil no meio da sessão mexe no núcleo; está no [ADR 0018](0018-trocar-perfil-no-meio-da-sessao.md).

## Adendo E27 (2026-12-12): cartão do jogo e aviso do RTSS no Início

O protótipo de telas não mostrava o que o E27 pede. O João aprovou uma proposta (imagem local
`docs/plano/briefings/comparacao/e27-proposta.png`), que passa a valer como referência:

- **Cartão do jogo** (E27a, interruptor `overlay.nowPlaying`): capa, nome, loja e há quanto tempo a transmissão está
  ligada; sem jogo aberto, uma linha com o tempo. O foco não entra no cartão. Os dados são os do arquivo da extensão do
  Playnite (ADR 0022), só para mostrar.
- **Aviso "RTSS fechado · A para abrir"** (E27b): primeira linha da lista, o foco continua abrindo em "Voltar ao
  Playnite". Interruptor `overlay.rtssWarning`; só aparece quando o perfil em uso limita o FPS.

**Como o RTSS abre (decisão do João, 2026-12-12):** o app executa, sem argumentos, a tarefa agendada `RTSS` que o
próprio RTSS cria com "Start with Windows", e só quando o programa dela é o `RTSS.exe` instalado. Não cria nem muda
tarefa, o app continua sem administrador (P4) e o RTSS não é tocado (P5). Sem essa tarefa, o aviso aparece sem a ação
e diz como ligar a opção. Descartado: um modo novo no auxiliar elevado, que ampliaria o privilégio.

## Adendo I33 (2026-12-14): aviso "Aguardando conexão com o Controle…" no começo da transmissão

**Contexto.** O controle do aparelho chega ao PC alguns segundos depois de a transmissão começar (no AP4, cerca de
11 s; o Moonlight só anuncia o controle depois do primeiro movimento, `docs/plano/s-adb-resultado.md`). Nesse tempo os
botões não fazem nada e a pessoa não sabe por quê. O João decidiu (2026-12-14) mostrar um aviso, sem investigar a
causa do atraso agora (Sunshine e Moonlight, P5), mas deixando o log pronto para essa investigação.

**Decisão (João, 2026-12-14: opção B; depois do primeiro teste no AP4, a forma abaixo e "pode seguir" na opção A).**
- **Cartão** (fundo e tamanho: adendo PV9 do ADR 0016) idêntico ao aviso de fechar o jogo (mesma janela, canto superior direito, sempre escuro, sem foco e sem
  clique), só com "Aguardando conexão com o Controle…" (pt-BR e en) e, ao lado, um **círculo** que se completa nos
  30 s em que o cartão fica (o contador). O protótipo não tem essa tela.
- **30 s** depois de aparecer, sem controle, o cartão dá lugar a um **ícone de controle desconectado** (o ícone do
  controle com um risco, desenhado com as chaves do tema e não como imagem), sem cartão em volta, **70% visível**
  (`Opacity.Hint`) e piscando devagar até 40% (`Opacity.HintDim`, meia piscada em `Motion.Pulse`, 1 s), do tamanho de
  um ícone do overlay (`Size.OverlayIcon`), no mesmo canto. Parado se o Windows pede menos animações. O ícone só some
  quando um controle é reconhecido ou quando a transmissão acaba.
- Aparece no começo da transmissão (também na retomada) só se o PC não vê nenhum controle XInput; com a cortina na
  tela, espera ela sair. Um controle já presente no começo faz nada aparecer.
- Não pega o foco nem recebe Esc ou clique: nunca tira o controle e o teclado do Playnite ou do jogo (P1).
- **Log para investigar o atraso** (`controller#2108`, **também com o interruptor desligado**, só sem o cartão): começo
  da espera, cortina na tela e quando saiu, cartão mostrado, troca pelo ícone, **em qual entrada o controle chegou e
  quantos ms depois do começo da transmissão e do cartão**, ou o fim da transmissão sem controle. Com as linhas do
  Sunshine que o app já registra (`monitor#7021`, cliente conectado) dá para separar o tempo de conexão do de
  reconhecimento.
- Custo (P13): lê os controles uma vez por segundo do começo da transmissão até um controle aparecer (a transmissão
  inteira, se ela for jogada sem controle); fora da transmissão, nenhum timer nem janela. A piscada do ícone anima na
  taxa da tela (regra dos efeitos fluidos) só enquanto ele está na tela.
- Atrás do interruptor `session.controllerNotice`, desligado na primeira preview (`docs/interruptores.md`).

**Código.** Regra: `Application/Controller/ControllerWaitNotice.cs` (testes em `ControllerWaitNoticeTests`); cartão e
ícone: `App/CloseGameAlertWindow.ControllerWait.cs`; ligação: `App/Services/ControllerWaitHost.cs`; chaves novas no
`tokens.json` (Sunrise DS): `Motion.Pulse`, `Opacity.Hint`, `Opacity.HintDim`; geometria `Icon.Slash`.

## Adendo I30 (2026-12-14): Restaurar agora e Gerar relatório na aba Problema

- **Pedido do autor:** levar "Restaurar agora" e "Gerar relatório" do Início para a aba Problema.
- **Decisão (opção A, "pode seguir"):** a aba Problema passa a existir sempre e traz, nesta ordem, Restaurar agora,
  Gerar relatório e Marcar problema (este só com `diagnostics.markProblem`). O Início fica com Voltar ao Playnite e
  Fechar o jogo, que passam a vir ligados (`overlay.backToPlaynite` e `overlay.closeGame`), para não abrir vazio.
- **Diferença do protótipo:** as telas 26 e 32 põem as duas ações no Início e não têm a aba Problema; vale o pedido.
- **Atalho (autor, "pode seguir" = opção A):** LB no Início pula para a aba Problema, para restaurar custar 3 ações
  (LB, A, A) em vez de 8. É a única volta: nas outras abas, e com RB, continua sem dar a volta (muda o E19b).

## Adendo I32 (2026-12-14): Telemetria do RTSS na aba Atalhos

- **Pedido do autor:** ligar e desligar pelo overlay os números de desempenho que o RTSS desenha sobre o jogo (o OSD).
- **Decisão (opção A, "pode seguir"):** uma linha **"Telemetria do RTSS"**; o desenho proposto a punha no Início,
  abaixo de "Fechar o jogo", e o autor pediu na revisão visual que ela fosse **a primeira linha da aba Atalhos**, como
  um atalho. No lugar das teclas, um selo diz o estado ("Ligada", "Desligada" ou "RTSS fechado"); A liga ou desliga
  (rodapé "Ligar" ou "Desligar"). Com o RTSS fechado, sem transmissão ou depois de "Restaurar agora", a linha fica
  apagada e a seleção não chega nela. Ao entrar na aba, a seleção começa nela se estiver disponível; os atalhos
  seguem abaixo como antes.
- **Como:** pela mesma chamada que os atalhos do próprio RTSS usam (`SetFlags`/`GetFlags` do `RTSSHooks64.dll`, bit
  `RTSSHOOKSFLAG_OSD_VISIBLE`). Não depende dos atalhos configurados no RTSS, lê o estado real, não pede administrador
  e não grava arquivo (provado no PC do autor, 2026-12-14: 1 → 0 → 1 lido de volta). Não abre o RTSS.
- **Alternativa recusada (B):** enviar Ctrl+End/Ctrl+Home como na aba Atalhos: depende dos atalhos de cada pessoa e não
  sabe o estado, então não mostraria "Agora: …" nem conseguiria desfazer.
- **Começa desligada (autor, 2026-12-14):** com o interruptor ligado, toda transmissão começa com os números
  escondidos; o autor liga pelo overlay quando quiser. Trocar de perfil no meio não os esconde de novo. Com o RTSS
  fechado no começo nada é gravado nem escondido.
- **P2:** módulo de snapshot `rtss-osd` (ordem 11): no começo da transmissão lê o estado e esconde os números; no fim (e na recuperação
  depois de uma queda, se o RTSS estiver aberto) devolve como estava, se mudou. Com o interruptor desligado nada é
  gravado nem devolvido. RTSS fechado no fim não é falha; RTSS que recusa vira aviso, sem prender a sessão.
  Lendo o estado no começo, o módulo responde "mudou" mesmo sem mudar nada: o orquestrador nunca devolve um módulo que
  disse não ter o que fazer (D-RTSS-OSD-DEVOLVE, 2026-12-14).
- **Log:** `overlay#2004` (mudou pelo overlay ou voltou no fim) e `overlay#2005` (o RTSS não aceitou).
- **Custo (P13):** lê o estado ao abrir o overlay e a cada 2 s com ele aberto (lista os processos, como o aviso do RTSS
  fechado); fora do overlay, nada.
- **Diferença do protótipo:** a tela 30 (Atalhos) não tem essa linha; vale o pedido do autor.
- Atrás do interruptor `overlay.rtssOsd`, desligado na primeira preview (`docs/interruptores.md`).

**Código.** `Application/Overlay/IRtssOsd.cs`, `Application/Overlay/RtssOsdModule.cs`,
`Application/Overlay/OverlaySession.RtssOsd.cs`, `Infrastructure/Fps/RtssOsd.cs` (+ `RtssHooks.GetFlags/SetFlags`);
linha e seleção em `Application/Controller/ShortcutsModel.cs` e `App/OverlayWindow.xaml.cs` (`BuildRtssOsdRow`);
testes em `OverlayModelRtssOsdTests`, `RtssOsdModuleTests` e `OverlayRtssOsdTests`.

## Adendo D-OVERLAY-PAUSA-QUADROS (2026-12-20): o Windows mistura o overlay com o jogo

- **Problema (autor):** a animação do overlay não é regular. No `app.log` (`overlay#2006`, 2560 × 1440, 180 pedidos por
  segundo): entrada com mediana de 67 quadros por segundo em 391 medidas, saída com mediana de 77 em 390.
- **Causa medida:** a janela cobre a tela toda e usa `AllowsTransparency` do WPF, que traz cada quadro de volta da placa
  de vídeo para entregá-lo ao Windows. A cortina (ADR 0034), que não usa isso, chega a 180 no mesmo monitor.
- **Medida à parte** (programa separado, mesma animação, PC sem jogo nem transmissão, 8 rodadas alternadas; medianas):

| Janela | Entrada | Saída |
|---|---|---|
| `AllowsTransparency` (a de antes) | ~145 por segundo | ~90 por segundo |
| misturada pelo Windows | ~167 por segundo | ~172 por segundo |

- **Com a janela do próprio app** (mesmo PC parado, 6 rodadas alternadas; medianas): entrada de ~136 para ~168 e saída de ~96
  para ~174 por segundo. A maior parada de cada animação quase não mudou (~17 ms nos dois modos).

- **Decisão:** com `overlay.smoothWindow`, a janela abre sem `AllowsTransparency`, com fundo transparente e a moldura do
  DWM estendida à janela inteira (`GlassWindow`). As cores lidas na tela foram as mesmas nos dois modos.
- **Recusado:** separar o fundo escuro e o painel em duas janelas (mais peças para alinhar e para dar o foco).
- **Em aberto:** com jogo e transmissão a entrada é bem mais lenta que no programa separado; quanto disso vem da cópia só
  o aparelho de teste mostra. HDR e troca de resolução com o overlay aberto também faltam conferir.
- **Log:** `overlay#2006` termina com `mixed by Windows` ou `mixed by WPF`.
- Desligado na primeira preview (`docs/interruptores.md`).

## Adendo 2 D-OVERLAY-PAUSA-QUADROS (2026-12-20): o overlay cobre o jogo congelado com a foto dele

- **Causa provada (AP4, #522):** com o jogo de tela cheia congelado por baixo, a entrada fica em ~67 quadros por segundo
  nos dois modos da janela, mesmo com o jogo parado. Com o FreeSync desligado chega a ~170: a tela segue o ritmo do jogo
  parado, não do overlay. Não é tranco do app.
- **Medida à parte** (VrrProbe: programa separado, PC sem transmissão, FreeSync ligado, Bloodborne, 8 rodadas; o jogo roda
  2 s, congela e a janela aparece; medianas, entrada · parado):

| Janela | Entrada | Parado |
|---|---|---|
| transparente (como hoje) | ~79 por segundo | ~81 por segundo |
| opaca, com a foto do jogo sob o véu | ~152 por segundo | 180 por segundo |
| opaca lisa | ~156 por segundo | 180 por segundo |

- **Decisão (autor, opção A):** com `overlay.coverGame`, quando o jogo foi congelado **antes** de a janela aparecer, o app
  copia a tela principal por GDI (o quadro parado) e a janela abre opaca, com a foto num `Image` por baixo do véu. Mesmo
  visual. Tem precedência sobre `overlay.smoothWindow`.
- **Quando não vale:** pausa que falhou ou passou do limite, programa que não se pausa (Playnite, exceção), overlay sem
  congelar antes, jogo de administrador com `overlay.freezeAndFrontInOneRun` (a janela abre antes de o jogo congelar) e
  foto recusada pelo Windows (linha de aviso no log). Nesses casos a janela é a de antes.
- **Saída:** a foto fica fora do painel que desaparece aos poucos; o jogo só volta depois de os botões serem soltos, com a
  janela já saindo. Por um instante a foto parada pode ficar sobre o jogo vivo, até a janela fechar.
- **Riscos a medir no aparelho:** com HDR a foto por GDI sai em cores SDR; o tempo da foto em 4K entra no orçamento da
  abertura (ADR 0043).
- **Log:** `overlay#2007` ganha `picture-ms`; `overlay#2006` termina com `over the picture of the game`.
- **Código:** `Infrastructure/Overlay/GdiScreenCopy.cs`, `Application/Overlay/ScreenPicture.cs`,
  `OverlaySession.FreezeFirst.cs` (`CoverFor`), `App/OverlayWindow.xaml.cs` (`GamePicture`), `WindowsOverlayDesktop`;
  testes em `OverlayCoverGameTests` e `OverlayEntranceTests`.
- Desligado na primeira preview (`docs/interruptores.md`).

## Adendo 3 D-OVERLAY-PAUSA-QUADROS (2026-12-20): a foto também no jogo de administrador (uma só rodada da tarefa)

- **Visto no celular (main #523, sem o roteiro de teste):** no Wonder a entrada seguiu em ~80 a 100 quadros por segundo;
  o log dizia `taken-with-freeze` e `mixed by Windows`, sem foto. Nesse caminho a janela abre invisível **antes** de o
  jogo congelar (a tarefa precisa achá-la), então a regra do adendo 2 não se aplicava.
- **Decisão (autor, 2026-12-20):** com `overlay.coverGame`, quando a rodada responde que o jogo congelou (`yes`), o app tira
  a foto logo antes de a janela aparecer e a põe na janela que já existe (`IOverlaySurface.CoverWith`): fundo opaco e o
  vidro do Windows desfeito (`GlassWindow.Remove`), para o Windows ver uma janela opaca sobre o jogo.
- **Limite:** só a janela misturada pelo Windows (`overlay.smoothWindow`) aceita; a misturada pelo WPF fica transparente
  para sempre depois de criada e segue como antes (linha no log). Sem resposta em 1,5 s ou pausa que falhou: sem foto.
- **A provar no aparelho:** que a janela sem o vidro solta a tela do ritmo do jogo parado como a janela criada opaca.
- **Código:** `OverlaySession.FreezeFirst.cs` (`CoverLate`), `OverlayWindow.xaml.cs` (`CoverWith`), `GlassWindow.Remove`;
  testes em `OverlayCoverGameTests` e `OverlayEntranceTests`.

## Adendo 4 D-OVERLAY-FOTO-ZOOM (2026-12-20): a foto em pixels reais

- **Visto no Xbox (4K 60, HDR, #524):** ao abrir o overlay a foto do jogo aparecia com zoom.
- **Causa provável (a confirmar pelo log):** o app não declara escala por monitor; o WPF guarda a escala do Windows do
  momento do login. Quando a sessão muda a resolução e o Windows muda a escala, `GetSystemMetrics` mostra ao app uma tela
  menor, e a cópia GDI pegava só o canto superior esquerdo, esticado na janela toda.
- **Correção:** só durante a cópia a thread passa a ver os pixels reais (`SetThreadDpiAwarenessContext`, por monitor v2)
  e volta à escala de antes logo depois. A janela continua como está (o Windows a estica para a tela; a foto pode ficar
  um pouco menos nítida, sem zoom).
- **Log:** `overlay: picture of the frozen game: LxA (the app sees the screen as LxA)`; tamanhos diferentes confirmam a causa.
- **Código:** `GdiScreenCopy.cs`, `ScreenPicture.Describe`, `OverlaySession.FreezeFirst.cs` (`TakePicture`); testes em
  `GdiScreenCopyTests` e `OverlayCoverGameTests`.

## Adendo 5 PV2 (2026-12-22): a foto fica na resolução da tela
- **Medido (PC de desenvolvimento, 2560×1440):** quase todo o custo da foto é o Windows ler a tela inteira (~23 de
  ~27 ms). Reduzir a foto para 1920 de largura economiza ~5 ms; o modo de redução suave (HALFTONE) fica mais lento que a
  foto inteira. Estimativa em 4K: 15 a 25 ms a menos nos 63 a 94 ms de hoje.
- **Decisão do João:** sem ganho que compense, a foto continua na resolução em que o jogo é exibido (adendo 4). Captura
  pela placa de vídeo fica como ideia (I45), a estudar só se a abertura passar de 150 ms no uso.
