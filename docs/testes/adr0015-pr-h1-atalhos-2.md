# Atalhos no overlay: limites e lista própria

- ID ou PR: PR H1 do ADR 0015
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0015-pr-h1-atalhos-1](adr0015-pr-h1-atalhos-1.md). A tela do app para os atalhos vem no H2; aqui só pelo `settings.json` (seção `shortcuts`).

1. [ ] **Dado** um jogo de administrador, **quando** mandar um atalho, **então** não chega a ele: `Windows accepted 0 of … key events` (limite esperado; anote se reagiu).
2. [ ] **Dado** "Restaurar agora" já usado, **quando** abrir Atalhos, **então** continua acesa e funcionando.
3. [ ] **Dado** `"items": [ { "id": "meu", "name": "Gerenciador de tarefas", "keys": ["Ctrl", "Shift", "Esc"] } ]` em `shortcuts`, **quando** reabrir o overlay, **então** só esse aparece; com `"items": []`, "Nenhum atalho ainda" e **A** não faz nada.
