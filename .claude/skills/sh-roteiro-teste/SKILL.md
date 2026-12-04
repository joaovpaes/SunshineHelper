---
name: sh-roteiro-teste
description: Como escrever roteiros de teste no PC do SunshineHelper, o checklist de regressão de 15 minutos e a matriz de compatibilidade. Use quando um PR muda comportamento que o CI não prova (Windows de verdade, tela, HDR, RTSS, processos, janelas, controle, UI), ou ao registrar o resultado de um teste.
---

# Roteiro de teste · SunshineHelper

O CI confirma que compila e que as regras passam nos testes; só o PC do autor confirma que funciona. Item pendente
significa que o PR ainda não está validado de ponta a ponta.

## Onde fica
- **Até o PR A4:** seção nova em `docs/testes-manuais.md` ("PR X do ADR NNNN — assunto").
- **Do A4 em diante:** um arquivo `docs/testes/<id>.md` por roteiro, listado em `docs/testes/INDICE.md` (roteiro, ID ou
  PR, versão, situação: testado no PC / pendente / a confirmar).

## Como escrever `docs/testes/<id>.md`
- Curto: **até 5 passos** no formato **Dado / Quando / Então**. Roteiro longo vira vários curtos.
- Sempre que possível, a **linha de log esperada** no `app.log`, copiada do código.
- "Antes:" com o que preparar (atualizar o auxiliar, ligar um interruptor, versão da extensão).
- Dizer onde clicar e o que se vê quando deu certo, em português simples. Nunca pedir print nem comando de git.
- Um passo para o caso que não pode mudar ("com um jogo comum, nada muda").
- Jogos **só por ID e categoria** (JR1 a JR4) e aparelhos por AP1 a AP6 (`docs/regras/escopo-e-aparelhos.md`). Nunca o
  nome dos jogos.
- Sem IP, MAC, `rikey`, `uniqueid` nem usuário do Windows nos trechos de log.
- **Se toca UI:** um passo de conferência visual nos **dois temas, claro e escuro** (checklist da skill `sunrise-ds`).

## Checklist de regressão de 15 minutos
- Uma lista numerada, na ordem de execução, que cabe em 15 minutos; cada item cita o ID ou o PR de origem.
- Começa pelo que impede jogar: abrir, transmitir, perfil aplicado, overlay, encerrar e o PC voltar como estava.
- Termina com "nada do que já funcionava quebrou", dizendo o que conferir.
- Mais de 3 passos para o usuário: vai num arquivo ou issue; o cartão pede `testei: N ok, M falhas`.

## Matriz de compatibilidade
- Por jogo (ID) e por aparelho. Colunas: jogo · privilégio · pausa · foco · som · versão · data
  (`docs/testes/matriz-compatibilidade.md`, a partir do A4; aparelhos em `docs/matriz-dispositivos.md`, a partir do A5).
- Preencher **só com o que foi testado e registrado**; o resto é "a confirmar" ou "não testado nesta versão".

## Registrar o resultado
- Marcar a caixa, com data e versão testada; anotar a linha do log que prova.
- Falha: registrar o que aconteceu e a gravidade (`bloqueante`, `importante`, `menor`; skill `sh-notas-release`).
- Atualizar "pendências de teste" no `docs/ESTADO.md` e avisar o usuário.
