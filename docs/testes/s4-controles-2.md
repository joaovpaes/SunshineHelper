# S4 · Controles no Xbox e no notebook: caminho do controle e combos com View

- ID ou PR: S4 estendido (ADR 0053)
- Versão: —
- Situação: dia a dia
- Destino: controle físico (uso-do-dia-a-dia.md)

**Antes:** fase de teste do ciclo (uso do dia a dia). No C1: AP1 e AP3, com JR1. O AP4 fica para o C3. Anotar em cada um: qual controle (CT1 ou CT2) e se é por cabo, Bluetooth ou sem fio do Xbox.

| # | Dado / Quando / Então | Linha de log ou resultado esperado |
|---|---|---|
| 1 | **Dado** o AP1 transmitindo o JR1, **quando** jogar e apertar View, Menu, Share e (no CT2) os traseiros, **então** anotar o que chega ao jogo e o que o aparelho ou o Moonlight Xbox segura para si | `controller 0 connected (Xbox-style, read by XInput)` |
| 2 | **Dado** o AP1 no jogo, **quando** segurar LS + RS por 3 s, **então** o overlay abre e fecha com B | `combo 'overlay' fired on controller 0` |
| 3 | **Dado** o AP1 no jogo, **quando** segurar View + Y por 5 s, **então** anotar se o **Menu rápido** do Moonlight Xbox abre antes ou junto | Sem conflito: `combo 'closeGame' fired on controller 0`. Com conflito: anotar e trocar o combo no perfil do Xbox (sem código) |
| 4 | **Dado** o AP3 transmitindo o JR1, **quando** repetir os passos 1 a 3, **então** anotar qualquer combo do Moonlight PC que coincida | As mesmas linhas; nada fecha o Moonlight sem querer |

Resultado: vai para `docs/matriz-dispositivos.md` (o Claude preenche com o que você disser).
