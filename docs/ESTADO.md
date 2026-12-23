# Estado do projeto
Última atualização: 2026-12-22 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 e, da Fase 1, PV0, PV0b, PV2, PV3, PV6, PV8 a PV14 e E18 mesclados (#539 a #566); detalhes em
  `docs/historico/ESTADO-ate-2026-12-22.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- **Decisão do João (2026-12-22):** os comandos do Trigger vão só no atalho que abre o Playnite; sem eles, outro app do
  Sunshine não aciona o app. Noutro atalho é configuração errada, sem código para isso
- #568 mesclado (opção A do João): a janela que o jogo fechado deixa na frente não prende mais a cortina; nada é fechado.
  Não dá para provocar no aparelho: se acontecer, conferir `curtain#6308` no `app.log`
- **E23 fechado (#583):** no tablet, JR1 a JR4, 10 vezes cada, sem o Windows aparecer; teste completo, 69 de 70 casos (o outro era o
  roteiro, corrigido). Sair do JR2 por dentro do jogo: dado como solucionado pelo João
- **Achado sem correção:** D-OVERLAY-TRANCO-PLAYNITE: sobre o Playnite, o overlay para por até 1045 ms (6 de 9 aberturas à mão, 1 de 45
  no tablet; sobre jogo, 0 de 90). Passa do portão da `rc.1`
- Falta ver no tablet: lojas que fecham sozinhas (caso 11, só com a Steam fechada antes do teste) e o mouse no aviso do launcher
  (#580, `curtain#6304`)
- **Decisão do João (2026-12-22), `rc.1`:** vale o teste prolongado dele no Xbox (AP1), sem roteiro; depois dele, o teste completo
  automático, já com o roteiro ajustado
- **Próximo:** D-E2E-RESOLUCOES, neste ramo (resumo no `problemas.log`); depois o teste completo e o E6. Com o João transmitindo, não
  compilar, não dar push nem usar o tablet: pesa no PC e estraga o teste dele
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Microtravadas no celular ao abrir o overlay: medir com as estatísticas do Moonlight (sem ID; teste livre)
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- App de uso do João: `main` do #582 (preview.8 e #579 a #582), extensão 1.6.0; para voltar: `C:\Projetos\volta-preview.8`
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-22 · `main` 6c6d5db no AP4: cortina 40 de 40 voltas e teste completo (JR1 a JR6), 0 ERROR do app fora a resolução que o
  driver de vídeo recusa
- 2026-12-22 · `main` c265885 à mão no AP3 e no AP2: JR1 (2) e JR2 (3), 3 retomadas, 2 "Encerrar sessão" sem jogo, 0 ERROR;
  achou a barra que voltava na troca do overlay (#581)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- D-OVERLAY-TRANCO-PLAYNITE · investigar antes da `rc.1`? · DECISÃO · bloqueia a `rc.1`
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- Portão da `rc.1` no ROADMAP: o teste do João no AP1 conta como um dos dois testes completos (confirmar com ele)

## Histórico
`docs/historico/ESTADO-ate-2026-12-22.md` tem o texto inteiro até esta data (não ler na rotina)
