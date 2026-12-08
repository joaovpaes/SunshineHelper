# Launcher: campos e fechamento

- ID ou PR: PR 10b
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado"

**Antes:** `settings.json` com um perfil e o Sunshine chamando o SunshineHelper no Prep Command. Os campos de atraso foram vistos em 2026-11-23 ([registro](../historico/testes-registro-2026-11.md)); o resto foi adiado: até lá o atraso padrão fica em 0 e o launcher só fecha se a lista de nomes for preenchida.

1. [ ] **Dado** a tela **Geral**, **quando** rolar, **então** aparecem "Programas a fechar" e "Atraso" (traduzidos em inglês).
2. [ ] **Dado** o atraso `abc` ou `30001`, **quando** Salvar, **então** aparece "Atraso inválido".
3. [ ] **Dado** `Playnite.FullscreenApp.exe` na lista, **quando** Salvar, **então** a caixa mostra `Playnite.FullscreenApp` e o `settings.json` tem esse nome em `launcher.processNames`.
4. [ ] **Dado** `explorer` na lista, **quando** Salvar, **então** a tela aceita, mas o módulo nunca o fecha (nome proibido). Depois apague.
5. [ ] **Dado** o launcher aberto à mão, **quando** iniciar e encerrar uma transmissão, **então** ele continua aberto.
