# Estado do projeto
Última atualização: 2026-12-08 · F-9 (histórico em `docs/historico/ESTADO-ate-2026-12-08.md`)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Ciclo: C1 em fase de teste; C2, C3, C5 e E48 (TA0 a TA7, catraca de cobertura) feitos e mesclados. Ciclo fecha por objetivo (ADR 0055); medição de cota por PR encerrada (adendo 3): cota só quando o João informar
- S-ADB (#337) e E48a a E48g (#338 a #344) feitos e mesclados; detalhes em `docs/historico/ESTADO-ate-2026-12-08.md`
- Q4 no AP4 (2026-12-08, Black Myth: Wukong, versão da `main`): passos 1 e 3 ok (mudo em <1 s; sai em ~1 s pelo combo e no fim da transmissão); passo 4 só no teste de unidade; passo 2 não provado (no Playnite, "Silenciar quando em segundo plano" estava desmarcado); **passo 5 falhou**: defeito D-MUDO-ARQUIVO-VELHO (`problemas.log`). Visto também: "Sair do Jogo" fecha o Playnite, mas o jogo fica aberto
- S-ADB3 feito (este PR): o teste no AP4 imita o uso real (abrir pela lista do Moonlight, controle ligado a sessão toda, navegar no Playnite pelo direcional, `pause` = Voltar, `resume` = Retornar ao Jogo, `stop` sem `force-stop`, `pcshot`); `docs/plano/s-adb-resultado.md`. Confirmado: "Sair do Jogo" fecha o Playnite, mas o jogo da Steam fica aberto (D-SAIR-JOGO-ABERTO, `problemas.log`)
- Decisão do João (2026-12-08, opção A): F-9 agora, antes da `preview.25`; D-SAIR-JOGO-ABERTO vira M31 no próximo ciclo (adendo ao ADR 0016 com Opus, fechar com pedido educado, interruptor desligado)
- F-9 (este PR): `playnite-game.json` deixado por um Playnite que já fechou não conta como jogo aberto (`PlayniteGameFileRule`; log "left over")
- **Próximo passo:** mesclar o F-9; depois S-ADB4 (log do Moonlight do tablet pelo `logcat`, decisão do João 2026-12-08); depois rodar o Q4 de novo pelo fluxo novo (S-ADB3), com a versão da `main`, antes da `preview.25`
- Visão e objetivos: ADR 0065 (escopo: adendo ao 0041)
- Bloqueios: nenhum. Diagnósticos de 2026-12-06 resolvidos (F-7, F-8; a provar no AP4)
- Interruptores novos, desligados: `overlay.freezeFirst`, `launcher.restartOpenPlaynite`, `audio.mutePlayniteDuringGame`, `diagnostics.markProblem`
- A resolver: a `preview.24` regravou o `settings.json` em v1 com 1 perfil às 19:11 de 08/12 (o app da `main` lê). RTSS 7.3.7 e .NET do Playnite na fonte oficial; a `preview.24` instalada não lê o `settings.json` v2 (0 perfil; a `preview.25` resolve)

## Último teste no PC
- Feito em 2026-12-06: o João confirmou todos os testes e fechou as issues #206, #224, #230 e #239. `preview.24`: porteiro, extensão 0.3.0 e transmissão sem aviso do Defender (só SmartScreen) ok; fechar o Playnite encerra a transmissão. Falta o resultado escrito do AP2
- Daqui em diante só teste no tablet (AP4, adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia. Índice: `docs/testes/INDICE.md`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0/SS1 · a SignPath Foundation recusou (2026-12-07: falta visibilidade pública); decidir o caminho de assinatura (reaplicar depois ou plano pago) · DECISÃO · não bloqueia; avisar se o WDSI `3845da77` sair de "In progress"; não restaurar a quarentena da `preview.22`
- A6 · revisar as propostas ADR 0050 e 0060 · DECISÃO · não bloqueia
- CQ1 · enviar `cota-semana.txt`, `cota-blocos.txt` e `relatorio-progresso.log` ao Copilot · AÇÃO · não bloqueia
- D-MUSICA-TELA · licença para abrir a issue do defeito no repositório do Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- (nenhum)

## Versões
- Estável: (nenhuma) · Candidata: (nenhuma) · Preview atual: `v0.1.0-preview.24` (2026-12-06, validada); próxima: `preview.25`
- Dependabot #241 (EventLog 11, major) aberto, só a pedido

## Histórico
`docs/historico/` (não ler na rotina): `ESTADO-ate-2026-12-08.md` traz a linha "Próxima tarefa" de C2 a TA7 e a lista de PRs
