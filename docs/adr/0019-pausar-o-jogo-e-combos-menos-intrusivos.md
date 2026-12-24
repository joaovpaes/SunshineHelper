# 0019. Pausar o jogo com o overlay aberto e combos que incomodam menos

- Status: aceita (2026-12-04, pelo autor)
- Data: 2026-11-29
- Complementa: 0015 (risco R8), 0016 (quem é "o jogo" e as proteções) e 0017 (modo elevado do auxiliar)

## Contexto

Teste da `v0.1.0-preview.7` no PC do autor (2026-11-29, `app.log` da sessão das 10:21):

- **O jogo continua recebendo o controle com o overlay aberto.** Em 4 das 6 aberturas o overlay pegou o foco e, mesmo
  assim, o JR2 reagiu aos botões em todas. Há jogos que leem o controle (XInput) em segundo
  plano; o foco só ajuda nos que param de ler sem foco (padrão do Unreal e do SDL, por exemplo). O foco ficou mais
  firme no PR #104, mas isso não resolve esses jogos.
- **O próprio combo chega ao jogo e ao launcher.** Segurar L3 + R3 no Playnite abria a aba de filtros toda vez, porque
  R3 abre essa aba. O app só **escuta** o controle (XInput é de leitura): ele não consegue segurar um botão antes de o
  jogo ver. O botão chega ao jogo no instante em que é apertado, muito antes de o combo completar o tempo.
- O autor preza muito a experiência de uso e pediu soluções para os dois pontos.

Respostas do autor (2026-11-29):

- Pausa **desligada de fábrica**; liga na tela Controle.
- Jogos de administrador **também pausam**, pela tarefa agendada do ADR 0017.
- Para o combo: aceitar **LT e RT** como botões do combo, **dicas na tela Controle**, **mudar o combo de fábrica** do
  overlay e deixar o **driver** (esconder o controle do jogo) para a Fase 4.

Fatos que pesaram:

- O Windows congela todas as threads de um processo com `NtSuspendProcess` e as solta com `NtResumeProcess` (ntdll).
  As duas funções não estão na documentação oficial, mas existem desde o Windows XP e são as que o Monitor de Recursos
  usa no "Suspender processo". Congelar thread por thread (`SuspendThread` sobre uma lista de threads) é documentado,
  mas perde threads criadas durante a varredura; a função do processo inteiro não tem esse buraco.
- O congelamento é **contado**: cada suspensão soma um, cada retomada tira um, e o processo só volta quando chega a
  zero. Retomar um processo que o app não congelou poderia soltar algo congelado por outro programa (um depurador).
- Um processo congelado **nunca volta sozinho**. Se o app cair com o jogo congelado, o jogo fica parado até alguém
  retomá-lo; numa transmissão, o usuário não tem como fazer isso pelo controle.
- Processos protegidos (anticheat, alguns jogos com DRM) recusam o acesso de suspender, e jogos online podem perder a
  conexão se ficarem parados.
- Um jogo de administrador não pode ser aberto pelo app (ADR 0017); só o modo elevado do auxiliar consegue congelá-lo.

## Decisão

### 1. Opção "Pausar o jogo enquanto o overlay está aberto"

- Fica na tela **Controle**, seção do overlay, **desligada de fábrica** (seção `controller.overlay`, campo
  `pauseGame`, opcional, sem subir o `schemaVersion`). O texto da opção avisa: "a imagem e o som do jogo param;
  jogos online podem cair e alguns jogos com anticheat não deixam".
- **Quem é pausado:** o processo da janela que estava na frente quando o overlay abriu, **só ele** (sem filhos), e só se
  passar nas mesmas proteções do "fechar o jogo" (ADR 0016): não é Windows, Sunshine, este app, o launcher nem a lista
  de protegidos, e não estava aberto antes da sessão. Se não passar, o overlay abre normal e o log diz por quê.
- O processo é identificado por **PID e hora de início** (o Windows reaproveita PIDs), como no ADR 0017.

### 2. Quando congela e quando solta

- **Congela** logo depois de o overlay aparecer e pegar o foco (a imagem parada do jogo fica atrás do overlay na
  transmissão).
- **Solta antes de tudo que precisa do jogo vivo**, nesta ordem: fechar o overlay → **retomar** → devolver o foco →
  (no caso de atalho) esperar e mandar as teclas. Também retoma antes de o combo "fechar o jogo" agir, se ele vier
  com o overlay aberto.
- Trocar de perfil, ajustar e "Restaurar agora" **não** retomam: o jogo vê a mudança de tela quando voltar (o mesmo que
  acontece com um jogo em segundo plano). O roteiro de teste confere isso.

### 3. Garantia de volta (a regra mais importante)

