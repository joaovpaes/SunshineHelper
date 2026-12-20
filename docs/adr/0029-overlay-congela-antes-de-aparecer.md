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

Com `overlay.unlockBeforeFreeze` ligada (ligada por padrão desde 2026-12-20, decisão do autor, opção A), a tecla sai antes da pausa, quando o overlay vai tirar o
foco e o jogo não é de administrador. Se o Windows ainda recusar a frente, valem as tentativas de antes. Custo: a tecla
passa a ser enviada em toda abertura, com o jogo rodando, e um jogo pode trocar os botões do controle por teclas na tela.

### 3. Adendo (2026-12-20, D-OVERLAY-PRIMEIRA-ABERTURA, opção A do autor): janela preparada no começo da transmissão

Na primeira abertura depois de abrir o app, mostrar a janela custa 55 a 87 ms; nas seguintes, 25 a 35 ms (AP4). Medido no
PC com um programa separado, publicado como o app (criar + mostrar + desenhar, 4 rodadas por variante):

| Preparo | 1ª abertura | Memória no fim, com 3 aberturas |
|---|---|---|
| nenhum | 188 a 198 ms (seguintes: ~58) | 229 a 250 MB |
| montar sem mostrar | 79 a 82 ms | 215 a 242 MB |
| mostrar com opacidade zero | 75 a 77 ms | 207 a 238 MB |
| mostrar fora da tela | 61 a 68 ms | 218 a 249 MB |

Com `overlay.warmUpWindow` ligada (ligada por padrão desde 2026-12-20, decisão do autor, opção A), na primeira transmissão desde que o app abriu a janela é mostrada
uma vez fora de todos os monitores, sem foco, e fechada após 100 ms (`overlay#2008`). Custo: ~200 ms da linha da interface
nesse momento, e a memória da janela passa a ser gasta também quando o overlay não é aberto na transmissão. O autor
decidiu rever a memória à parte (ADR 0043). A 1ª pausa do jogo (~27 ms a mais) fica fora.

**Medido no AP4 (2026-12-20, jogo JR1, 4 rodadas com o app recém-aberto, alternando a opção):**

| Opção | 1ª abertura (`open-ms`) | Mostrar (`show-ms`) | Aberturas seguintes | Memória na transmissão, antes de abrir | Depois de 3 aberturas |
|---|---|---|---|---|---|
| desligada | 211 e 193 ms | 89 e 69 ms | 103 a 114 ms | 196 e 198 MB | 281 e 279 MB |
| ligada | 163 e 165 ms | 56 e 57 ms | 100 a 106 ms | 248 e 248 MB | 281 e 279 MB |

O ganho no aparelho é de ~38 ms na 1ª abertura, menor que o do programa separado, e ela continua acima da meta de 150 ms: a
pausa (~87 ms) é a maior parte. O preparo levou 69 e 71 ms. A cortina não mostrou parada maior com a opção ligada. Sem
explicação: nas duas rodadas ligadas o programa que fotografava a tela leu ~30% menos quadros depois do preparo.

**Depois da busca do jogo numa só varredura (#514; AP4, 2026-12-20, JR1, 4 rodadas):** 1ª abertura de ~149 ms com a opção
desligada e ~133 ms com ela ligada, dentro da meta de 150 ms.

### 4. Adendo (2026-12-20, PV2 PR 2, D-OVERLAY-PRIMEIRA-ABERTURA): achar o jogo enquanto o combo é segurado

Depois dos adendos 2 e 3, achar o jogo pela pasta de instalação ainda custa ~45 a 57 ms de cada abertura (16 ms quando a
extensão informa o processo), e o combo é segurado por ~1,5 s antes de abrir. Com `overlay.prepareWhileHeld` (desligada
na primeira preview), quando o combo do overlay começa a ser segurado o app procura o jogo fora da linha do controle e
guarda a resposta. Ao abrir, ele só a usa se: tem no máximo 5 s; o registro do Playnite é o mesmo; o programa ainda existe
com o mesmo número **e** a mesma hora de início; e tem janela (ou roda como administrador). Qualquer diferença faz a busca
de antes. Recusas (ambíguo, protegido) não são guardadas: são decididas de novo ao abrir. Soltar o combo antes da hora
descarta a resposta. A resposta vale uma abertura só, e só a abertura do overlay a usa (a cortina e o "Fechar jogo"
continuam buscando). O log diz `found while the combo was held`.
- **Recusado:** guardar a resposta durante a sessão inteira (o jogo pode trocar de processo; a conferência por número
  e hora de início fica barata só com uma resposta recente).
- **Medido no AP4** (2026-12-20, JR1, uma rodada por modo, mesma versão, 0 falhas): o jogo foi achado ao segurar o
  combo em todas as aberturas.

| Opção | Pausa (`freeze-ms`): 1ª e seguintes | Abertura (`open-ms`): 3 primeiras |
|---|---|---|
| desligada | 57 e 33 a 38 ms | 168, 94 e 90 ms |
| ligada | 37 e 16 a 18 ms | 139, 56 e 51 ms |
