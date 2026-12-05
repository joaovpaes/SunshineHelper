# 0032. Memória do projeto em camadas, protocolo de sessão e relatório de progresso

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1 (implantada na adaptação, PRs A1 a A3)
- Relacionados: 0054 (aviso de sessão), 0055 (ciclo), 0056 (ideias), 0059 (cartão de pedido)

## Contexto

O Claude começa cada sessão sem memória. O `ESTADO.md` antigo tinha cerca de 29 KB e era lido inteiro em toda sessão,
gastando cota antes de qualquer trabalho. Regras, decisões e mapa do código estavam espalhados.

## Decisão

- **Camadas, lidas nesta ordem e só até bastar:**
  0. `CLAUDE.md` (automático; teto de 220 linhas; regras de tema ficam em `docs/regras/`).
  1. `docs/ESTADO.md` (cerca de 3 KB no máximo; o excedente vai para `docs/historico/`).
  2. Índices: `docs/plano/ROADMAP.md`, `docs/adr/README.md`, `docs/MAPA-DO-CODIGO.md`.
  3. Sob demanda: regras do tema, ADR completo, `docs/testes/<id>.md`, skills e só os arquivos de código da área.
  4. Na adaptação: o briefing do PR (pasta local, fora do git).
- **Protocolo de sessão:** início com aviso de modelo e de sessão, leitura do ESTADO, ID no ROADMAP, índice de ADRs e
  MAPA, plano curto; fim com passagem de bastão no corpo do PR e a seção "Agora" do ESTADO atualizada.
- **Relatório de progresso quase sem tokens:** o Claude só acrescenta linhas curtas em `docs/progresso/diario.log`,
  `problemas.log` e `ideias.log` (nunca lê na rotina); `tools/relatorio_progresso.py` monta o relatório no PC do autor
  ou no fluxo semanal.

## Alternativas consideradas

- **Um arquivo de estado único e grande:** custo alto por sessão e mais contradições.
- **Memória automática do Claude:** não versionada, invisível para o autor e para a CI.

## Consequências

- Precisou de algo fora das camadas 0 a 2 mais de uma vez: propor um resumo para a camada 2.
- Scripts de bastão (`fechar_pr.py`, `gerar_indices.py`) mantêm ROADMAP, diário e índices sem ler os arquivos.
