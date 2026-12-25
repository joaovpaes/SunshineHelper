# Estado do projeto
Última atualização: 2026-12-25 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- **Próximo: CE5** (modo desktop, só para corrigir erros): a regra e a tela vão ao João antes (plano)
- **CE4 feito, desligado** (`overlay.endOpenedBefore`; ADR 0021, adendo 9): o Y da aba Janelas encerra programa aberto antes, com pergunta. Falta no aparelho
- **CE3 provado no AP4, desligado** (`closeGame.endLeftovers`; ADR 0068, adendo CE3): o app fecha o que segura a transmissão, também ao sair pelo Playnite
- **CE2 provado no AP4, desligado** (`transitions.curtainExit`; ADR 0034, adendo CE2): saída no B aos 15 s e depois da loja; capa na retomada
- **CE1 feito, desligado** (`closeGame.endStuck`; ADR 0016, adendo 14): sem janela há 45 s, encerra; com janela aos 15 s, a cortina pergunta. Falta no aparelho
- **REF2 e REF5 feitos:** overlay e `AppHost` por assunto. Provas: `comparador-ref4.zip`, `separador-ref5.zip` e `provas-ref10.zip`, em `docs/plano/briefings/`
- **Linha de base do Refino:** abaixo. Cópia em `docs/plano/briefings/linha-de-base-refino-2026-12-23`, fora do git
- **Plano até a `rc.1`, aceito pelo João em 2026-12-23:** `docs/plano/plano-2026-12-23.md` (causa, prova, código e decisões de cada etapa)
- **Ordem:** CE5 (controle do estado) → E6 → `rc.1`. No CE5, a regra passa pelo João antes do código (muda ADR)
- **O app publicado são dois arquivos** (`SunshineHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- Marco 0.2 · Transições: Fase 0 e Fase 1 mescladas, menos o E6
- O teste longo do João no celular (2026-12-23) vale pelo do Xbox. Provou o #580, o #581 e o #585; achou 6 defeitos, todos no plano
- App de uso do João: `main` do #587, extensão 1.6.0; para voltar: `C:\Projetos\volta-main-92be585`
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-25 · `main` 5ca75a55 no AP4, blocos `encerrar` (5 de 5) e `saida` (3 de 3; na 1ª rodada o tablet não desbloqueou). Loja e
  programa de teste, sem loja de verdade. Provas em `provas-ce2-ce3-tablet.zip` (briefings)
- 2026-12-24 · medição no AP4 com o JR5 (FL2, FL3 e FL4): 0 falhas; provas em `provas-fl3.zip` e `provas-fl4.zip` (briefings). Falta no aparelho: a
  versão final do FL4 e "Encerrar sessão"
- 2026-12-23 · **linha de base**, teste completo no AP4, código do app igual ao da `main` a818cdf: 72 de 72 casos em 1h26. Overlay em jogo comum: 1ª
  abertura 70 ms, seguintes 69 ms (medianas). 26 quadros acima de 100 ms, 19 deles em duas aberturas sem jogo
- 2026-12-23 · #587 no AP4: overlay a 172 quadros por segundo com o limite em 60
- 2026-12-23 · `main` 92be585 no celular, uso livre do João: 10 transmissões, 18 inícios de jogo, 0 ERROR

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-23.md` tem o texto inteiro até esta data (não ler na rotina)
