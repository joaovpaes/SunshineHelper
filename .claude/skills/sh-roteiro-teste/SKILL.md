---
name: sh-roteiro-teste
description: Quando um teste vai ao João e como escrever o roteiro no PC do SunshineHelper, as situações do índice (a automatizar, dia a dia, arquivado), o checklist de regressão de 15 minutos e a matriz de compatibilidade. Use quando um PR muda comportamento que a CI ainda não prova, ao reclassificar um roteiro ou ao registrar o resultado de um teste.
---

# Roteiro de teste · SunshineHelper

A CI roda num Windows de verdade (`windows-2025`, como administrador): processos, janelas, congelar, tarefa elevada,
arquivos e telas (FlaUI) se provam lá. Roteiro para o João é a **exceção** (`docs/regras/testes-automatizados.md`).

## Antes de escrever um roteiro: ele precisa existir?
1. Faça o estudo de automação do PR (regra acima). Se dá para provar na CI, vira teste; **não** escreva roteiro.
2. Só o olho, o ouvido ou a mão percebem (HDR na tela, som, fluidez, controle físico, combo dentro do jogo, aparência
   sobre o jogo)? Não escreva passo a passo: acrescente uma linha em `docs/testes/uso-do-dia-a-dia.md`.
3. Sobra roteiro só para o que precisa de um aparelho ou do PC do João **e** de um resultado que a máquina confere
   (linha do `app.log`), no AP4, com o mínimo de passos.

## Onde fica e situações
Um arquivo `docs/testes/<id>.md` por roteiro, listado em `docs/testes/INDICE.md` (gerado por
`python tools/gerar_indices.py`). Cabeçalho: `- ID ou PR:`, `- Versão:`, `- Situação:` e, quando couber, `- Destino:`.

| Situação | Significa | Destino |
|---|---|---|
| pendente / a confirmar | o João ainda testa no PC ou no aparelho | — |
| testado no PC | provado e registrado | — |
| a automatizar | vira teste na CI no PR indicado; o João **não** roda | obrigatório (E48d…E48g, S-ADB) |
| automatizado | o teste existe e substituiu o roteiro | obrigatório (PR ou teste) |
| melhoria contínua | fora do 0.1 (corte da E48c); ganha teste quando a área for mexida; o João **não** roda | opcional |
| dia a dia | só se percebe usando; está em `uso-do-dia-a-dia.md` | item da lista |
| arquivado | já provado ou superado | o motivo |

Ao fechar um PR do E48, os roteiros com aquele Destino passam a `automatizado` (cite o teste no Destino).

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

## Mostrar o roteiro no tablet (sempre; decisão do João, 2026-12-22)
O João pediu um roteiro manual, ou você vai pedir um teste manual a ele: além de escrever o arquivo, **mostre-o no tablet**, sem
esperar que ele peça.
1. Rode `python tools/roteiro_tablet.py <id>` **em segundo plano** (sem limite curto de tempo). O tablet fica em tela cheia
   até o João tocar em **Terminar**; aí o comando acaba e imprime o resultado, que é a resposta dele.
2. O tablet fica com o roteiro, então a transmissão é por outro aparelho (o celular, AP2): diga isso em "Antes:".
3. Uma volta repetida vai no cabeçalho: `- Voltas: JR1, JR2 x 10 (passos 1 a 4)`. As falhas possíveis, em
   `- O que pode falhar: a barra | outra janela`. A linha de log fica no fim do passo, depois de "No log:" (não vai à tela).
4. Tablet fora do cabo: o comando avisa; peça o cabo ao João num cartão e rode de novo. Rodar de novo continua de onde parou
   (`--zerar` recomeça; `--resultado` só lê).
5. Com o resultado, confira o `app.log` nos horários de `%LOCALAPPDATA%\SunshineHelper\roteiros\<id>.json` e registre só o
   que o log mostra. Com o aviso `ATENÇÃO`, as marcas foram toques para avançar: conte as voltas no log.

## Checklist de regressão de 15 minutos
- Fica em `docs/testes/regressao-15min.md` (fora do índice e do limite de 5 passos). Uma lista numerada, na ordem de execução, que cabe em 15 minutos; cada item cita o ID ou o PR de origem.
- Começa pelo que impede jogar: abrir, transmitir, perfil aplicado, overlay, encerrar e o PC voltar como estava.
- Termina com "nada do que já funcionava quebrou", dizendo o que conferir.
- Mais de 3 passos para o usuário: vai num arquivo ou issue; o cartão pede `testei: N ok, M falhas`.

## Matriz de compatibilidade
- Por aparelho e jogo (IDs), em `docs/testes/matriz-compatibilidade.md`, **gerada** por `tools/gerar_matriz.py` (Q7a): não
  editar à mão. No PC do João: `gerar_matriz.py colher` mede pausa e frente no log; `gerar_matriz.py anotar` registra o
  que ele disse (som e pior problema). Aparelhos em `docs/matriz-dispositivos.md`.
- Preencher **só com o que foi testado e registrado**; o resto é "a confirmar" ou "não testado nesta versão".

## Registrar o resultado
- Marcar a caixa, com data e versão testada; anotar a linha do log que prova.
- Falha: registrar o que aconteceu e a gravidade (`bloqueante`, `importante`, `menor`; skill `sh-notas-release`).
- Atualizar "pendências de teste" no `docs/ESTADO.md` e avisar o usuário.

**Teste da transmissão no AP4 (E47):** com o tablet no cabo, `powershell -File tools/tablet_adb.ps1 run` (PASS ou FAIL
por etapa; o `cleanup` já vem junto). Rode antes de cada preview.
