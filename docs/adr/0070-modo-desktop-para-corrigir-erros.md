# 0070. Modo desktop, só para corrigir erros

- Status: aceita (2026-12-25, pelo autor: opção A)
- Data: 2026-12-25
- Pilares: P2 (estado anterior), P4 (privilégio mínimo), P5 (orquestrador), P12 (interface), P13 (custo)
- Plano: CE5 (`docs/plano/plano-2026-12-23.md`, etapa 5)
- Relacionados: 0017 (administrador), 0019 (pausa), 0021 (aba Janelas), 0034 (cortina, barra e fundo), 0062 (porteiro), 0066 (mouse),
  0069 (estado da sessão)

## Contexto

Quando algo trava fora do jogo (uma loja com erro, uma janela do Windows), a pessoa só resolvia no PC: na transmissão, a barra, o mouse e a área de
trabalho ficam escondidos, e o Playnite cobre a tela. Decisão do autor de 2026-12-23: um modo desktop, só para corrigir erros, com o Playnite minimizado
e um aviso de que não é para jogar por ali.

**O que se conferiu antes (2026-12-25):**
- **Mouse pelo controle:** existe no Moonlight do Xbox (View + Menu, "Enter Mouse Mode"), do Android e do PC (segurar Menu por 0,75 s). Lido no código dos três.
- **Nos três, com o modo mouse ligado, o controle deixa de chegar ao PC.** O atalho do overlay não funciona nessa hora: a volta precisa de um botão que
  aceite o clique.
- **Jogo congelado não sai da frente:** ignora minimizar, ir para trás e "mostrar a área de trabalho". Descongelar, minimizar e congelar de novo
  funcionou, em 15 ms.
- **Jogo de administrador:** o Windows recusa que o app o minimize (erro 5).
- O Gerenciador de Tarefas sobe como administrador sozinho (`autoElevate`, no manifesto dele).

## Decisão

1. **Entrar:** linha "Modo desktop" na aba **Problema** do overlay, com pergunta antes, que também ensina a ligar o mouse. Só aparece quando o
   porteiro está rodando (transmissão do Playnite); fora dela nada está escondido.
2. **Enquanto durar:** voltam a barra do Windows e o mouse, sai o fundo preto e nenhuma cortina aparece. O Playnite fica minimizado. O jogo aberto fica
   minimizado e pausado, com o mesmo limite de 10 minutos da pausa (ADR 0019). As outras janelas ficam onde estão: uma delas é o erro.
3. **Cartão sempre à vista**, embaixo à esquerda, clicável e sem tomar o foco: "Voltar ao Playnite" e "Gerenciador de Tarefas". Em cima à direita ele
   cobriria o X das janelas; embaixo à direita ficam os avisos do Windows.
4. **Voltar:** pelo cartão ou pelo overlay. Sozinho: se um jogo começar a abrir, se o Playnite ou o jogo vier à frente, ou se a transmissão acabar ou
   for pausada: aí quem estava na frente (o jogo ou o Playnite) volta para lá, como numa pausa comum. A transmissão seguinte começa no modo normal.
5. **O app só mostra o que esta sessão escondeu.** Cada módulo sabe o que escondeu e o esconde de novo na volta. Mostrar e esconder esperam a vez na mesma
   fila do começo e do fim da transmissão: a volta nunca esconde a barra depois que o PC já foi devolvido (P2). O snapshot não muda.
6. **Trocar resolução, HDR, FPS ou perfil** durante o modo não esconde nada de novo.
7. **O app não move o mouse, não clica e não age como administrador (P4).** Quem move é o Moonlight. O Gerenciador de Tarefas é aberto pelo Windows.
8. **Jogo de administrador:** o modo não abre, e o overlay diz para fechar o jogo antes. O auxiliar elevado não ganha operação nova.
9. **Estado:** um fato novo no `LiveSession` (ADR 0069), que apaga quando a transmissão começa ou acaba e quando um jogo começa a abrir.
10. **Interruptor** `overlay.desktopMode`, desligado na primeira preview. **Custo (P13):** uma leitura da janela da frente a cada 0,5 s, só durante o modo.

## Alternativas consideradas

- **Linha na aba Início (opção B):** um passo a menos, mais fácil de abrir sem querer. O autor preferiu a aba Problema.
- **Só o overlay para voltar:** com o modo mouse ligado, a pessoa ficaria presa no Windows.
- **O app mover o mouse:** repetiria o que o Moonlight já faz e não clicaria em janela de administrador.
- **"Mostrar a área de trabalho" do Windows:** esconde também a janela com o erro e não vence um jogo congelado.
- **Trocar o Playnite para o modo janela:** encerra a transmissão (ADR 0062, adendo 11). Aqui ele só minimiza.
- **Operação nova no auxiliar elevado, para minimizar jogo de administrador:** mais uma porta aberta a qualquer programa da pessoa, por um caso raro que tem
  saída (fechar o jogo).

## Consequências

- O que a pessoa abrir ali é dela: continua aberto na volta e segue as regras de sempre no fim da transmissão.
- Se um jogo acabar durante o modo, o Playnite pode voltar à frente sozinho, e o modo termina. Dá para abrir de novo.
- Passados 10 minutos, o jogo volta a rodar minimizado.
- Queda do app durante o modo: a barra já está à mostra e o mouse visível; o snapshot segue valendo na recuperação.
- PRs: CE5a (a regra e o motor) e CE5b (a linha, a pergunta e o cartão).
