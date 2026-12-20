# 0029. Overlay congela antes de aparecer; pausa obrigatória; alvo pela extensão

- Status: aceita
- Data: 2026-12-06 (proposta escrita no PR A6, 2026-12-05; aceita pelo autor)
- Marco: 0.1
- Relacionados: 0015 (overlay), 0016 (fechar jogo), 0017 (tarefa elevada), 0019 (pausar o jogo), 0022 e 0035
  (extensão do Playnite), 0030, pilares P1 e P2

## Contexto

Hoje o overlay pode aparecer antes de o jogo estar pausado, a pausa é opcional e o alvo é escolhido pela janela da
frente, o que falha quando o jogo não está à frente ou começou antes da sessão. O diagnóstico Q0 (uma linha por
abertura do overlay) mede o problema no ciclo C1.

## Decisão (proposta)

- **Pausa obrigatória na sessão**, com lista de exceções por jogo.
- **Congelar antes de mostrar**, com espera de até **300 ms** (pausa direta) ou **1,5 s** (pela tarefa elevada); se
  falhar, o overlay abre **com aviso na tela**.
- **Ordem do alvo:** PID informado pela extensão → árvore de processos → janela da frente.
- **Aceitar jogo anterior à sessão** quando veio do Playnite.
- **Nunca congelar** Windows, Sunshine, o próprio app ou anticheat conhecido.
- **Entrada aceita e jogo retomado só com todos os botões soltos.**

## Alternativas consideradas

- **Manter a pausa opcional:** o jogo continua rodando atrás do overlay e recebe os botões.
- **Mostrar primeiro e congelar depois:** é o comportamento atual; o Q0 mede o quanto falha.
- **Alvo só pela janela da frente:** falha com launcher à frente e jogo de administrador.

## Consequências

- Itens Q1 a Q5 do 0.1 seguem esta proposta depois de aceita; mudança de comportamento atrás de interruptor (PC3).
- O congelamento entra no snapshot (P2) e é desfeito na recuperação.
- Aceita, o ADR 0019 recebe a nota "pausa opcional substituída por 0029".

### 1. Adendo (2026-12-06, Q2c, aceito pelo autor): exceções só no `settings.json` por enquanto

Com `overlay.freezeFirst` ligada, a opção "Pausar o jogo enquanto o overlay está aberto" deixa de valer: o jogo sempre
pausa, menos os da lista `controller.overlay.pauseExceptions` (nomes de processo, sem `.exe`, vazia por padrão).
Desligada, a opção decide como antes e a lista é ignorada. As exceções são editadas no `settings.json` agora, com o
passo no guia (`docs/preview-como-usar.md`); a tela para editá-las entra no E20 (0.3), porque o 0.1 não muda visual.
Descartada a alternativa de reaproveitar a lista de proteção do fechar-jogo (`protectedNames`): ela também bloqueia
fechar o jogo. O campo novo subiu o `schemaVersion` para 2 (migração `AddPauseExceptionsMigration`). As proteções
(Windows, Sunshine, o app, lista do usuário, anticheat) continuam valendo e nunca relaxam.

### 2. Adendo (2026-12-20, D-OVERLAY-PRIMEIRA-ABERTURA, opção A do autor): tecla neutra antes de congelar

Medido no AP4 (`overlay#2007`): no Beast of Reincarnation, 627 dos 737 ms da primeira abertura são o `SendInput` da tecla
neutra, chamado com o jogo já congelado. Explicação provável, não provada: o jogo tem um gancho de teclado e, congelado,
não responde; o Windows espera o limite dele para apertar e para soltar.

Com `overlay.unlockBeforeFreeze` ligada (desligada por padrão), a tecla sai antes da pausa, quando o overlay vai tirar o
foco e o jogo não é de administrador. Se o Windows ainda recusar a frente, valem as tentativas de antes. Custo: a tecla
passa a ser enviada em toda abertura, com o jogo rodando, e um jogo pode trocar os botões do controle por teclas na tela.
