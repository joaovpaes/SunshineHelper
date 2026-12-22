# Estado do projeto
Última atualização: 2026-12-22 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 (#539 a #543), PV3, PV11, PV12 (#544 a #546) e PV6 (#547) mesclados; detalhes em `docs/historico/ESTADO-ate-2026-12-21.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV8 (#549) e PV0 (#550) mesclados; detalhes no histórico
- PV14 mesclado (#551): mouse, barra e tela preta só na transmissão do app que abre pelo porteiro; o Trigger manda
  `SUNSHINE_APP_NAME` e o app confere no `apps.json`. Falta o roteiro `docs/testes/pv14-sessao-so-no-playnite.md` no AP4
- PV0b mesclado (#552): tela Geral com Recursos (5 preferências), Recursos em teste (vazio, escondido) e Debug (2); as chaves
  provadas saem da tela até o PV13 (adendo do ADR 0039; `FeatureGroup` no `FeatureCatalog`)
- PV13a (#553), PV13b (#554) e PV13c (#555) mesclados: saem 15 chaves do overlay; o jogo sempre congela antes do overlay
- PV13d mesclado (#556): saem 6 chaves do porteiro e do Playnite no app; o porteiro não lê mais o `settings.json`
- PV13e mesclado (#557): extensão 1.6.0 sem ler o `settings.json`; saem 3 chaves da extensão (adendo do ADR 0035)
- PV13f mesclado (#558, PV13 feito): nenhuma chave "provada" sobra (o grupo `Proven` fica vazio para os próximos)
- PV2 mesclado (#559): foto do overlay na resolução da tela (adendo 5 do ADR 0015); captura pela placa virou a I45
- PV10 (PR deste ramo): item do perfil que falha no começo vira aviso na 1ª abertura do overlay (João escolheu A);
  sem interruptor (só texto na linha de aviso que já existe)
- **Próximo:** PV9 (decisão do João)
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Microtravadas no celular ao abrir o overlay: medir com as estatísticas do Moonlight (sem ID; teste livre)
- I41 mesclado (#527, #528; `transitions.hideCursor` desligado). **Falta o teste no aparelho:** o mouse some, a linha
  "Mouse" mostra e esconde, e ele volta no fim
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- I43 mesclado (#532 a #534; `overlay.endSession` desligado) e testado no celular. Falta ver no uso: encerrar **sem jogo**
  com a cortina e a linha apagada no app Desktop
- App de uso do João: build do #534; para voltar, pasta `volta-pr533` (app, porteiro e settings.json)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-21 · `main` (#543) e experiência, bloco `lista` no AP4: 7 de 8; 10b falhou (D-E2E-ATALHO-LINHA)
- 2026-12-21 · #534 no celular: Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim
- 2026-12-20 · `main` (#523) no AP4, JR1, `coverGame` desligado e ligado: 0 falhas; números no `problemas.log`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- PV9 e E18 (aba Controle do editor) · decisões da Fase 1 · DECISÃO · não bloqueia
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-21.md` tem o texto inteiro até esta data (não ler na rotina)
