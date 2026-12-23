# Estado do projeto até 2026-12-22 (texto inteiro, antes de encurtar o ESTADO; não ler na rotina)
Última atualização: 2026-12-22 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 (#539 a #543), PV3, PV11, PV12 (#544 a #546), PV6 (#547), PV8 (#549) e PV0 (#550) mesclados; detalhes em `docs/historico/ESTADO-ate-2026-12-21.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV14 mesclado (#551): mouse, barra e tela preta só na transmissão do app que abre pelo porteiro; o Trigger manda
  `SUNSHINE_APP_NAME` e o app confere no `apps.json`. Falta o roteiro `docs/testes/pv14-sessao-so-no-playnite.md` no AP4
- PV0b mesclado (#552): tela Geral com Recursos (5 preferências), Recursos em teste (vazio, escondido) e Debug (2)
  (adendo do ADR 0039; `FeatureGroup` no `FeatureCatalog`)
- PV13 feito (#553 a #558): saem as chaves provadas (overlay, porteiro, Playnite, extensão 1.6.0); `Proven` fica vazio
- PV2 mesclado (#559): foto do overlay na resolução da tela (adendo 5 do ADR 0015); captura pela placa virou a I45
- PV10 mesclado (#560): item do perfil que falha no começo vira aviso na 1ª abertura do overlay (João escolheu A);
  sem interruptor. Posição corrigida (#561): aviso no topo da aba Início, em campo próprio
- PV9 mesclado (#562): cartões do canto superior direito opacos e maiores, com as letras do overlay (adendo 12 do ADR 0016)
- E18u e E18v mesclados (#563, #564): aba Controle do editor; combos só valem no Salvar (adendo E18 do ADR 0020)
- L1 sem exceções (#565); E18w (#566) fecha o E18: nenhum tamanho solto no `MainWindow.xaml`
- **Próximo:** E23, o que falta da cortina (Fase 1). Defeito novo: D-GERAL-TEXTO-CORTADO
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
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-21.md` tem o texto inteiro até esta data (não ler na rotina)
- #571 mesclado: o texto comprido de uma chave quebra a linha; a conferência das telas passou a ver esse corte
- #570 mesclado: na CI, a conferência das telas (galeria) não usa mais o `apt`, que travou 2 vezes; 90 s por tentativa

## Tirado do ESTADO depois (2026-12-22)
- #569 mesclado: retomar outro app do Sunshine não aplica mais o perfil do Playnite nem mostra a cortina
- #572 mesclado (E24d, parte 1): mais seis lojas no catálogo e na cortina (adendo do ADR 0057)
- #573 mesclado (E24d, parte 2; E24 fechado): cartão "Lojas de jogos" em Geral › Mais opções, no lugar da chave em "Recursos"
- 2026-12-20 · `main` (#523) no AP4, JR1, `coverGame` desligado e ligado: 0 falhas; números no `problemas.log`
- 2026-12-21 · #534 no celular: Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim
- E23f (#567) provado no AP2 em 2026-12-22: 2 de 2 fechamentos depois de retomar cobertos até o Playnite soltar o jogo
- I43 (#532 a #534) provado: "Encerrar sessão" sem jogo coberto pela cortina até o fim, no AP2 e no AP3 (2 de 2, 2026-12-22)
- 2026-12-22 · preview.8 no AP2, à mão: JR2, JR6 e JR1 (2 vezes), 2 retomadas, 0 ERROR; achou o mouse da retomada (#579)
- Retomada (#567, #579) provada no AP2 em 2026-12-22: mouse, barra e fundo voltam; 3 de 3 fechamentos cobertos até o fim

## Tirado do ESTADO depois do #583
- PV14 (#551) provado no AP2, no AP3 e no tablet, com a barra oculta nas trocas do overlay
- Sair do JR2 (administrador) por dentro do jogo: dado como solucionado pelo João em 2026-12-22; o roteiro do tablet não anota mais

## Linhas tiradas do ESTADO em 2026-12-23 (D-JOGO-ABRE-SOZINHO)
- **Queda de luz no meio da transmissão:** o app devolveu o PC sozinho ao religar (tela, HDR, FPS, barra, mouse e som)
- I41 (#527, #528): o mouse some e volta no fim, provado no AP2 e no AP3. A linha "Mouse" do overlay, no tablet
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- 2026-12-22 · `main` c265885 à mão no AP3 e no AP2: JR1 (2) e JR2 (3), 3 retomadas, 2 "Encerrar sessão" sem jogo, 0 ERROR;
  achou a barra que voltava na troca do overlay (#581)
