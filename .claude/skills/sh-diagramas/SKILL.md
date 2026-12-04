---
name: sh-diagramas
description: Padrão de diagramas Mermaid nos arquivos .md do SunshineHelper. Use ao criar ou alterar qualquer diagrama em documentação, ADR, ROADMAP ou README.
---

# Diagramas · SunshineHelper

## Regras
- Mermaid dentro do `.md` (o GitHub desenha sozinho); sem imagem gerada à parte.
- **Só ângulos retos** nas ligações.
- **Até 9 nós e 12 setas.** Passou disso, divida em dois diagramas.
- **No máximo 2 destaques** (cor ou borda diferente).
- **Legenda** logo abaixo, dizendo o que o desenho mostra e o que significa o destaque.
- **Rótulos em português**, curtos.
- O texto ao redor precisa fazer sentido sem o diagrama.

## Modelo

````markdown
```mermaid
%%{init: {"flowchart": {"curve": "stepAfter"}}}%%
flowchart LR
    A[Transmissão começa] --> B[Foto do estado]
    B --> C[Aplica o perfil]
    C --> D[Transmissão termina]
    D --> E[PC volta como estava]
    classDef destaque stroke-width:3px
    class B,E destaque
```

*Legenda:* o caminho de uma sessão; em destaque, a foto e a restauração.
````

## Conferência antes do commit
- [ ] Ângulos retos · até 9 nós e 12 setas · até 2 destaques · legenda · português
