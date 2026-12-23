# Prova da cortina: abrir e fechar sem o Windows aparecer

- ID ou PR: E23 (critério de saída do 0.2, ADR 0034)
- Versão: v0.2.0-preview.8 com as correções #579 e #580
- Situação: automatizado
- Destino: `tools/tablet_e2e.ps1 -Only cortina -Rounds 10`
- Voltas feitas (contadas no `app.log`, não pelas marcas): 2026-12-22, `main` c265885, JR1 2 e JR2 3, no AP3 e no AP2, 0 falhas; pelo teste do tablet (AP4), `main` 6c6d5db, JR1 a JR4 10 cada, 0 falhas
- Voltas: JR1, JR2, JR3, JR4 x 10 (passos 1 a 4)
- O que pode falhar: a barra de tarefas | a área de trabalho | a janela da loja | outra janela | a cortina não saiu | o jogo não respondeu ao controle | o PC não voltou ao que era | o mouse apareceu | o mouse não voltou no aviso do launcher | outra coisa

O João voltou ao teste automático em 2026-12-22. Este roteiro fica para conferir à mão, se ele quiser.

**Antes:** app com as correções do mouse e extensão 1.6.0 do Playnite. O tablet mostra este roteiro, então a transmissão é pelo
**celular (AP2)**, com o controle ligado nele. Cada volta leva uns 2 minutos; dá para fazer um jogo por dia.

**É falha:** aparecer, mesmo que por um instante, a área de trabalho, a barra de tarefas, uma janela do Windows ou a da loja.

**Se o launcher pedir atenção:** aperte A. O mouse volta para você escolher na janela dele e some quando o jogo aparecer.

**Não é falha:** a cortina, a tela preta, o Playnite, o jogo e a loja que você mesmo mandou mostrar com o A.

1. [ ] **Dado** o Moonlight na lista de apps, **quando** abrir o **Playnite**, **então** a cortina "Preparando" cobre tudo até o
   Playnite aparecer. No log: `curtain#6301: shown (Connect)`.
2. [ ] **Dado** o Playnite na tela, **quando** abrir o jogo da vez pelo controle, **então** a cortina "Iniciando" cobre tudo até o
   jogo aparecer, e o jogo responde ao controle. No log: `shown (Launch)`.
3. [ ] **Dado** o jogo no menu dele, **quando** fechar, **então** a cortina "Fechando" cobre tudo até o Playnite aparecer. Volta
   **ímpar**: segure L3 + R3, escolha **Fechar o jogo** e confirme. Volta **par**: segure **View + Y** por 5 segundos. No log:
   `shown (Close)`.
4. [ ] **Dado** o Playnite na tela, **quando** voltar à lista do Moonlight, segurar o Playnite e tocar em **Sair do Jogo**,
   **então** a transmissão acaba e o PC volta ao que era. No log: `session summary` com `reverted=ok`.
5. [x] **Com o JR1. Dado** o jogo aberto, **quando** voltar à lista do Moonlight, abrir o Playnite de novo e fechar o jogo,
   **então** o mouse e a barra de tarefas não aparecem, e a cortina "Fechando" fica até o Playnite aparecer. No log:
   `resumed True`, `cursor: hidden for the session` e `backdrop: shown for the session` (D-RETOMADA-SEM-FUNDO,
   D-CORTINA-FECHAR-APOS-RETOMADA). _2026-12-22, `main` c265885, AP2, com o JR2: ok._

**Três falhas seguidas no mesmo jogo:** pare esse jogo e passe ao próximo.