Um jogo congelado esquecido é pior que o problema que a pausa resolve. Por isso:

- **Antes de congelar**, o app grava `paused.json` (PID, hora de início, se foi pela tarefa elevada), do mesmo jeito
  atômico do snapshot. Só depois congela. Ao retomar, apaga o arquivo.
- **Ao abrir**, se o `paused.json` existir (o app caiu ou foi fechado à força com o jogo congelado), o app retoma esse
  processo (se ainda for o mesmo PID com a mesma hora de início) e apaga o arquivo, antes de qualquer outra coisa.
- **Ao sair do app** (bandeja → Sair, desligamento do Windows), retoma antes de fechar.
- **Fim da sessão** (o overlay fecha sozinho, e o app também retoma quando o leitor do controle vê a sessão acabar)
  retoma como o B. "Restaurar agora" **não** retoma: o overlay continua aberto (seção 2).
- **Limite de tempo:** se o overlay ficar aberto mais de **10 minutos** com o jogo congelado, o app retoma o jogo
  sozinho (o overlay continua aberto) e registra no log. Evita um jogo parado por esquecimento.
- O app nunca retoma um processo que ele mesmo não congelou (só o do `paused.json`), e congela no máximo um por vez.
- Se congelar falhar (acesso negado, processo protegido), nada muda e o log diz o motivo. Se retomar falhar, o app
  tenta de novo a cada abertura do overlay e ao abrir o app, e avisa no log com nível de aviso.

### 4. Jogos de administrador: o modo elevado ganha `suspend` e `resume`

- O modo `elevated-close` do auxiliar (ADR 0017) passa a aceitar, além de `close` e `kill`, as operações `suspend` e
  `resume`, com **as mesmas oito conferências** do ADR 0017 (mesmo processo, elevado, mesmo usuário e sessão, aberto
  pelo Sunshine, com janela, fora da lista fixa, não crítico). O nome da tarefa e do modo não mudam.
- Continua **sem escrever em disco**: quem grava o `paused.json` é o app, antes de chamar a tarefa.
- A tarefa já instalada aponta para a cópia em `Program Files`; o auxiliar novo chega por **"Atualizar"** na tela
  Geral (a comparação de versão do ADR 0017). Uma cópia antiga recusa `suspend` (argumento desconhecido), e o app
  então registra "atualize a permissão na tela Geral" e não pausa.
- Este PR passa por **revisão de segurança** (Opus, esforço alto), como o D2a.

### 5. Combos que incomodam menos

- **LT e RT viram botões do combo.** O leitor XInput trata um gatilho como apertado acima da metade do curso
  (`> 127` de 255) e o soma à máscara com bits próprios, fora dos 16 do XInput (`LeftTrigger = 0x10000`,
  `RightTrigger = 0x20000`). A gravação na tela Controle passa a aceitá-los; as regras (2 a 4 botões, nunca Start +
  Select, combos diferentes entre si) não mudam, e o gatilho conta como um botão.
- **Combo de fábrica do overlay:** sai L3 + R3. O novo é escolhido no teste do PC entre poucos candidatos (por exemplo
  **LT + RT + Select** ou **LT + RT**), pelo critério "não faz nada no Playnite e nos menus". Vale para quem nunca
  gravou um combo e para o "Voltar ao padrão"; quem gravou o seu continua com ele. O `settings.json` de quem já salvou
  as opções do overlay guarda o L3 + R3 por escrito, então o app **não** troca sozinho: a tela Controle mostra uma
  dica para quem ainda está no L3 + R3.
- **Dicas na tela Controle:** um texto curto explica que o jogo e o launcher também veem os botões do combo, e sugere
  gatilhos e botões que o seu launcher não usa.

### 6. Fase 4: esconder o controle do jogo (fora desta etapa)

A solução completa para os dois pontos é o app ser o **único** a ver o controle do Sunshine e repassar os botões para
um controle virtual próprio (ViGEm), escondendo o original dos jogos (HidHide). Assim o app pode engolir os botões do
combo e tudo o que for apertado com o overlay aberto, sem pausar o jogo. Exige instalar dois drivers de terceiros e
ainda é preciso confirmar se o HidHide consegue esconder o controle virtual que o próprio Sunshine cria. Fica
registrado para a Fase 4, opcional.

### 7. PRs

| PR | O quê | Modelo |
| --- | --- | --- |
| I1 | Pausa no app: opção, regras de quem pausar (puras e testadas), `paused.json` e retomada ao abrir/sair/limite de tempo, `NtSuspendProcess`/`NtResumeProcess`, ordem com fechar/atalho/combo, roteiro | Opus · alto |
| I2 | Modo elevado: `suspend` e `resume` no auxiliar com as conferências do ADR 0017, app chamando pela tarefa, aviso de "Atualizar", revisão de segurança | Opus · alto |
| I3 | LT e RT no combo (leitor, máscara, gravação, nomes dos botões em pt-BR e en), dicas na tela Controle, candidato a combo de fábrica (decidido no teste) | Sonnet · médio |

