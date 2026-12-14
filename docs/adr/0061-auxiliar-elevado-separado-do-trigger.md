# 0061. Auxiliar elevado separado do Trigger: o antivírus não pode derrubar a transmissão

- Status: aceita (2026-12-05, pelo autor: opção A)
- Data: 2026-12-05
- Substitui: ADR 0017, seção 1 ("Nenhum programa novo"); o resto do 0017 segue valendo
- Pilares: P3 (nunca segurar a transmissão), P4 (privilégio mínimo), P2 (PC volta ao estado anterior), P5

## Contexto

Na `preview.22` (D-DEFENDER-TRIGGER, `docs/progresso/problemas.log`), o Microsoft Defender acusou o
`SunshineHelper.Trigger.exe` como `Behavior:Win32/Persistence.A!ml` e o pôs em quarentena. O Sunshine não conseguiu
executá-lo (`Failed to launch process: 225`) e **a transmissão não abriu**.

Evidência (Defender Operational, 2026-12-05):
- 20:20:59: o autor clica em **Permitir** (fechar jogos de administrador). O modo `install` grava a cópia do Trigger em
  `Program Files\SunshineHelper` e cria a tarefa agendada oculta, com privilégio máximo (ADR 0017, seção 5).
- 20:21:02: o Defender busca inteligência na nuvem (evento 2010).
- 20:22:05: o Defender bloqueia o Trigger da pasta do app quando o Sunshine o executa.
- 20:30: o Defender acusa uma cópia recém-baixada só por ela ser lida (detecção `FastPath`): o veredito passou a valer
  para o **arquivo**, em qualquer pasta.
- 21:02: a detecção junta num item só a cópia elevada, o arquivo da tarefa e as chaves da tarefa no registro.

O padrão que o modelo de comportamento acusa é a **persistência**: um programa novo, sem assinatura, que se copia para
uma pasta protegida e cria uma tarefa oculta com privilégio máximo. Isso é o recurso opcional de fechar jogos de
administrador. Mas, como o ADR 0017 pôs esse recurso **dentro do mesmo arquivo** que o Sunshine executa para abrir
cada transmissão, a quarentena do recurso opcional derrubou o recurso principal. Na `preview.21` não houve detecção,
mas cada versão gera um arquivo novo, sem reputação, e o risco se repete a cada versão.

Falso positivo enviado à Microsoft (WDSI `3845da77-a1b2-46e1-ad71-bb8935fdbd4c`, "In progress" em 2026-12-05).

## Decisão

### 1. Dois programas, cada um com um papel
- `SunshineHelper.Trigger.exe`: só `start` e `end`, chamado pelo Sunshine. Não cria tarefa, não se copia, nunca roda
  elevado. Verbo desconhecido (inclusive `elevated-close`, `install`, `uninstall`) sai 0 sem fazer nada (P3).
- `SunshineHelper.Elevated.exe` (nome do contrato em `ElevatedCloseContract.ExecutableName`): projeto novo NativeAOT
  com os modos `elevated-close`, `install` e `uninstall` e **todas** as regras e conferências do ADR 0017 (seções 2 a 7),
  sem mudança de comportamento. O código sai de `Tr/ElevatedClose/` para o projeto novo; os testes acompanham.
- A cópia protegida e a tarefa passam a apontar para `Program Files\SunshineHelper\SunshineHelper.Elevated.exe`.

Se o Defender implicar com o auxiliar elevado, só o fechamento de jogos de administrador para de funcionar. A
transmissão continua.

### 2. Migração de quem já instalou (P2, P4)
- O app lê a ação da tarefa existente. Se ela aponta para o `SunshineHelper.Trigger.exe` antigo, o recurso aparece como
  "precisa reinstalar" na tela **Geral**: um clique em **Permitir**, um UAC (P4).
- O `install` novo apaga a cópia antiga do Trigger na pasta protegida, se houver, com as mesmas conferências de link e
  dono da seção 5 do 0017. O `uninstall` remove as duas.
- Nada é feito sem o clique do usuário. Até lá, o fechamento de jogos de administrador avisa e não age (como hoje,
  quando a tarefa falta).

### 3. Avisar quando o antivírus remove um arquivo
- Ao abrir e antes de cada sessão, o app confere se o Trigger que o `sunshine.conf` aponta existe. Se faltar, mostra um
  aviso: "o Trigger sumiu; o antivírus pode tê-lo posto em quarentena". Aviso igual para o auxiliar elevado e a tarefa
  instalados que somem.
- O app só detecta e avisa (P8): não restaura da quarentena, não cria exclusão no antivírus, não reinstala sozinho.

### 4. O que não fazemos (sem burlar o antivírus)
- Nada de ofuscar, compactar, mudar nome ou forma do arquivo para escapar da detecção, nem de pedir exclusão ao
  Defender.
- A tarefa continua como o 0017 define. Mudar `Hidden`, nome ou outro atributo **só para escapar** da detecção fica
  proibido. Mudança por transparência real exige ADR próprio.
- A saída de longo prazo é a reputação: assinatura gratuita (ADR 0047, SS0 a SS3) e envio ao WDSI a cada detecção.

