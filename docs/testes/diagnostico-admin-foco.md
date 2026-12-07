# Diagnóstico do jogo de administrador e do foco

- ID ou PR: diagnóstico de 2026-11-30
- Versão: —
- Situação: arquivado
- Destino: evidência já colhida (diagnóstico de 2026-11-30)

**Antes:** não muda o que o app faz; só acrescenta linhas no `app.log`.

1. [ ] **Dado** a tarefa recusando um jogo por "not started by Sunshine", **quando** ler a linha, **então** termina com `(ancestry: …)` até o `sunshine` ou até onde a família quebra (`(gone)` ou "started after its child").
2. [ ] **Dado** HDR ou resolução mudados (Ajustes ou perfil), **quando** passar 3 s, **então** há `focus: in front before the change: '…'; 1 s after: '…'; 3 s after: '…'`.
3. [ ] **Dado** o problema do HDR (música do Playnite) ou da recusa voltando, **quando** gerar o relatório de diagnóstico, **então** ele traz essas linhas.
