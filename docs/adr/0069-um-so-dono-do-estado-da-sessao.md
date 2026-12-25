# 0069. Um só dono do estado da sessão

- Status: aceita (2026-12-23, pelo autor)
- Data: 2026-12-23
- Pilares: P1 (experiência de transmissão), P2 (estado anterior), P4 (privilégio mínimo), P10 (qualidade comprovada), P13 (custo)
- Plano: REF9 (`docs/plano/plano-2026-12-23.md`, etapa 3); prepara o REF2 e o CE1 ao CE5
- Relacionados: 0002 (sessão em disco), 0016, 0017 e 0019 (fechar e pausar), 0022 e 0035 (extensão do Playnite), 0034 (cortina),
  0063 (sinal do jogo), 0068 (encerrar sessão)

## Contexto

Durante a transmissão, várias partes do app precisam saber a mesma coisa, e cada uma descobre e anota por conta própria:

| Pergunta | Quem responde hoje |
|---|---|
| Que jogo está aberto? | A cortina, pelo aviso da extensão. Áudio, entrada do Playnite, cartão do overlay e "Encerrar sessão", pelo `playnite-game.json`, descartando o arquivo que sobrou de um Playnite já fechado. Pausa, fechar e nomes, pelo mesmo arquivo, **sem** descartar. O combo, pela janela da frente |
| O jogo está saindo? | Três caminhos separados (combo e overlay, "Sair do Jogo", "Encerrar sessão"), cada um com o seu relógio. A cortina vigia a janela do jogo, mas para quando alguém pede para fechar; ninguém guarda a hora em que ela sumiu |
| Que loja está aberta? | A cortina, só enquanto está na tela. À parte, a lista das lojas que o próprio app abriu, para fechar no fim (E24) |
| O que o app pôs na tela? | Cortina, overlay, avisos do canto e aviso do controle, que perguntam um ao outro por atalhos ligados à mão |

**O que isso causou** (teste longo de 2026-12-23):
- **D-CORTINA-SEM-CAPA-RETOMADA:** a retomada zera o jogo da cortina, embora o arquivo do Playnite ainda diga qual é.
- **D-FECHAR-SEM-JANELA:** pediram para fechar às 08:37:22 e o app esqueceu o pedido 15 s depois da primeira espera. Às 08:38:21, a nova
  tentativa começou do zero, respondeu que não havia janela para pedir e não ofereceu forçar.
- **D-LOJA-FECHADA-CORTINA:** a loja some e a cortina não tem onde anotar que foi a pessoa que a fechou.
- **D-ENCERRAR-NAO-TERMINA:** a cortina viu a Battle.net na frente 5 vezes (`launcher#6407`), e o "Encerrar sessão" não tinha como saber.

**As duas leituras do mesmo arquivo discordam na prática.** Em 2026-12-23, no PC do autor, o Playnite estava fechado e o processo do
jogo não existia mais, mas o `playnite-game.json` das 14:51 continuava lá. Quem pergunta "há jogo aberto?" o descartou
(`audio#5006`, 15:26:10); a busca do jogo para pausar e fechar o aceita como pista. Não fez mal porque ela ainda confere o processo.

Dos 34 valores que mudam na `CurtainService`, 15 são fatos da sessão, não da cortina.

## Decisão

### 1. Um registro na memória, com um dono

- `LiveSession` (Domain): registro imutável com o que se sabe agora. `LiveSessionRule` (Domain): regra pura que, de um registro e um
  acontecimento, faz o próximo. `LiveSessionOwner` (Application): o único que troca o registro.
- **Só fatos.** Como cada peça trabalha continua com ela:

| Fato | O que guarda | Sai de |
|---|---|---|
| Sessão | ligada, perfil aplicado, aparelho e perfil | `CurtainService` (4 valores) |
| Jogo | nome, loja de origem, pasta, capa, processo, janela, desde quando; se o Playnite ainda o acompanha; quando pediram para fechar; quando a janela sumiu | `CurtainService` (8), as rodadas de fechar, o cartão do overlay |
| Loja | qual é, a janela, e se está à frente, escondida ou fechada | `CurtainService` (1) |
| Encerramento | em que etapa está e se havia jogo | `CurtainService` (2) |
| Tela do app | cortina, overlay ou aviso | atalhos entre `CurtainHost`, `OverlayHost` e `AppHost` |