### 5. Interruptor de recurso
Exceção à regra do interruptor (CLAUDE.md, "Código"): a separação é de empacotamento, e o caminho antigo é justamente o
defeito. Um interruptor deixaria os dois papéis no mesmo arquivo. O comportamento de cada modo não muda.

## Dividido em PRs
- **D-1 (este):** diagnóstico e este ADR. Só documentação.
- **F-6a:** projeto `SunshineHelper.Elevated` (código e testes movidos do Trigger), Trigger só com `start` e `end`,
  contrato com o nome novo, CI e publicação da versão com os dois programas, teste do CI das variáveis de DLL apontado
  para o programa novo. Passa das ~400 linhas por ser movimento de arquivos; o PR mostra o que é movido e o que é novo.
- **F-6b:** migração da tarefa antiga (seção 2) e aviso de auxiliar elevado ou tarefa removidos (seção 3, 2º item),
  com testes.
  O aviso aparece na tela **Geral** quando só um dos dois (cópia ou tarefa) existe. Limite: se os dois somem juntos,
  o app vê "não permitido", porque não guarda que a permissão já foi dada. No `install`, se a cópia antiga estiver ocupada, ela fica e a tarefa
  é trocada assim mesmo (nada mais aponta para ela).
- **F-6c:** aviso de Trigger removido (seção 3, 1º item: ler o `sunshine.conf`). Separado do F-6b em 2026-12-05 pelo
  autor, para caber no limite de ~400 linhas; a `preview.23` sai depois do F-6c.
- F-6a e F-6b mexem em código elevado: plano com Opus, implementação com Sonnet, **revisão de segurança por agente
  separado** antes de mesclar (skill `sh-revisao-elevado`). Teste no PC: transmissão com o Trigger novo; Permitir;
  fechar um jogo de administrador; migração a partir da `preview.21`.

## Adendo (2026-12-05, aceito pelo autor ao mesclar o F-6c): onde e quando conferir o Trigger

- **Onde:** não só no `sunshine.conf`. No PC do autor, e no caminho que o guia ensina, o comando está no `apps.json`
  (Command Preparations do aplicativo). O app lê os comandos globais do `sunshine.conf` e os de cada aplicativo do
  `apps.json`, na pasta do `sunshine.log` informado. Só vale caminho completo com letra de unidade; nome solto,
  caminho relativo ou de rede não é conferido, para não dar alarme falso.
- **Quando:** ao abrir e a cada 30 s. Com o Trigger ausente o Sunshine nem abre a transmissão, então não existe um
  sinal de "vai começar uma sessão" para o app usar; a conferência periódica deixa o aviso pronto antes dela.
- **Aviso:** uma notificação da bandeja por sumiço e um texto no **Painel** enquanto durar. O app só pergunta ao
  Windows se o arquivo existe (nunca o abre) e não grava o caminho no log (P11).
- **Sem interruptor:** só detecta e avisa, e a `preview.23` precisa dele ligado.
- **Limite:** sem o caminho do `sunshine.log` na tela **Geral**, não há o que conferir.

## Alternativas consideradas
- **B: só aviso e assinatura.** Menor, mas o recurso opcional continuaria podendo derrubar a transmissão a cada versão
  nova sem reputação. Rejeitada pelo autor.
- **Mudar a tarefa (visível, sem privilégio máximo) para não parecer persistência:** sem prova de que resolve, e seria
  ajustar o produto para escapar do antivírus. Rejeitada (seção 4).
- **Retirar o recurso de fechar jogos de administrador:** volta ao limite do ADR 0016, contra o pedido do autor.
  Rejeitada.
- **Esperar só o WDSI:** resolve este arquivo, não o próximo. Insuficiente.

## Consequências
- O pacote passa a ter três executáveis (app, Trigger, auxiliar elevado). README, `LEIA-ME` e as notas da versão dizem
  para que serve cada um.
- Quem usa o recurso de administrador precisa clicar em **Permitir** de novo depois de atualizar (um UAC).
- O Trigger fica menor e sem código de elevação: menos superfície no programa que o Sunshine executa (P4).
- Continua possível o Defender acusar o auxiliar elevado; o efeito fica restrito ao recurso opcional e o app avisa.

## Adendo (2026-12-14): auxiliar sem janela de console (D-OVERLAY-ABRIR-ADMIN)
- **Problema provado:** como programa de console, o auxiliar abria uma janela de console que tomava a frente da tela por ~35 ms em cada execução da tarefa. Quando essa execução congelava o jogo, o jogo não conseguia retomar a frente, ela ficava vazia até o jogo voltar, e o overlay não conseguia o foco (AP4, `problemas.log`).
- **Decisão:** o auxiliar é publicado como `WinExe` (subsistema Windows, sem console). As operações, os argumentos, as conferências, a tarefa e a instalação continuam iguais; o resultado continua só no código de saída. Quem roda o auxiliar direto no PowerShell precisa esperar por ele (`| Out-Null`), como já fazem a CI e o app (`WaitForExitAsync`).
- **Consequência:** depois de atualizar, a tarefa precisa ser permitida de novo (um UAC), como em toda troca do auxiliar.
