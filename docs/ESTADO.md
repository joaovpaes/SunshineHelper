# Estado do projeto
Última atualização: 2026-12-24 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- **Próximo: FL3** (o overlay para até 1 s sobre o Playnite; plano, etapa 4): primeiro provar a causa, com Opus
- **FL2 feita:** a imagem do jogo fica na troca de resolução e em "Restaurar agora"; falta a prova no tablet (caso 08)
- **Toque durante uma parada do overlay** conta certo (D-OVERLAY-TOQUE-NA-PARADA)
- **REF2 e REF5 feitos:** overlay e `AppHost` por assunto. Provas: `comparador-ref4.zip`, `separador-ref5.zip` e `provas-ref10.zip`, em `docs/plano/briefings/`
- **REF3 e REF4 feitos:** erro pego deixa o motivo no log (`orchestrator#1011` a `#1015`; `[9010]` em tarefa, relógio e laço) e o app segue; a espera
  do foco saiu da linha da tela
- **Linha de base do Refino:** abaixo. Cópia em `docs/plano/briefings/linha-de-base-refino-2026-12-23`, fora do git
- **Plano até a `rc.1`, aceito pelo João em 2026-12-23:** `docs/plano/plano-2026-12-23.md` (causa, prova, código e decisões de cada etapa)
- **Ordem:** FL3 e FL4 (fluidez) → CE1 a CE5 (controle do estado) → E6 → `rc.1`
- **Do CE1 ao CE5, a regra passa pelo João antes do código**, uma por vez (mudam ADR)
- **O app publicado são dois arquivos** (`SunshineHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- Marco 0.2 · Transições: Fase 0 e Fase 1 mescladas, menos o E23 (falta o CE2) e o E6
- O teste longo do João no celular (2026-12-23) vale pelo do Xbox. Provou o #580, o #581 e o #585; achou 6 defeitos, todos no plano
- **Decisão do João (2026-12-22):** os comandos do Trigger vão só no atalho que abre o Playnite; noutro atalho é configuração errada, sem
  código para isso
- #568: se a janela que um jogo fechado deixa na frente prender a cortina, conferir `curtain#6308` no `app.log`
- App de uso do João: `main` do #587, extensão 1.6.0; para voltar: `C:\Projetos\volta-main-92be585`
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-23 · **linha de base**, teste completo no AP4, código do app igual ao da `main` a818cdf: 72 de 72 casos em 1h26. Overlay em jogo comum: 1ª
  abertura 70 ms, seguintes 69 ms (medianas). 26 quadros acima de 100 ms, 19 deles em duas aberturas sem jogo
- 2026-12-23 · #587 no AP4: overlay a 172 quadros por segundo com o limite em 60
- 2026-12-23 · #584 no AP4, app `main` 92be585: lista, JR2 e JR6, 29 de 29 casos (5 resoluções, 4 limites de quadros, HDR). O caso do Playnite atrás do jogo não serviu e saiu (D-E2E-ACORDAR-PLAYNITE)
- 2026-12-23 · `main` 92be585 no celular, uso livre do João: 10 transmissões, 18 inícios de jogo, 0 ERROR
- 2026-12-22 · `main` 6c6d5db no AP4: cortina 40 de 40 voltas e teste completo (JR1 a JR6)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-23.md` tem o texto inteiro até esta data (não ler na rotina)
