# Pausa de administrador: fora do Sunshine e fechar

- ID ou PR: PR I2 do ADR 0019
- Versão: —
- Situação: automatizado
- Destino: E48g: passo 1 por `ElevatedCloseChainTests.Jogo_que_nao_veio_do_Sunshine_e_recusado`, `GamePauseServiceTests.Tarefa_que_recusa_o_jogo_nao_congela` e `scripts/ci-smoke-elevated-task.ps1` (passo 4: código 17, o programa fica aberto); passo 2 por `CloseGameAdministratorTests.Jogo_de_administrador_fecha_pela_tarefa` e o mesmo script (a tarefa real roda com os valores do app)

**Antes:** o mesmo de [adr0019-pr-i2-pausa-admin-1](adr0019-pr-i2-pausa-admin-1.md).

1. [ ] **Dado** um jogo aberto fora do Sunshine, **quando** abrir o overlay, **então** não pausa: `did not act on … not started by Sunshine`.
2. [ ] **Dado** a permissão atualizada, **quando** segurar o combo de fechar, **então** fechar o jogo continua funcionando.
