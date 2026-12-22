# Estado do projeto
Última atualização: 2026-12-22 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 e, da Fase 1, PV0, PV0b, PV2, PV3, PV6, PV8 a PV14 e E18 mesclados (#539 a #566); detalhes em
  `docs/historico/ESTADO-ate-2026-12-22.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV14 (#551): falta o roteiro `docs/testes/pv14-sessao-so-no-playnite.md` no AP4, só com o Playnite
- **Decisão do João (2026-12-22):** os comandos do Trigger vão só no atalho que abre o Playnite; sem eles, outro app do
  Sunshine não aciona o app. Noutro atalho é configuração errada, sem código para isso
- E23f mesclado (#567): fechar o jogo depois de pausar e retomar mantém a cortina até o Playnite soltar o jogo. Conferir no
  próximo teste completo do AP4 (caso 09) e só então fechar o D-CORTINA-FECHAR-APOS-RETOMADA
- #568 mesclado (opção A do João): a janela que o jogo fechado deixa na frente não prende mais a cortina; nada é fechado.
  Não dá para provocar no aparelho: se acontecer, conferir `curtain#6308` no `app.log`
- #569 mesclado: retomar outro app do Sunshine não aplica mais o perfil do Playnite nem mostra a cortina
- **Falta no E23:** a prova do ADR 0034, à mão, pelo João: `docs/testes/e23-prova-da-cortina.md`. O teste automático do
  tablet está **suspenso** (João, 2026-12-22) até ser reformulado: não pedir nem rodar
- #572 mesclado (E24d, parte 1): mais seis lojas no catálogo e na cortina (adendo do ADR 0057)
- #573 mesclado (E24d, parte 2; **E24 fechado**): cartão "Lojas de jogos" em Geral › Mais opções, no lugar da chave em "Recursos"
- **Próximo:** a prova do E23 (acima) e o E6 (rotina da próxima versão)
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Microtravadas no celular ao abrir o overlay: medir com as estatísticas do Moonlight (sem ID; teste livre)
- I41 mesclado (#527, #528; `transitions.hideCursor` desligado). **Falta o teste no aparelho:** o mouse some, a linha
  "Mouse" mostra e esconde, e ele volta no fim
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- I43 mesclado (#532 a #534; `overlay.endSession` desligado) e testado no celular. Falta ver no uso: encerrar **sem jogo**
  com a cortina
- App de uso do João: `v0.2.0-preview.8`, extensão 1.6.0 e auxiliar atualizados (2026-12-22); sem cópia para voltar
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-21 · `main` (#543) e experiência, bloco `lista` no AP4: 7 de 8; 10b falhou (D-E2E-ATALHO-LINHA)
- 2026-12-21 · #534 no celular: Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim
- 2026-12-20 · `main` (#523) no AP4, JR1, `coverGame` desligado e ligado: 0 falhas; números no `problemas.log`

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- E23 · prova da cortina à mão (`docs/testes/e23-prova-da-cortina.md`) · TESTE · bloqueia fechar o E23
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-22.md` tem o texto inteiro até esta data (não ler na rotina)
