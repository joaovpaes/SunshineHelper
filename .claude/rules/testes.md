---
paths:
  - "tests/**"
  - "docs/testes/**"
  - "tools/tablet_*"
---

# Testes (P10)
- Ler `docs/regras/testes-automatizados.md`: todo caso de uso tem teste automatizado; ao João só vai o que não dá para
  automatizar. Código novo que exija teste traz o estudo "Automação" no PR.
- Regra nova: o teste vem antes do código. Código sem teste: testes de caracterização antes de mexer.
- Roteiro manual e situações do índice: skill `sh-roteiro-teste`. Depois de mudar um roteiro: `python tools/gerar_indices.py`.
- Teste em aparelho só no AP4; jogos só por ID (JR1 a JR4), nunca pelo nome (`docs/regras/escopo-e-aparelhos.md`).
- Fixtures sem segredo nem dado pessoal: IP, MAC, `rikey`, `uniqueid`, usuário do Windows (P11).
- O teste completo no tablet (`tools/tablet_e2e.ps1`) está **suspenso** (João, 2026-12-22) até ser reformulado: o que
  precisa de aparelho vai em roteiro manual curto, sempre mostrado no tablet: `python tools/roteiro_tablet.py <id>` em
  segundo plano (skill `sh-roteiro-teste`).
