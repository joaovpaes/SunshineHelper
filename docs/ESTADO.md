# Estado do projeto
Última atualização: 2026-12-09 · **`v0.1.0` estável publicada**; marco 0.1 fechado; falta o João escolher o ciclo do 0.2

## Agora
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`
- Ciclo (decisão do João, 2026-12-10, opção D): **design primeiro**. Ordem: UX-S1 (feito, #383: o runner desenha as telas fora da tela, igual toda vez, 6 testes) → S2 e S1 → E37 (referências das telas de hoje) → E18 (revisão do protótipo e da ADR 0060 pelo João antes; tela-piloto Geral, depois as outras, uma por PR; editor de perfil com abas em PR próprio). Overlay (E19) e cortina ficam para o ciclo seguinte; S3 e S8 antes do Bloco B
- S2 feito (2026-12-10, nota no ADR 0034): só a música é gravável pelo SDK; "não minimizar", "restaurar" e "fechar launchers" existem em classes públicas do Playnite 10.67 (alcançáveis por conversão de tipo); falta provar ao vivo no PC (1º teste do E12)
- S1 feito (2026-12-09, `docs/plano/s1-resultado.md`): rodou sozinho no AP4 (`tools/spike_s1_jogos.ps1`); sem tela cheia exclusiva nos 4 JR, cortina nunca tomou o foco; o João confirmou no AP4 (2026-12-10) que a cortina **chega ao Moonlight**
- E37a feito (#384). E37b feito (#385): 28 referências das telas em `tests/ui/referencias`, `tools/aceitar_visual.ps1`, artefato `ui-diff`. E37c (PR de rascunho): regras lidas da árvore visual (alvo mínimo, nome acessível, texto cortado, também com texto 40% maior, fonte mínima do overlay, foco) com linha de base `tests/ui/regras-baseline.json` (o que a E18 e a E19 devem zerar) e 8 referências do overlay; o overlay agora usa pincéis congelados
- E18a feito (#387): tokens e controles base do Sunrise DS, tela Geral em cartões. **E18b** feito (#388, tela Painel; imagens regravadas, fundo da janela pintado). **E18c** feito (tela Perfis em cartões, cantos quase retos e chaves retangulares; visual aprovado pelo João em 2026-12-10). **E18d** feito (tela Dispositivos em cartão; visual aprovado pelo João em 2026-12-10). **E18e** (#391, tela Controle em três cartões; visual aprovado pelo João em 2026-12-10). Textos ainda dizem Select/Start (nomes Xbox: View/Menu).
- **Decisão do João (2026-12-10):** as telas estão longe do protótipo (E18a a E18e só repintaram a organização antiga). **Próximo PR:** menu (ícones, marca, rodapé), cabeçalho com ação e tela Controle iguais ao protótipo, como modelo para ele aprovar antes das outras. Comparação tela por tela: `docs/plano/briefings/comparacao/` (local); protótipo: PDF de telas, fora do repositório Pendente no E18: 2 exceções de contraste do L1
- Teste instável no CI desde o #386: `OverlayRenderingTests.An_overlay_screen_draws_the_same_picture_twice...` (2 desenhos diferem às vezes, só no runner; causa desconhecida). Ao falhar, o log diz tela e pixels: ler `pixels differ`
- E37: a TA5 (`--ui-test`) e a TA6 (FlaUI) já cobrem parte; a `MainWindow` exige o `AppHost`, então o modo de dados falsos é o trabalho do E37
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040)
- Na estável, 6 interruptores vêm ligados (`OnByDefault` no `FeatureCatalog`); `diagnostics.markProblem` fica desligado
- Bloqueios: nenhum. Visão e objetivos: ADR 0065
- Ideia I16 (João, 2026-12-10): configurar a frequência (Hz) do monitor no perfil; só depois de todo o marco 0.2, pode vir antes do instalador (E4). Pede adendo aos ADRs 0050 e 0024 antes do código
- Pendências: `baseline.json` do PF4 (artefato `microbenchmarks` do `semanal.yml`) · D-CI-START-SEM-RESPOSTA e D-DIAG-SETTINGS-BOM (`problemas.log`)

## Último teste no PC
- 2026-12-09: `v0.1.0-rc.1` no AP4 (JR1 a JR4), tudo ok, 0 ERROR; issue #379 fechada por decisão do João. A `v0.1.0` é o mesmo commit (8b08e67)
- Teste só no tablet (AP4, adendo 2 do ADR 0053). Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar a proposta ADR 0050 (a 0060 foi aprovada) · DECISÃO · não bloqueia
- CQ1 · enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum; os registros do E18b vão junto no commit do E18c)

## Versões
- Estável: **`v0.1.0`** (2026-12-09, commit 8b08e67) · Candidata: (nenhuma) · Preview: (nenhuma)
- No GitHub só existe a `v0.1.0`: as versões e etiquetas preview e rc não estão mais lá. Números antigos continuam sem reuso (lista em `docs/releases/`)

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-09.md` traz o marco 0.1 inteiro
