# Uso do dia a dia: o que observar

Esta página não é roteiro: não tem passo a passo. É o que **só dá para perceber usando** (olho, ouvido, mão no
controle), e por isso não vira teste automatizado (`docs/regras/testes-automatizados.md`, épico E48). Use o PC e os
aparelhos normalmente (AP1, AP3, AP4) e, quando algo abaixo sair errado, **registre na hora**:

- **Marcar problema** (bandeja ou overlay), quando estiver ligado (`diagnostics.markProblem`, T3); senão,
- **Gerar pacote de diagnóstico** (tela Log), com uma frase do que viu e o aparelho (AP1…AP6).

Jogos só por categoria (JR1 a JR4; `docs/regras/escopo-e-aparelhos.md`).

| O que observar | Deu errado se… | Vem de |
|---|---|---|
| **Imagem e HDR** | a cor fica lavada ou escura demais na transmissão; o HDR do PC não volta ao que era depois de encerrar ou depois de reiniciar; a resolução fica errada quando HDR e resolução mudam juntos | PR 5b, F-2, F-3 |
| **Fluidez (RTSS)** | o jogo engasga ou passa do limite de FPS do perfil; o limite continua depois de encerrar | PR 6, PF7 |
| **Controle físico** | um botão, um botão traseiro ou a vibração não funciona; o combo demora ou não pega | S4 |
| **Combo dentro do jogo** | o combo também faz algo no jogo ou no Playnite (por exemplo LT + RT); não pega num jogo de tela cheia exclusiva | PR I3 do ADR 0019, JR1 a JR4 |
| **Som** | a música do Playnite toca por cima do jogo, ou não volta depois do jogo; o som some depois do overlay | Q4, D-MUSICA-TELA |
| **Latência** | a resposta ao controle fica perceptivelmente pior com o app ligado do que sem ele | BT-A, BT-B, PF7 |
| **Foco do overlay** | com o overlay aberto, os botões ainda mexem no jogo; depois de fechar, o jogo não responde ao controle | foco-overlay, E48d |
| **Aparência do overlay** | o overlay aparece cortado, fora do lugar, piscando, ou com texto ilegível sobre o jogo | ADR 0015, sunrise-ds |
| **Cortina que pergunta** (jogo ou loja que demora) | a pergunta aparece com o jogo abrindo ou fechando normalmente; o texto não diz o que está preso; A ou B não respondem | CE1, CE2, CE3 |
| **Modo desktop** (aba Problema) | no Xbox, View + Menu e "Enter Mouse Mode" não deixam clicar no cartão; o cartão cobre o que você precisa ver; ao voltar, a barra do Windows ou o mouse continuam na tela | CE5, ADR 0070 |
| **Jogo de administrador** | o jogo aberto como administrador não fecha pelo combo, ou o Playnite não volta depois; o overlay não vem à frente dele, ou a tela Janelas não traz a janela escolhida | PR D2c e P2 do ADR 0017, TA3b, E48g |
| **Playnite reaberto pelo porteiro** | com a chave ligada, o Playnite não volta em tela cheia no tablet, perde biblioteca ou configurações, ou o `app.log` diz `did not close within 15 s` | F-7, TA4b |
| **Extensão do Playnite** | depois de abrir um jogo pelo Playnite, o app não sabe o nome do jogo (o pacote ou o `app.log` não citam o jogo) | adr0022-pr-l2-botao-1, E48d |
| **Pacote de diagnóstico** | monitor, taxa, HDR, placa de vídeo ou controle no pacote diferem do que o Windows mostra (Configurações › Sistema › Tela); a pausa de um jogo de administrador não aparece na linha do tempo | T9b, T9d, TA4b |
| **Volta ao estado anterior** | depois de encerrar, algo do PC ficou diferente (tela, HDR, FPS, som, jogo congelado) | P2 |

Uma linha por problema basta. O Claude transforma o relato em correção (`fechar_pr.py problema`) e, quando der, num teste
que impede o problema de voltar.
