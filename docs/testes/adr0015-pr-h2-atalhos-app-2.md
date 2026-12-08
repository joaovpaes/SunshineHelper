# Tela Atalhos no app: editar, ordem e restaurar

- ID ou PR: PR H2 do ADR 0015
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0015-pr-h2-atalhos-app-1](adr0015-pr-h2-atalhos-app-1.md).

1. [ ] **Dado** um atalho de fábrica, **quando** **Editar** e mudar as teclas, **então** salva; mantendo o nome, ele acompanha o idioma.
2. [ ] **Dado** a lista, **quando** usar ▲ e ▼, **então** a posição muda (as pontas ficam apagadas) e a ordem vale no overlay.
3. [ ] **Dado** um atalho, **quando** **Apagar**, **então** sai sem perguntar ("Apagado. Você pode restaurar…"); apagando todos, "Nenhum atalho" e o overlay fica vazio.
4. [ ] **Dado** a lista alterada, **quando** **Restaurar os atalhos de fábrica** e **Sim**, **então** voltam os quatro e `shortcuts` fica sem `items`; já de fábrica, avisa "já é a de fábrica".
5. [ ] **Dado** uma transmissão, **quando** abrir Atalhos no overlay, **então** é a mesma lista, na mesma ordem.
