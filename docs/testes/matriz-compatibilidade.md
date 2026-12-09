# Matriz de compatibilidade (por jogo e por aparelho)

Gerada por `python tools/gerar_matriz.py` a partir de [matriz-resultados.csv](matriz-resultados.csv): não edite à mão.
Vale a versão mais nova com registro; sem registro, "a confirmar". Jogos só por ID (JR1 a JR4) e aparelhos por AP1 a
AP6 ([matriz-dispositivos.md](../matriz-dispositivos.md)). O teste é no AP4; os outros são uso do dia a dia (ADR 0053).

**Pausa** e **frente** são medidas pelo app a cada abertura do overlay (jogo pausado; overlay na frente); **som** e
**pior problema** são o que o João relatou. Não testados: anticheat e multiplayer online (adiados, ADR 0057); GOG, EA,
Ubisoft, Epic e Battle.net (previstos).

| aparelho | jogo | privilégio | pausa | frente | som | pior problema | versão | data |
|---|---|---|---|---|---|---|---|---|
| AP4 | JR1 | normal | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar |
| AP4 | JR2 | administrador | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar |
| AP4 | JR3 | normal | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar |
| AP4 | JR4 | normal | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar | a confirmar |
| AP2 (uso do dia a dia) | JR1 | normal | a confirmar | a confirmar | falhou | a confirmar | v0.1.0-preview.21 | 2026-12-05 |
