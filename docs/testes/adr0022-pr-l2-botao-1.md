# Botão da extensão do Playnite na tela Geral

- ID ou PR: PR L2 do ADR 0022
- Versão: —
- Situação: automatizado
- Destino: E48d: `PlayniteExtensionServiceTests` (sugere a pasta do Playnite, instala só na pasta da extensão, pasta que não é do Playnite recusada, remove só o que é nosso); sobra a extensão gravar o `playnite-game.json` num Playnite de verdade (passo 4), em `uso-do-dia-a-dia.md` (Playnite)

**Antes:** o app do zip (pasta `playnite-extension` ao lado do `SunshineHelper.exe`).

1. [ ] **Dado** o Playnite instalado, **quando** abrir Geral → **Extensão do Playnite**, **então** a pasta vem preenchida (`%AppData%\Playnite`) e o estado é "Não instalada."
2. [ ] **Dado** isso, **quando** **Instalar**, **então** pede para reiniciar; existe `Extensions\SunshineHelper.PlayniteBridge` com `extension.yaml` e `SunshineHelper.PlayniteBridge.psm1`; estado "Instalada." e **Remover** ativo.
3. [ ] **Dado** instalada, **quando** fechar e abrir o app, **então** a pasta continua e o estado também.
4. [ ] **Dado** o Playnite reiniciado, **quando** abrir um jogo, **então** surge `%LocalAppData%\SunshineHelper\playnite-game.json`.
5. [ ] **Dado** uma pasta qualquer (`C:\Windows`), **quando** digitar, **então** o estado diz que não parece o Playnite e **Instalar** apaga.