- **O que já tem um dono só não muda de lugar:** a sessão em disco (0002), o `paused.json` da pausa (0019), as fases da cortina
  (`CurtainRule`), os menus do overlay e a confirmação de 15 s do fechar (0016).

### 2. A vida de um jogo

```mermaid
%%{init: {"flowchart": {"curve": "stepAfter"}}}%%
flowchart LR
    N[Sem jogo] -->|Playnite: iniciando| A[Abrindo]
    A -->|cancelado| N
    A -->|janela à frente| J[Aberto]
    J -->|pedido ou janela sumiu| S[Saindo]
    S -->|o jogo voltou| J
    S -->|processo acabou ou Playnite: parou| N
    classDef destaque stroke-width:3px
    class S destaque
```

*Legenda:* os quatro momentos de um jogo. Em destaque, "Saindo": hoje nenhuma parte do app o guarda por inteiro, e o CE1 depende dele.

Um "parou" do Playnite com o jogo ainda na frente não conta, como hoje (D-CORTINA-FECHAR-SOZINHA).

### 3. Regras do dono

1. **Memória, nunca disco.** A sessão em disco continua a única verdade para devolver o PC (P2). Se o app cair, o registro se perde e
   nada depende dele para recuperar.
2. **A ordem dos avisos não muda.** Quem já ouve um aviso continua ouvindo; em vez de anotar para si, anota no dono e lê dele, na
   mesma chamada.
3. **O dono não avisa ninguém.** Cada peça lê quando o seu próprio aviso chega. O fechar jogo espera a cortina subir, parado; um dono
   que chamasse outras peças de volta poderia travar as duas.
4. **O dono informa; quem age confere.** Fechar, pausar e forçar continuam conferindo o processo (número e hora de início) e todas as
   proteções na hora de agir (0016, 0017, 0019). Nada no registro autoriza uma ação, e o auxiliar elevado não o recebe (P4).
5. **O arquivo do Playnite responde a duas perguntas, numa leitura só:** "o Playnite está com um jogo aberto?" (a sobra não conta) e
   "que jogo pode ter ficado aberto?" (a sobra é pista). A segunda precisa continuar: no "Sair do Jogo", o Sunshine pode derrubar o
   Playnite antes de o app escolher o jogo (0016, adendo 9).
6. **"Não sei" é diferente de "não".** Quando ninguém está vigiando a janela do jogo, o registro diz "desconhecida", nunca "sumiu".
7. **Rastro:** uma linha no `app.log` a cada mudança (`session#1010`), sem caminhos nem títulos de janela (P11).
8. **Custo (P13):** nenhum relógio nem consulta periódica novos.

### 4. O que pode vir depois

Uma tabela só, na `LiveSessionRule`, dirá o que a pessoa pode fazer em cada momento; overlay, cortina e combo leem dela. **O código entra
com o CE1**, o primeiro a usar. O Refino não muda nada do que está em "Hoje".

**Nota (2026-12-24, CE1c):** o CE1 só precisou de uma linha, "Jogo saindo", e ela já mora no registro: `LiveCloseRequest.Question` diz o que se
pergunta e até quando, e só a cortina lê. A tabela em código fica para o primeiro item em que duas partes leiam a mesma linha.

