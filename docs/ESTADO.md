# Estado do projeto
Última atualização: 2026-12-22 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- Fase 0 e, da Fase 1, PV0, PV0b, PV2, PV3, PV6, PV8 a PV14 e E18 mesclados (#539 a #566); detalhes em
  `docs/historico/ESTADO-ate-2026-12-22.md`
- `ideias.log` só com ideias não implantadas (João); as feitas, em `docs/historico/ideias-feitas.log`
- PV14 (#551) provado no AP2 e no AP3, menos trocar resolução, HDR ou FPS com a barra oculta: corrigido no #581, falta ver no
  app (passo 2 de `docs/testes/pv14-sessao-so-no-playnite.md`)
- **Decisão do João (2026-12-22):** os comandos do Trigger vão só no atalho que abre o Playnite; sem eles, outro app do
  Sunshine não aciona o app. Noutro atalho é configuração errada, sem código para isso
- Retomada (#567, #579) provada no AP2 em 2026-12-22: mouse, barra e fundo voltam; 3 de 3 fechamentos cobertos até o fim
- #568 mesclado (opção A do João): a janela que o jogo fechado deixa na frente não prende mais a cortina; nada é fechado.
  Não dá para provocar no aparelho: se acontecer, conferir `curtain#6308` no `app.log`
- **Falta no E23:** a prova do ADR 0034 (`docs/testes/e23-prova-da-cortina.md`): 5 voltas à mão de 40 (JR1 e JR2), 0 falhas;
  o João decide quantas bastam. O teste automático do tablet está **suspenso** (João) até ser reformulado: não pedir nem rodar
- **Roteiro manual vai para a tela do tablet:** `python tools/roteiro_tablet.py <id>` (skill `sh-roteiro-teste`)
- Mouse no aviso do launcher (#580): falta um aviso acontecer no aparelho (`curtain#6304` no `app.log`)
- **E24 fechado** (#572, #573): mais seis lojas e o cartão "Lojas de jogos"
- **Próximo:** a prova do E23 (acima) e o E6 (rotina da próxima versão)
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Microtravadas no celular ao abrir o overlay: medir com as estatísticas do Moonlight (sem ID; teste livre)
- I41 (#527, #528): o mouse some e volta no fim, provado no AP2 e no AP3. Falta usar a linha "Mouse" do overlay
- I42 testado no Fire TV (`overlay.createProfile` desligado)
- App de uso do João: `main` c265885 (preview.8, #579 e #580), extensão 1.6.0; para voltar: `C:\Projetos\volta-preview.8`
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-22 · `main` c265885 à mão no AP3 e no AP2: JR1 (2) e JR2 (3), 3 retomadas, 2 "Encerrar sessão" sem jogo, 0 ERROR;
  achou a barra que voltava na troca do overlay (#581)
- 2026-12-21 · `main` (#543) e experiência, bloco `lista` no AP4: 7 de 8; 10b falhou (D-E2E-ATALHO-LINHA)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- E23 · quantas voltas bastam para a prova da cortina · DECISÃO · bloqueia fechar o E23
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-22.md` tem o texto inteiro até esta data (não ler na rotina)
