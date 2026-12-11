# Estado do projeto
Última atualização: 2026-12-11 · **`v0.1.0` estável publicada**; marco 0.2 em andamento

## Agora
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`. Visão e objetivos: ADR 0065. Bloqueios: nenhum
- Ciclo (decisão do João, 2026-12-10, opção D): **design primeiro**. UX-S1, S1, S2, E37 e E18a a E18o feitos (#383 a #402; detalhe no `diario.log` e em `docs/historico/ESTADO-ate-2026-12-11.md`). Overlay (E19) e cortina no ciclo seguinte; S3 e S8 antes do Bloco B
- **Regra do João (2026-12-10):** o PDF do protótipo é o objetivo, sem inferir design (CLAUDE.md, Interface). Comparação: `docs/plano/briefings/comparacao/` (local)
- **Feito:** E19c-1 (#405, mesclado): "Voltar ao Playnite" descongela só o Playnite e o traz à frente, o jogo segue congelado (ADR 0021, adendo 8; interruptor `overlay.backToPlaynite`, desligado). Plano aprovado (decisão A do João, 2026-12-11). **Próximo (ramo `ui/e19c2-fechar-o-jogo` já criado, só com os registros do #405):** E19c-2 "Fechar o jogo": pergunta no overlay (como na aba Janelas), A descongela só o jogo, fecha o overlay e pede para fechar (como o X) aquele processo; resultado no aviso da tela 33; escolher de novo encerra à força; mesmas proteções do combo e tarefa de administrador; funciona com o combo desligado em Geral; interruptor próprio; adendo no ADR 0016. Depois: conferir o aviso do combo contra a tela 33 e a cortina. Falta do E18: os 4 ícones de estado da bandeja (`C:\Projetos\plano\icone\tray\`) e, dependentes de função nova, cortina, monitor virtual e as 5 abas do editor. Ícones de "Restaurar" e do Playnite ainda não estão na tabela (provisório: Home)
- **Só depois da interface completa (João, 2026-12-11):** I19, I20 e D-OVERLAY-PLAYNITE-ENTRADA (primeiro um teste automatizado que reproduza). I16 (Hz no perfil) só depois do 0.2, com adendo aos ADRs 0050 e 0024
- CI instável: `OverlayRenderingTests...draws_the_same_picture_twice` (E18a, ler `pixels differ`), D-CI-START-SEM-RESPOSTA e D-CI-SMOKE-FATAL-20S (`problemas.log`)
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040); na estável, 6 interruptores ligados (`OnByDefault`), `diagnostics.markProblem` desligado
- Pendências: `baseline.json` do PF4 · D-DIAG-SETTINGS-BOM
## Último teste no PC
- 2026-12-09: `v0.1.0-rc.1` no AP4 (JR1 a JR4), tudo ok, 0 ERROR; issue #379 fechada por decisão do João. A `v0.1.0` é o mesmo commit (8b08e67)
- Teste só no tablet (AP4, adendo 2 do ADR 0053). Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar a proposta ADR 0050 (a 0060 foi aprovada) · DECISÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia
- LIMP · decisões da limpeza pós-v0.1 (tabela no corpo do PR): exemplo de jogo no texto de UI, teste instável A/B, E48 A/B, interruptores ligados, spikes do S1 · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum; os registros do E18b vão junto no commit do E18c)

## Versões
- Estável: **`v0.1.0`** (2026-12-09, commit 8b08e67) · Candidata: (nenhuma) · Preview: (nenhuma)
- No GitHub só existe a `v0.1.0`: as versões e etiquetas preview e rc não estão mais lá. Números antigos continuam sem reuso (lista em `docs/releases/`)

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-09.md` traz o marco 0.1 inteiro
