# Tela Geral: arquivo salvo e leitor de verdade

- ID ou PR: PR 9c
- Versão: —
- Situação: a automatizar
- Destino: TA6

**Antes:** o caminho do log salvo.

1. [ ] **Dado** o caminho salvo, **quando** abrir `%LOCALAPPDATA%\SunshineHelper\settings.json`, **então** há `language` e `sunshineLogPath` com o escolhido e o resto não foi estragado.
2. [ ] (com um perfil no `settings.json`) **Dado** o app aberto, **quando** conectar pelo Moonlight e desconectar ou retomar, **então** o log do app (ou o Painel) acompanha.
