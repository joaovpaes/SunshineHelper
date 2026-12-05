# 0031. Leitura de controles HID / Windows.Gaming.Input

- Status: planejada (só o registro; a decisão é tomada no marco 0.5)
- Data: —
- Marco: 0.5 (E14)
- Relacionados: 0015 (leitura XInput), 0042 (controle virtual), 0041

## Contexto (seção 22.2 do plano da adaptação)

- O overlay lê o controle por **XInput**, que só enxerga o controle virtual **Xbox 360** do ViGEmBus (ADR 0042).
- O **ViGEmBus foi encerrado**: é uma exceção do ADR 0041 e precisa de uma saída.
- Com o 360, o Xbox Series e o Elite 2 perdem vibração nos gatilhos; o Share fica para o S4.
- O **E14 (0.5)** é ler o controle **sem depender do tipo** (Windows.Gaming.Input ou HID): é a saída do ViGEmBus.
- O **E34 (0.5, depois do E14)** oferece "Xbox 360 / DualShock 4" no assistente, escolha única para o PC.

## Decisão

A registrar no marco 0.5, com o resultado do S4 (0.1 · C1) na matriz.

## Alternativas consideradas

A registrar no marco 0.5.

## Consequências

Item E14 no ROADMAP (marco 0.5), pré-requisito do E34.
