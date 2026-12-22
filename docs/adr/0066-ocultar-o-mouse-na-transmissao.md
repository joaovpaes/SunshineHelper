# 0066. Ocultar o mouse na transmissão (I41)

- Status: aceita
- Data: 2026-12-21

## Contexto

Na transmissão, o ponteiro do mouse do Windows aparece por cima do jogo, do overlay e da cortina, no PC e na imagem que
chega ao aparelho. Numa experiência de console ele não deveria estar lá. O João decidiu levar o I41 ao marco 0.2
(ideia registrada em 2026-12-21): o mouse fica escondido por padrão durante a sessão, e uma chave no overlay o mostra
quando a pessoa precisar dele.

Fatos usados:
- O Sunshine não tem opção de configuração para esconder o cursor. Ele só tem o atalho **Ctrl+Alt+Shift+N**, digitado
  **no aparelho** (o Sunshine lê o atalho da entrada do cliente). O app não consegue acioná-lo pelo PC, e copiar o
  atalho por outro caminho seria mexer na dependência (P5).
- O Sunshine captura o ponteiro com o próprio Windows (a forma atual do ponteiro). Se o ponteiro do Windows for
  transparente, ele some também da imagem transmitida.
- `SetSystemCursor` troca um ponteiro do sistema só na sessão do usuário, sem gravar nada em disco.
  `SystemParametersInfo(SPI_SETCURSORS)` faz o Windows recarregar os ponteiros da pessoa a partir do perfil dela, como
  a tela Configurações › Ponteiro do mouse faz. No próximo login, o Windows carrega os ponteiros da pessoa de qualquer
  forma.
- Prova no PC (2026-12-21, AP4 sem transmissão): o Windows aceitou os 16 ponteiros transparentes e recarregou os da
  pessoa (`SPI_SETCURSORS` devolveu sucesso).

## Decisão

1. **Como:** durante a sessão, o app troca os 16 ponteiros do sistema (normal, texto, ocupado, cruz, seta para cima,
   as quatro setas de redimensionar, mover, indisponível, link, trabalhando em segundo plano, ajuda, local e pessoa)
   por ponteiros transparentes de 32×32. Se o Windows recusar algum, o app recarrega todos na hora: nunca deixa uns
   escondidos e outros não.
2. **Snapshot (P2):** módulo de ambiente `session-cursor` (Capture/Apply/Revert), revertido primeiro (ordem 12):
   - Capture não lê o Windows (os ponteiros da pessoa continuam salvos no perfil dela). Grava só se esta sessão vai
     esconder o mouse (`hide`), para que a recuperação depois de uma queda funcione mesmo com o interruptor desligado
     nesse meio-tempo.
   - Apply esconde; Revert manda o Windows recarregar os ponteiros da pessoa.
   - `SurvivesReboot = false`: o login seguinte já traz os ponteiros da pessoa (como a resolução, ADR 0045).
3. **Queda do app:** o mouse fica escondido até o app abrir de novo (a recuperação do snapshot recarrega os ponteiros)
   ou até a pessoa sair da conta ou reiniciar o PC. "Restaurar agora" também devolve.
4. **Interruptor (PC3):** `transitions.hideCursor`, **desligado** na primeira preview. Desligado, nada muda.
5. **Privilégio (P4):** nenhum. Só a sessão do próprio usuário; nada de administrador nem de arquivo.
6. **Custo (P13):** 16 chamadas no começo e uma no fim; nada roda durante a sessão.
7. **Chave no overlay (PR seguinte, decisão do João em 2026-12-21):** a aba **Ajustes** do overlay passa a se chamar
   **Ajustes e recursos**, com duas partes: **Tela** (resolução, FPS, HDR e, no futuro, Hz) e **Recursos** ("Habilitar
   o RTSS", que sai da aba Atalhos, e a nova linha "Mouse", Escondido/Visível). A aba Atalhos fica só com os atalhos
   personalizados. É mudança visual: PR próprio, com o protótipo e a aprovação visual (o protótipo ainda não mostra
   essa organização). A chave muda o mouse só na sessão atual; o fim da sessão devolve os ponteiros da pessoa de
   qualquer forma.

## Alternativas consideradas

- **Atalho do Sunshine (Ctrl+Alt+Shift+N):** só funciona digitado no aparelho; não há opção de configuração nem meio
  oficial de acioná-lo pelo PC. Recusada; continua valendo para quem quiser usá-la manualmente.
- **Esconder o mouse só por cima das janelas do app** (cortina, overlay, fundo preto): não mexe no Windows, mas a
  cortina deixa o mouse atravessar (ADR 0034), então o ponteiro segue aparecendo por cima dela e sobre o jogo.
  Recusada como solução; o João escolheu a opção A.
- **Levar o mouse para um canto da tela:** o ponteiro continua visível na borda e volta ao primeiro movimento; o canto
  pode acionar recursos do Windows. Recusada.
- **Trocar o esquema de ponteiros no registro:** grava no perfil e sobrevive ao reinício; uma queda deixaria a pessoa
  sem mouse depois de reiniciar. Recusada.

## Consequências

- Quem usa mouse no PC durante a transmissão precisa da chave do overlay (PR seguinte) ou do atalho do Sunshine.
- Jogos que desenham o próprio ponteiro continuam mostrando o deles (é o jogo, não o Windows; ADR 0052).
- Uma mudança de tema do Windows no meio da sessão recarrega os ponteiros, e o mouse volta a aparecer até a próxima
  sessão. Risco aceito: é raro.
- Teste no aparelho: o mouse não aparece na imagem transmitida com o interruptor ligado e volta ao fim da sessão.

## Adendo D-LAUNCHER-SEM-MOUSE (o mouse volta quando uma janela espera a pessoa, 2026-12-22, pedido do autor)
- **Problema (ensaio do E23, `app.log` 17:27:46):** o launcher pediu atenção, a pessoa apertou A, a cortina saiu e a janela da
  loja fez uma pergunta. O controle não alcança essa janela, e o mouse da sessão estava escondido.
- **Decisão:** o app **empresta** o mouse que ele mesmo escondeu enquanto a pessoa responde: do A até a loja sair da frente
  (ou o jogo assumir a tela); e quando uma pergunta do Windows (`#32770`, ADR 0034) tira a cortina, até a próxima cortina,
  porque essa pergunta não tem um fim que o app veja.
- **Limites:** só devolve o que escondeu; a escolha na linha "Mouse" do overlay vale mais que o empréstimo; o fim da sessão
  recarrega os ponteiros como sempre (P2). Sem interruptor novo: é parte do `transitions.hideCursor`.
- **Troca no meio da sessão (D-MOUSE-ESCONDE-DE-NOVO, 2026-12-22):** trocar resolução, HDR, FPS ou perfil aplica os módulos de
  novo. Mouse à mostra nessa hora, pela linha "Mouse" ou emprestado, continua à mostra; mouse escondido é escondido outra vez,
  porque o Windows pode recarregar os ponteiros quando a tela muda.
- **Registro:** `cursor#6505` "shown while a window waits for the person" e "hidden again". Custo: uma troca de ponteiros
  (cerca de 10 ms) na ida e outra na volta.
- **Alternativa adiada (ideia no `ideias.log`):** uma janela do app que lê a da loja e mostra as opções para o controle. Cada
  loja desenha a janela do seu jeito, por idioma e versão; muitas não dizem ao Windows quais são os botões; e ler errado pode
  aceitar um contrato, comprar ou trocar um jogo salvo.
