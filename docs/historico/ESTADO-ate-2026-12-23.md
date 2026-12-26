# Estado do projeto até 2026-12-23 (texto inteiro, antes do plano do teste longo; não ler na rotina)
Última atualização: 2026-12-23 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 e, da Fase 1, PV0, PV0b, PV2, PV3, PV6, PV8 a PV14 e E18 mesclados (#539 a #566); detalhes em
  `docs/historico/ESTADO-ate-2026-12-22.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV14 (#551) provado no AP2, no AP3 e no tablet, com a barra oculta nas trocas do overlay
- **Decisão do João (2026-12-22):** os comandos do Trigger vão só no atalho que abre o Playnite; sem eles, outro app do
  Sunshine não aciona o app. Noutro atalho é configuração errada, sem código para isso
- #568 mesclado (opção A do João): a janela que o jogo fechado deixa na frente não prende mais a cortina; nada é fechado.
  Não dá para provocar no aparelho: se acontecer, conferir `curtain#6308` no `app.log`
- **E23 provado no tablet (2026-12-22, #583):** JR1 a JR4, 10 vezes cada, 0 falhas, sem o Windows aparecer. O teste completo passou em
  69 de 70 casos, em duas partes (a luz caiu no meio); o outro era defeito do roteiro, corrigido e provado
- **Achado sem correção:** D-OVERLAY-TRANCO-PLAYNITE: sobre o Playnite, o overlay para por até 1045 ms (6 de 9 aberturas à mão, 1 de 45
  no tablet; sobre jogo, 0 de 90). Passa do portão da `rc.1`
- Sem prova: sair do JR2 por dentro do jogo (administrador); falta o menu dele no `jr-map.json`
- Mouse no aviso do launcher (#580): falta um aviso acontecer no aparelho (`curtain#6304` no `app.log`)
- **D-JOGO-ABRE-SOZINHO (bloqueante, Xbox, 2026-12-23):** atrás do jogo, uma janela do Playnite o acordava e os botões abriam
  outro jogo. Corrigido: com jogo aberto, o Playnite só ouve o controle quando está na frente (ADR 0035). Falta ver no Xbox
- **Decisão do João, `rc.1`:** vale o teste prolongado dele no Xbox, sem roteiro; depois ele pede o completo no tablet
- **Próximo:** instalar a `main` com a correção e o João refaz o teste; retomar o #584 (roteiro, rascunho), com um caso para este
  defeito, e o teste completo; depois o E6. Com o João transmitindo, não compilar, não dar push nem usar o tablet
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Microtravadas no celular ao abrir o overlay: medir com as estatísticas do Moonlight (teste livre)
- App de uso do João: `main` do #582 (preview.8 e #579 a #582), extensão 1.6.0; para voltar: `C:\Projetos\volta-preview.8`
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-22 · `main` 6c6d5db no AP4: cortina 40 de 40 voltas e teste completo (JR1 a JR6), 0 ERROR do app fora a resolução que o
  driver de vídeo recusa

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- D-OVERLAY-TRANCO-PLAYNITE · investigar antes da `rc.1`? · DECISÃO · bloqueia a `rc.1`
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-22.md` tem o texto inteiro até esta data (não ler na rotina)

## Movido em 2026-12-24
- **REF3 e REF4 feitos:** erro pego deixa o motivo no log (`orchestrator#1011` a `#1015`; `[9010]` em tarefa, relógio e laço) e o app segue; a espera
  do foco saiu da linha da tela
- **FL2 a FL4 feitas:** imagem do jogo na troca de resolução, relógio do overlay (`StreamTimer`) e quadros próprios (`ScreenPacedMove`) (saiu do ESTADO em 2026-12-25)
- (movida em 2026-12-25) **Linha de base do Refino:** cópia em `docs/plano/briefings/linha-de-base-refino-2026-12-23`, fora do git
- (movidas em 2026-12-25) O teste longo do João no celular (2026-12-23) vale pelo do Xbox. Provou o #580, o #581 e o #585; achou 6 defeitos, todos no plano
- 2026-12-23 · #587 no AP4: overlay a 172 quadros por segundo com o limite em 60
- 2026-12-23 · `main` 92be585 no celular, uso livre do João: 10 transmissões, 18 inícios de jogo, 0 ERROR
- (movida em 2026-12-25) 2026-12-24 · medição no AP4 com o JR5 (FL2, FL3 e FL4): 0 falhas; provas em `provas-fl3.zip` e `provas-fl4.zip` (briefings)
- (movida em 2026-12-26) **REF2 e REF5 feitos:** overlay e `AppHost` por assunto. Provas: `comparador-ref4.zip`, `separador-ref5.zip` e `provas-ref10.zip`, em `docs/plano/briefings/`
- (movida em 2026-12-26) 2026-12-23 · **linha de base**, teste completo no AP4, código do app igual ao da `main` a818cdf: 72 de 72 casos em 1h26. Overlay em jogo comum: 1ª abertura 70 ms, seguintes 69 ms (medianas). 26 quadros acima de 100 ms, 19 deles em duas aberturas sem jogo
