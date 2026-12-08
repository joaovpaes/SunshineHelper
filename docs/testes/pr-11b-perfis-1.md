# Tela Perfis: criar e validar

- ID ou PR: PR 11b
- Versão: —
- Situação: automatizado
- Destino: E48d: FlaUI (`Perfil_completo_recusa_valor_ruim_e_grava_resolucao_hdr_fps_e_atraso` e `Perfil_sem_nome_e_recusado...`: caixa desligada em "Seguir", resolução ruim recusada, valores no `settings.json`) e `ProfileFormTests` (id simples, resolução inválida); sobra a lista vazia com "(novo perfil)" (passo 1), em melhoria contínua

**Antes:** abrir **Perfis**. Parte deste roteiro passou em 2026-11-23, sem transmitir ([registro](../historico/testes-registro-2026-11.md)).

1. [ ] **Dado** nenhum perfil, **quando** abrir a tela, **então** a lista mostra só "(novo perfil)" e **Excluir** está desligado.
2. [ ] **Dado** nome "Sala TV 4K", o dispositivo do seu Moonlight, Resolução fixa `3840x2160`, HDR fixo ligado e FPS fixo `60`, **quando** **Salvar perfil**, **então** aparece "Perfil salvo" e o nome entra na lista.
3. [ ] **Dado** o perfil salvo, **quando** abrir `%LOCALAPPDATA%\SunshineHelper\settings.json`, **então** o `id` é `sala-tv-4k`, os valores batem e o resto está inteiro.
4. [ ] **Dado** a Resolução em "Seguir o dispositivo", **quando** olhar a caixa, **então** está desligada.
5. [ ] **Dado** `1920` (sem altura) com "Valor fixo", **quando** salvar, **então** aparece resolução inválida e nada é salvo.