| Momento | Hoje | Quem muda |
|---|---|---|
| Conectando, ou jogo abrindo | Esperar até 60 s. Se uma loja pedir atenção: A mostra a loja, B espera | CE2, atrás do interruptor: aos 15 s, B volta ao Playnite ou, ao conectar, mostra a tela (ADR 0034, adendo CE2) |
| Jogo aberto | Pelo overlay: voltar ao Playnite, fechar o jogo, encerrar a sessão. Pelo combo: fechar o jogo | — |
| Jogo saindo | Esperar. Forçar, só repetindo o pedido em até 15 s (ou direto, com "encerrar sem confirmar" ligado) | CE1, feito, atrás do interruptor: a cortina pergunta (ADR 0016, adendo 14) |
| Playnite, sem jogo | Pelo overlay: encerrar a sessão | — |
| Encerrando a sessão | Esperar | CE3, em partes, atrás do interruptor: o app fecha o que segura a transmissão; o que só a pessoa decide vira pergunta, e a etapa dura até a transmissão acabar (ADR 0068, adendo CE3) |
| Modo desktop | Fato próprio, apagado no começo e no fim da transmissão e quando um jogo começa a abrir | CE5 (ADR 0070) |

O CE4 não precisa de fato novo: o início da transmissão já está em disco.

### 5. Fatias, uma por PR

| Fatia | O que entra |
|---|---|
| REF9a | O registro, a regra e o dono, com testes. A cortina passa a anotar e a ler dele a sessão e o jogo contado pelo Playnite |
| REF9b | Processo e janela do jogo, a hora do pedido de fechar, a hora em que a janela sumiu e as etapas de encerrar. `ProcessIdentity` e `EndSessionStage` passam para o Domain, iguais |
| REF9c | Uma leitura só do `playnite-game.json` no app, no lugar das 8 de hoje, com as duas respostas da regra 5. O porteiro é outro programa e fica fora |
| REF9d | A loja e a tela do app; saem os atalhos entre as janelas |

- **Nenhuma fatia muda comportamento:** os testes do REF1 e do REF8 passam sem mudar nenhuma expectativa. Se uma precisar mudar, a
  fatia para e o assunto vai ao autor. Por isso não há interruptor; para voltar atrás, desfaz-se o PR da fatia.
- **Até os defeitos ficam iguais.** A capa depois da retomada, por exemplo, só volta no CE2, mudando a regra num lugar só.
- **Prova:** linha de base no tablet antes da REF9a; no fim do Refino, o mesmo teste completo, com tempos não piores que 10%.

## Alternativas consideradas

- **Corrigir cada defeito onde ele está:** mais rápido agora. O CE1 precisaria levar à mão, da cortina para os três caminhos de fechar, a
  hora em que a janela sumiu, e o CE2 e o CE3 criariam outros atalhos assim. É como os defeitos de hoje nasceram.
- **Um serviço único que controla cortina, fechar, pausar e encerrar:** também acaba com as versões diferentes, mas troca de uma vez a
  parte mais delicada do app, sem como provar aos poucos.
- **Só trocar avisos entre os serviços:** cada um continuaria com a própria versão.
- **Gravar o registro em disco:** criaria uma segunda verdade ao lado da sessão (0002), com o risco de as duas discordarem depois de
  uma queda.

## Consequências

- **Melhora:** cada regra do CE1 ao CE5 muda num lugar e vale para overlay, cortina e combo. A `CurtainService` cai de 34 para 19
  valores que mudam. O diagnóstico ganha uma linha do tempo do que o app achava que estava acontecendo.
- **Custa:** quatro PRs antes da primeira correção visível, e uma peça a mais para conhecer.
- **Risco: ordem dos avisos** entre linhas de execução. É o que os testes com peças falsas menos provam; por isso a regra 2 e a
  prova no tablet.
- **Achados para o CE1**, que conta 45 s a partir do pedido ou da janela que sumiu:
  - a janela do jogo só é vigiada depois que a cortina sai com ele na frente, nunca depois de um pedido de fechar nem com a cortina
    desligada no perfil. O CE1 precisa vigiá-la também nesses casos;
  - "ter janela" tem dois significados no código: qualquer janela que esteja na frente, ou só uma janela principal visível. No jogo
    preso, às 08:38:07 a cortina ainda via uma janela dele na frente, e às 08:38:21 quem fecha disse que não havia. O log não diz se a
    das 08:38:07 era visível. O CE1 escolhe um significado só, antes da regra. **Escolhido (2026-12-24):** janela que a pessoa pode
    ver, minimizada ou não (ADR 0016, adendo 14).
