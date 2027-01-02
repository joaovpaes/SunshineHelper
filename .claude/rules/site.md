---
paths:
  - "site/**"
  - "tools/gerar_site.py"
  - "tools/ui/gallery/site.mjs"
---

# Página do projeto (ADR 0072)
- HTML e CSS à mão, um arquivo por idioma, com a mesma estrutura. Mudou um, mude o outro. Nenhum script, cookie ou recurso de fora (P11).
- Aparência: skill `sunrise-ds`, só tokens. `tokens.css`, ícones, `sitemap.xml` e `robots.txt` são gerados: `python tools/gerar_site.py`.
- Só dizer o que a versão **estável** faz; o que é da próxima leva o número dela. Publicou uma estável: reler a página.
- Sem logotipo de outros projetos e sem jogo comercial nas imagens.
- Conferir: `python tools/gerar_site.py --check` e, em `tools/ui/gallery`, `node site.mjs` (`--save` guarda as telas em `out/`; `--cover` refaz as capas).
- Mesclar não publica. Com o "pode publicar": `gh workflow run site.yml`.
