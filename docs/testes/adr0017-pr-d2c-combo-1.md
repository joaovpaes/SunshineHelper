# O combo fecha jogos de administrador

- ID ou PR: PR D2c do ADR 0017
- Versão: —
- Situação: automatizado
- Destino: TA3 e TA3b: `ElevatedCloseChainTests` (regras do auxiliar), `scripts/ci-smoke-elevated-task.ps1` (tarefa real: instalar, disparar, recusa 17, remover) e `CloseGameAdministratorTests` (frases do combo, segunda segurada, permissão removida); sobra só ver o jogo de administrador fechar de verdade, em `uso-do-dia-a-dia.md` (Jogo de administrador)

**Antes:** pacote de prévia, permissão ligada (Geral → Permitir), "fechar o jogo" ligado, um jogo **de administrador** aberto pelo Sunshine/Playnite. Depois de cada item, veja a tela **Log**.

1. [x] **Dado** o jogo na frente, **quando** segurar Select + Y por 5 s, **então** o jogo fecha como no X, o Playnite volta e o log diz `asked '…' (runs as administrator) to close through the scheduled task` e `'…' closed`. _2026-11-28, Playnite como administrador no Sunshine._
2. [ ] **Dado** um jogo que não fecha pelo X (ou pede confirmação), **quando** segurar o combo (`did not close; hold the combo again`) e segurar de novo em até 15 s, **então** o jogo é encerrado: `ended '…' (runs as administrator) through the scheduled task`.
3. [ ] **Dado** a permissão removida, **quando** segurar o combo, **então** nada fecha: `runs as administrator, and closing such games is not allowed yet; on the General screen, use 'Allow closing administrator games'`. Depois, Permitir de novo.
4. [x] **Dado** o Playnite **sem** administrador e o jogo com, **quando** fechar, **então** funciona. _2026-11-28 05:11: cadeia jogo → Playnite → `sunshine.exe` (SYSTEM), modo elevado à mão deu `0`. Uma recusa "not started by Sunshine" às 04:43 ficou sem explicação; se voltar, rodar na hora o script da cadeia de processos (ADR 0017, "Suposição a confirmar")._
5. [ ] **Dado** uma transmissão já começada, **quando** abrir um jogo de administrador **direto no Windows** e segurar o combo, **então** nada fecha: `the scheduled task did not close '…': the process was not started by Sunshine`.
