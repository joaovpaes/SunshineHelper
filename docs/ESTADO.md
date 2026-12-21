# Estado do projeto
Última atualização: 2026-12-21 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- CI1 mesclado (#539): teste instável roda no job `quarentena`, que não trava PR; contagem em `python tools/quarentena.py contar`
- CI2 mesclado (#540): falha na CI deixa o artefato `evidencias`, e teste travado é encerrado e aparece pelo nome
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- EV1 mesclado (#541): cada teste no tablet deixa `results.json` e uma pasta por caso (`docs/regras/testes-automatizados.md`)
- EV2 mesclado (#542): cada execução no tablet deixa `summary.md` (até 3 KB) com falhas novas, persistentes e consertadas
- EV6 mesclado (#543), fecha a Fase 0: `summary.md` e `results.json` com a abertura do overlay (1ª e seguintes, comum e administrador,
  mediana e p95) e os quadros > 100 ms por tela; o app escreve a linha `frames by screen` ao fechar o overlay
- PV3 (PR deste ramo): medido no tablet; os quadros lentos de Ajustes e Perfis (até ~1 s) só caem na troca de resolução
  ou HDR, e tirar a troca da linha do overlay não mudou nada: é do Windows. A medição agora os separa
- **Próximo:** PV11
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- PV2 (abertura do overlay com jogo): PRs #519 a #525 mesclados. Decisão pendente: foto reduzida em 4K (custo de 63 a
  94 ms) ou seguir para a I40. Microtravadas no celular: medir com as estatísticas do Moonlight
- I41 mesclado (#527, #528; `transitions.hideCursor` desligado). **Falta o teste no aparelho:** o mouse some, a linha
  "Mouse" mostra e esconde, e ele volta no fim
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- I43 mesclado (#532 a #534; `overlay.endSession` desligado) e testado no celular. Falta ver no uso: encerrar **sem jogo**
  com a cortina e a linha apagada no app Desktop
- PV0: 34 interruptores, 22 desligados; o estado de fábrica se decide antes da `preview.8`. `overlay.endSession` pede
  `launcher.clearPlayniteSafeStart` ligado; `overlay.coverGame` fica atrás do interruptor (João, 2026-12-20)
- App de uso do João: build do #534; para voltar, pasta `volta-pr533` (app, porteiro e settings.json)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-21 · `main` (#543) e experiência, bloco `lista` no AP4: 7 de 8; 10b (Win+D) falhou nas duas, a investigar
- 2026-12-21 · #534 no celular: Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim
- 2026-12-20 · `main` (#523) no AP4, JR1, `coverGame` desligado e ligado: 0 falhas; números no `problemas.log`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- PV0, PV8, PV9, PV10 e E18 (aba Controle do editor) · decisões da Fase 1 · DECISÃO · PV0 bloqueia a `preview.8`
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-21.md` tem o texto inteiro até esta data (não ler na rotina)
