# Jogo comum continua igual

- ID ou PR: PR D2c do ADR 0017
- Versão: —
- Situação: automatizado
- Destino: TA3 e TA3b: `ElevatedCloseChainTests` (regras do auxiliar), `scripts/ci-smoke-elevated-task.ps1` (tarefa real: instalar, disparar, recusa 17, remover) e `CloseGameAdministratorTests` (frases do combo, segunda segurada, permissão removida); sobra só ver o jogo de administrador fechar de verdade, em `uso-do-dia-a-dia.md` (Jogo de administrador)

**Antes:** o mesmo de [adr0017-pr-d2c-combo-1](adr0017-pr-d2c-combo-1.md).

1. [ ] **Dado** um jogo sem administrador, **quando** segurar o combo, **então** fecha como antes, sem passar pela tarefa (o log não fala em "scheduled task").
