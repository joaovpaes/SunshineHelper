# Estado do projeto
Última atualização: 2026-12-09 · **`v0.1.0` estável publicada**; marco 0.1 fechado; falta o João escolher o ciclo do 0.2

## Agora
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`
- Ciclo: a definir com o João. Proposta (opção A, recomendada): **Ciclo 0 enxuto** = UX-S1, S2 e S1, nesta ordem; S3 e S8 ficam para antes do Bloco B (só travam E24 e E38). Opção B: os cinco spikes. Opção C: pular para o E12
- Para o UX-S1 e o E37: a TA5 (`--ui-test`) e a TA6 (FlaUI, `tests/SunshineHelper.UiTests`) já entregaram parte; conferir antes de planejar
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040)
- Na estável, 6 interruptores vêm ligados (`OnByDefault` no `FeatureCatalog`); `diagnostics.markProblem` fica desligado
- Bloqueios: nenhum. Visão e objetivos: ADR 0065
- Ideia I16 (João, 2026-12-10): configurar a frequência (Hz) do monitor no perfil; só depois de todo o marco 0.2, pode vir antes do instalador (E4). Pede adendo aos ADRs 0050 e 0024 antes do código
- Este registro está no ramo `docs/registros-pos-0.1.0` (sem PR; levar no próximo PR de trabalho)
- Pendências: `baseline.json` do PF4 (artefato `microbenchmarks` do `semanal.yml`) · D-CI-START-SEM-RESPOSTA e D-DIAG-SETTINGS-BOM (`problemas.log`)

## Último teste no PC
- 2026-12-09: `v0.1.0-rc.1` no AP4 (JR1 a JR4), tudo ok, 0 ERROR; issue #379 fechada por decisão do João. A `v0.1.0` é o mesmo commit (8b08e67)
- Teste só no tablet (AP4, adendo 2 do ADR 0053). Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar as propostas ADR 0050 e 0060 · DECISÃO · não bloqueia
- CQ1 · enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum)

## Versões
- Estável: **`v0.1.0`** (2026-12-09, commit 8b08e67) · Candidata: (nenhuma) · Preview: (nenhuma)
- No GitHub só existe a `v0.1.0`: as versões e etiquetas preview e rc não estão mais lá. Números antigos continuam sem reuso (lista em `docs/releases/`)

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-09.md` traz o marco 0.1 inteiro
