# Estado do projeto
Última atualização: 2026-12-20 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Feito: DOC1, DOC2, DOC4, DOC9 e o adendo do Defender no ADR 0047 (#518)
- PV2, PR 1 (fechar sem travar, D-OVERLAY-FECHAR-TRAVA): mesclado (#519)
- Fluidez (D-OVERLAY-PAUSA-QUADROS, #520, `overlay.smoothWindow` desligado) medida no AP4: saída e tela sem jogo
  melhoram muito; a entrada com jogo quase não muda (causa ainda não provada); HDR e resolução sem falha
- PV2, PR 2 (achar o jogo ao segurar o combo, `overlay.prepareWhileHeld` desligado): mesclado (#521); AP4: pausa ~34 → ~17 ms
- PV2 decidido (João, 2026-12-20): investigar a entrada lenta com jogo (medir, depois corrigir); a 1ª vez da janela
  (~88 ms a mais, já dentro da meta) vai para o refino
- PV2, PR 3 (só registro, overlay#2006 diz quando os quadros atrasam): mesclado (#522)
- PV2 medido no AP4 (#522, 2026-12-20): entrada com jogo ~67/s nos dois modos, lenta por igual (não é tranco do app),
  mesmo com o jogo congelado. **Causa provada: FreeSync** (desligado: ~170/s com jogo). Novo: D-OVERLAY-FECHAR-JOGO-2O-A (1 vez)
- PV2 decidido (João, 2026-12-20, opção A): cobrir o jogo congelado com a foto dele (overlay opaco). Medido em programa
  separado com FreeSync: entrada ~79 → ~152/s (`problemas.log`)
- PV2, PR 4 (foto do jogo congelado sob o véu, `overlay.coverGame` desligado): em PR, falta o teste no AP4
  (FreeSync ligado, interruptor ligado × desligado, HDR, `picture-ms` e `open-ms`)
- Depois: adendos aos ADRs 0042, 0058 e 0025 e o ADR do tema; DOC3 e DOC6
- Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- PV2, relato do João: às vezes uma travada na entrada (1 vez); números no `problemas.log`
- Interruptores: 31, dos quais 19 vêm desligados; o estado de fábrica (PV0) se decide antes da `preview.8`
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)
- Bloqueios: nenhum

## Último teste no PC
- 2026-12-20 · `main` (#522) no AP4, JR1, `smoothWindow` desligada e ligada: 0 falhas; com FreeSync desligado: 1 falha
  (2º A do "Fechar o jogo?"); números no `problemas.log`
- 2026-12-20 · `main` (#520) no AP4, JR1, interruptor desligado e ligado: 0 falhas nas duas rodadas; números no `problemas.log`
- 2026-12-20 · `preview.7`, uso livre do João no celular: sem defeito aparente; a 1ª abertura do overlay com jogo ainda
  incomoda. Falta uso mais longo. Issues #508 e #516 fechadas
- 2026-12-20 · #514 no AP4 (JR1, 4 rodadas): 0 falhas. O JR2 segue sem prova do caso 15 (falta o menu dele no `jr-map.json`)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- PV0, PV8, PV9, PV10 e E18-CONTROLE · decisões da Fase 1 · DECISÃO · PV0 bloqueia a `preview.8`
- RV1, RV2, RV3 e RV5 · recomendações da revisão 40 (RV4 aceito: tema adiado) · DECISÃO · não bloqueia
- NB1 e NB4 · números de validação e uso do nome · DECISÃO · antes da `v0.2.0` pública
- SS0, ADR 0050 e limpeza pós-0.1 (LIMP) · assinatura, proposta a revisar e restos da limpeza · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-20.md` tem o texto inteiro até esta data (não ler na rotina)
