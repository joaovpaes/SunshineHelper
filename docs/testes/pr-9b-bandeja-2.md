# Canal de verdade e restauração na abertura

- ID ou PR: PR 9b
- Versão: —
- Situação: automatizado
- Destino: E48e: passo 1 pela TA4 (`ci-smoke-published.ps1`: o app responde `start` e `end`) e `SessionStatusReaderTests`; passo 2 por `scripts/ci-smoke-restore.ps1` (app derrubado e reaberto); passo 3 por `SettingsServiceTests` (JSON inválido abre com padrões e lista o erro)

**Antes:** um perfil no `settings.json` e, no terminal, `SUNSHINE_CLIENT_NAME=Sala`.

1. [ ] **Dado** o app aberto, **quando** rodar o auxiliar (`SunshineHelper.Trigger`) com `start`, **então** o Painel mostra "Transmissão ativa" com o dispositivo e o perfil; com `end`, volta a "Nenhuma transmissão".
2. [ ] **Dado** uma sessão ativa, **quando** encerrar o app pelo Gerenciador de Tarefas e abrir de novo, **então** o ambiente volta ao que era sozinho.
3. [ ] **Dado** um `settings.json` quebrado (apague um `}`), **quando** abrir o app, **então** abre mesmo assim e o Painel lista o problema.
