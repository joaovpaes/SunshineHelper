# Estado do projeto
Última atualização: 2026-12-21 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 mesclada (#539 a #543: CI1, CI2, EV1, EV2, EV6); detalhes em `docs/historico/ESTADO-ate-2026-12-21.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV3 mesclado (#544): os quadros lentos de Ajustes e Perfis (até ~1 s) são da troca de resolução ou HDR do Windows;
  a medição agora os separa
- PV11 mesclado (#545): o app confere ViGEmBus, `gamepad_driver = vigembus` e `gamepad = x360` a cada 30 s e avisa
  na bandeja e no Painel; a conferência entra no `relatorio-sessao.md` e no pacote. Só detecta (P8), sem interruptor
- PV12 mesclado (#546, só documentação): a "tela cheia que fecha e abre" é o modo janela fechando pelo porteiro
  (adendo 10 do ADR 0062); nada a corrigir
- PV6 (PR aberto, só documentação): de 13 a 21/12 a extensão gravou 301 avisos de início e o app recebeu os 301, dia a
  dia; nenhum se perdeu. Fecha E23-AVISO-INICIO
- **Próximo:** os demais da Fase 1 esperam decisão do João (PV0, PV2, PV8 a PV10)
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
- 2026-12-21 · `main` (#543) e experiência, bloco `lista` no AP4: 7 de 8; 10b falhou (D-E2E-ATALHO-LINHA)
- 2026-12-21 · #534 no celular: Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim
- 2026-12-20 · `main` (#523) no AP4, JR1, `coverGame` desligado e ligado: 0 falhas; números no `problemas.log`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- PV0, PV8, PV9, PV10 e E18 (aba Controle do editor) · decisões da Fase 1 · DECISÃO · PV0 bloqueia a `preview.8`
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- Fechamento do #546 e do PV6 (`ROADMAP.md`, `diario.log`, este arquivo): levados no PR do PV6

## Histórico
`docs/historico/ESTADO-ate-2026-12-21.md` tem o texto inteiro até esta data (não ler na rotina)