## Alternativas consideradas

- **Pausar thread por thread (`SuspendThread`):** documentado, mas perde threads criadas durante a varredura, e o
  jogo pode seguir lendo o controle numa delas.
- **Pedir ao jogo para pausar (mandar Start ou Esc):** depende de cada jogo, abre menus, e não para quem lê o
  controle num menu.
- **Minimizar o jogo:** muitos jogos continuam lendo o controle minimizados, e a troca de modo pode fazer a imagem da
  transmissão piscar ou mudar de resolução.
- **Pausa ligada de fábrica:** melhor experiência logo de cara, mas derruba jogos online e briga com anticheat sem o
  usuário saber por quê. O autor escolheu desligada.
- **Engolir o combo sem driver:** não existe jeito de um programa comum impedir que um botão de XInput chegue a outro
  processo; só o driver da Fase 4.

## Consequências

- Com a pausa ligada, jogos que leem o controle em segundo plano param de reagir com o overlay aberto; a imagem e o
  som do jogo param até ele fechar.
- O app ganha um segundo arquivo de estado (`paused.json`) com a mesma disciplina do snapshot: gravar antes de agir,
  conferir ao abrir.
- O modo elevado do auxiliar faz duas coisas a mais. O pior que outro programa do usuário consegue com isso é congelar
  um jogo elevado aberto pelo Sunshine (perde a partida, não ganha acesso), menos do que o `kill` que já existe.
- Combos com gatilhos reduzem o incômodo, mas nenhum combo é invisível para o jogo até a Fase 4.
- Áudio pode dar um estalo curto ao congelar ou soltar, e um jogo pode estranhar a mudança de resolução feita enquanto
  estava congelado. Só o teste no PC diz; o roteiro do I1 confere os dois.

## Adendo (2026-12-16): troca de resolução com o jogo congelado (D-OVERLAY-RESOLUCAO-CONGELADO)

Um jogo congelado não se redesenha: depois de trocar a resolução pelo overlay ele fica do tamanho antigo e o resto da
tela mostra o que está atrás dele. O João escolheu (opção B) **manter o jogo congelado e cobrir o fundo de preto** até o
overlay fechar; o jogo se ajusta ao fechar. A alternativa (soltar o jogo por uns segundos e congelar de novo) foi
recusada: sairia um pouco de som e o controle poderia chegar ao jogo. A janela do overlay também passa a ocupar a tela
nova. Só vale quando a resolução da tela muda de fato (lida antes e depois da troca; uma recusa do driver não cobre) e o
jogo está congelado; HDR e FPS não cobrem. Sem interruptor: é correção
de defeito e só muda o desenho do overlay.

## Adendo (2026-12-24, aceito pelo autor no plano de 2026-12-23): a imagem do jogo continua na troca (D-FOTO-PRETA-RESOLUCAO, FL2)

- **Problema:** o adendo de 2026-12-16 é de antes da foto do jogo (ADR 0015, adendo 2 de D-OVERLAY-PAUSA-QUADROS). Com a foto, a janela do
  overlay já é opaca e nada do que está atrás aparece; o fundo preto só escondia a própria foto. No uso do João em 2026-12-23, 6 de 6
  trocas com o jogo congelado ficaram pretas.
- **Decisão:** com a foto na janela, a troca ajusta a janela à tela nova e **mantém o véu e a foto**. Sem a foto (recusada pelo Windows, ou
  janela misturada pelo WPF), o fundo continua preto, como no adendo de 2026-12-16.
- **Proporção:** numa tela de outro formato a foto aparece inteira, sem esticar, com faixas escuras onde sobrar. Cortar para encher a tela
  pareceria o zoom de D-OVERLAY-FOTO-ZOOM.
- **"Restaurar agora" segue a mesma regra:** o jogo continua congelado e a tela volta à resolução de antes. Até aqui a janela do overlay
  nem se ajustava. Vale o mesmo critério: só quando a resolução da tela mudou de fato.
- **Log:** `the resolution changed with the game frozen: the picture of the game stays`, ou `covering what is behind the overlay` sem a foto.
- **Código:** `OverlaySessionChanges.CoverNewScreen`, `OverlayWindow.xaml.cs` (`CoverBehind`); testes em `OverlayFrozenScreenTests` e
  `OverlayEntranceTests`; no tablet, a conferência `Test-PictureStays` (caso 08).
