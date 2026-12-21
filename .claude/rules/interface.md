---
paths:
  - "src/SunshineHelper.App/**"
  - "tools/ui/**"
  - "tests/SunshineHelper.UiTests/**"
---

# Interface (P12)
- Toda tela, controle, overlay, aviso ou texto de UI: carregar a skill `sunrise-ds` e seguir as regras dela (tokens, temas
  claro e escuro, contraste AA, foco no estilo Xbox, alinhamento, glifos do controle, respiro).
- Nunca cor, tamanho, raio, fonte ou duração literal no XAML/C#: só chaves dos dicionários de tema (`Color.*`, `Brush.*`,
  `Space.*`, `Radius.*`, `FontSize.*`, `Motion.*`). Faltou chave: propor no PR e atualizar `tokens.json`.
- **O protótipo é o objetivo (João, 2026-12-10):** `C:\Projetos\plano\SunshineHelper_Telas_Prototipo.pdf` (42 telas, fora do
  repositório). Antes de qualquer UI, abrir as páginas da tela e seguir layout, conteúdo e textos dele; **não inferir
  design**: o que o PDF não mostra, contradiz uma regra/ADR ou exige função que não existe, perguntar ao João. Pedir a
  aprovação visual com protótipo e app lado a lado.
- PR que toca UI traz prints do tema claro e do escuro e marca o checklist da skill no corpo do PR.
- Mudanças de comportamento e de visual em PRs separados.
- Textos nos arquivos de idioma (pt-BR e en), com os nomes Xbox dos botões (View, Menu, LS, RS, LB, RB). Erro e aviso que um
  leigo entende: `docs/regras/mensagens-ao-usuario.md`.
