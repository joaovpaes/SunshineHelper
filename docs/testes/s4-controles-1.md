# S4 · Controles no celular: botões, traseiros, vibração e resposta (cerca de 15 min)

- ID ou PR: S4 (ADR 0042, 0053)
- Versão: v0.1.0-preview.21
- Situação: testado no PC

**Antes:** AP2 (celular, sem DeX) com um CT1 ou CT2 pareado por Bluetooth; JR1; no Sunshine, `gamepad` em `x360`; na tela **Geral**, **Fechar o jogo com o controle** ligado. Só teste: nada de código. Anote qual controle usou. Se você não tiver como parear CT1 ou CT2, rode com o CT3 e diga isso.

| # | Dado / Quando / Então | Linha de log ou resultado esperado |
|---|---|---|
| 1 | **Dado** o AP2 transmitindo a área de trabalho, **quando** você abrir no PC a janela "Controladores de jogo" (tecla Windows + R, digitar `joy.cpl`, Enter, **Propriedades**), **então** o controle aparece como Xbox 360 | `controller 0 connected (Xbox-style, read by XInput)` |
| 2 | **Dado** essa janela aberta, **quando** apertar cada botão (A, B, X, Y, LB, RB, LT, RT, View, Menu, LS, RS, direcional, os dois analógicos e o Share), **então** cada um acende ou mexe | Anotar quais não aparecem (o botão Xbox não aparece ali) |
| 3 | **Dado** o CT2 com os botões traseiros mapeados no próprio controle (app **Acessórios Xbox**), **quando** apertar cada traseiro, **então** acende o botão mapeado | Anotar o que cada traseiro fez; sem CT2: "não testado" |
| 4 | **Dado** o JR1 aberto, **quando** jogar 5 minutos, **então** anotar se vibra (corpo e gatilhos) e dar nota de 1 a 5 para a resposta dos comandos | Vibração nos gatilhos não é esperada (limite do 360) |
| 5 | **Dado** o jogo na frente, **quando** segurar LS + RS pelo tempo do combo, fechar o overlay e depois segurar View + Y por 5 s (ou os combos do perfil do celular), **então** o overlay abre e o jogo recebe o pedido de fechar; nada além disso acontece | `combo 'overlay' fired on controller 0` e `combo 'closeGame' fired on controller 0`; anotar recurso do controle ou do Moonlight que dispare junto |

Resultado: vai para `docs/matriz-dispositivos.md` (o Claude preenche com o que você disser).
