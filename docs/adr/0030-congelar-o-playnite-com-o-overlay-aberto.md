# 0030. Congelar o Playnite com o overlay aberto

- Status: aceita
- Data: 2026-12-06 (proposta escrita no PR A6, 2026-12-05; aceita pelo autor)
- Marco: 0.1
- Relacionados: 0019 (pausar o jogo), 0029 (congelar antes de mostrar), 0045 (recuperação), pilar P2

## Contexto

Com o overlay aberto, o Playnite em tela cheia pode roubar o foco e receber os botões do controle, porque também lê o
controle. O foco do overlay nem sempre é confirmado.

## Decisão (proposta)

- **Confirmar o foco em 100 e 300 ms** depois de abrir o overlay.
- Se o **Playnite estiver ativo**, congelá-lo enquanto o overlay estiver aberto, registrado em `paused.json`.
- **Retomar** ao fechar o overlay e na recuperação.
- Deixar claro que isso **muda a proteção do launcher**: pausar não é fechar.

## Alternativas consideradas

- **Só trazer o overlay à frente:** o Playnite continua lendo o controle.
- **Fechar o Playnite:** perde o estado e contraria P2.

## Consequências

- O `paused.json` passa a registrar o Playnite, além do jogo; a recuperação (M25 e início seguinte) retoma os dois.
- Mudança de comportamento atrás de interruptor (PC3).
