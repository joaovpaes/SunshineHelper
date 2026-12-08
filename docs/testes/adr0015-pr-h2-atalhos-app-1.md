# Tela Atalhos no app: lista, adicionar e gravar

- ID ou PR: PR H2 do ADR 0015
- Versão: —
- Situação: automatizado
- Destino: E48d: FlaUI (`Atalho_novo_sem_nome_ou_sem_tecla_e_recusado_e_completo_e_salvo`), `ShortcutsSettingsTests` (quatro de fábrica, limite de 30, só modificadoras e mais de 4 teclas recusados) e `ShortcutsEditorTests` (ordem das teclas, novo vai para o fim); sobra o botão "Gravar as teclas" (passo 3), em melhoria contínua

**Antes:** abrir o app (sem transmissão) e ir em **Atalhos**, depois de Controle.

1. [ ] **Dado** a tela, **quando** abrir, **então** aparecem os quatro de fábrica com as teclas embaixo do nome.
2. [ ] **Dado** **Adicionar atalho** "Gerenciador de tarefas", **quando** marcar Ctrl e Shift, escolher **Esc** e **Salvar**, **então** aparece "Ctrl + Shift + Esc", ele vai para o fim, "Salvo." e o `settings.json` tem `shortcuts` com cinco.
3. [ ] **Dado** **Gravar as teclas**, **quando** apertar Ctrl + Shift + T, **então** Ctrl e Shift ficam marcados e a lista mostra **T**; clicar em "Gravar" enquanto espera cancela. (Gravar Alt + F4 pode esconder a janela; use a lista.)
4. [ ] **Dado** um atalho novo, **quando** marcar **Win** e escolher **D**, **então** "Win + D".
5. [ ] **Dado** sem nome, sem tecla principal ou Ctrl + Alt + Shift + Win + tecla, **quando** salvar, **então** há aviso e não salva; com 30 atalhos, **Adicionar** avisa que a lista está cheia.
