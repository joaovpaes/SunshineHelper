# Cortina de transição: capas dos jogos

- ID ou PR: E23e (#419)
- Versão: —
- Situação: a automatizar
- Destino: S-ADB (tablet)
- Último resultado: 2026-12-12, AP4, aprovado (JR4: capa do Playnite ao abrir, já na primeira vez, e ao fechar por View + Y; ícone e cartão gerado só nos testes automáticos, porque a biblioteca toda tem capa)

**Antes:** extensão 1.6.0 do Playnite e "Cortina de transição" (`transitions.curtain`) ligada (padrão); os avisos do
Playnite não têm mais interruptor (PV13e).

No tablet (AP4), o Claude conduz com o controle virtual:

1. [ ] **Dado** um jogo com capa no Playnite, **quando** iniciar, **então** a cortina mostra a capa e o `app.log` diz
   `capa: playnite`, sem caminho.
2. [ ] **Dado** o jogo aberto, **quando** fechar segurando View + Y, **então** a cortina "Fechando" mostra a mesma capa.

**Se algo falhar:** linhas `curtain` do `app.log`; a pasta `cache\capas` pode ser apagada a qualquer hora.
