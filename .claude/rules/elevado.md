---
paths:
  - "src/SunshineHelper.Elevated/**"
  - "tests/SunshineHelper.Elevated.Tests/**"
  - "src/**/*Elevated*"
---

# Código elevado (P4)
- Carregar a skill `sh-revisao-elevado` antes de planejar, escrever ou revisar; reler os ADRs 0012, 0017 e 0061.
- Planejar e revisar: Opus · esforço médio. Implementar o plano escrito: Sonnet · esforço médio.
- Só a lista fixa de operações; o lado elevado não confia em nada que recebe e, na dúvida, recusa. No máximo um UAC por ação.
- Revisão de segurança antes de mesclar; mudou o alcance: `SECURITY.md` e ADR (ou adendo) no mesmo PR.
- Este código tira a validade do "pode mesclar a fila" (ADR 0064): parar e chamar o João.
