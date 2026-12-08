# Botão da extensão do Playnite na tela Geral

- ID ou PR: PR L2 do ADR 0022
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado"

**Antes:** o app do zip (pasta `playnite-extension` ao lado do `SunshineHelper.exe`).

1. [ ] **Dado** o Playnite instalado, **quando** abrir Geral → **Extensão do Playnite**, **então** a pasta vem preenchida (`%AppData%\Playnite`) e o estado é "Não instalada."
2. [ ] **Dado** isso, **quando** **Instalar**, **então** pede para reiniciar; existe `Extensions\SunshineHelper.PlayniteBridge` com `extension.yaml` e `SunshineHelper.PlayniteBridge.psm1`; estado "Instalada." e **Remover** ativo.
3. [ ] **Dado** instalada, **quando** fechar e abrir o app, **então** a pasta continua e o estado também.
4. [ ] **Dado** o Playnite reiniciado, **quando** abrir um jogo, **então** surge `%LocalAppData%\SunshineHelper\playnite-game.json`.
5. [ ] **Dado** uma pasta qualquer (`C:\Windows`), **quando** digitar, **então** o estado diz que não parece o Playnite e **Instalar** apaga.
