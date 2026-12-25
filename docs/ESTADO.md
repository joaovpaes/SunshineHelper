# Estado do projeto
Última atualização: 2026-12-25 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- **Próximo: E6 → `rc.1`** (portão no ROADMAP). O controle do estado (CE1 a CE5) está todo na `main`, com os 5 interruptores desligados
- **CE5 provado no AP4, desligado** (`overlay.desktopMode`; ADR 0070): modo desktop na aba Problema, com cartão clicável. Falta no Xbox o "Enter Mouse Mode"
- **CE4 feito, desligado** (`overlay.endOpenedBefore`; ADR 0021, adendo 9): o Y encerra programa aberto antes, com pergunta. Falta no aparelho
- **CE3 provado no AP4, desligado** (`closeGame.endLeftovers`; ADR 0068, adendo CE3): o app fecha o que segura a transmissão, também ao sair pelo Playnite
- **CE2 provado no AP4, desligado** (`transitions.curtainExit`; ADR 0034, adendo CE2): saída no B aos 15 s e depois da loja; capa na retomada
- **CE1 feito, desligado** (`closeGame.endStuck`; ADR 0016, adendo 14): sem janela há 45 s, encerra; com janela aos 15 s, a cortina pergunta. Falta no aparelho
- **REF2 e REF5 feitos:** overlay e `AppHost` por assunto. Provas: `comparador-ref4.zip`, `separador-ref5.zip` e `provas-ref10.zip`, em `docs/plano/briefings/`
- **Plano até a `rc.1`, aceito pelo João em 2026-12-23:** `docs/plano/plano-2026-12-23.md` (causa, prova, código e decisões de cada etapa)
- **O app publicado são dois arquivos** (`SunshineHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- App de uso do João: `main` 1f33c52c (sem o CE5), extensão 1.6.0, com os interruptores CE1 a CE4 ligados (ele pediu para deixar); para voltar:
  `C:\Projetos\volta-fb267d1`. Roteiro pronto: `docs/testes/ce-novidades-xbox.md`
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-25 · CE5b no AP4, blocos `desktop` (58 conferências) e `desktop-JR1`/`JR2` (@@): 0 falhas, 0 ERROR. Achou e corrigiu 1 defeito (Playnite
  minimizado na retomada). Provas em `provas-ce5-tablet.zip` (briefings)
- 2026-12-25 · `main` 5ca75a55 no AP4, blocos `encerrar` (5 de 5) e `saida` (3 de 3; na 1ª rodada o tablet não desbloqueou). Loja e
  programa de teste, sem loja de verdade. Provas em `provas-ce2-ce3-tablet.zip` (briefings)
- 2026-12-24 · medição no AP4 com o JR5 (FL2, FL3 e FL4): 0 falhas; provas em `provas-fl3.zip` e `provas-fl4.zip` (briefings). Falta no aparelho: a
  versão final do FL4 e "Encerrar sessão"
- 2026-12-23 · **linha de base**, teste completo no AP4, código do app igual ao da `main` a818cdf: 72 de 72 casos em 1h26. Overlay em jogo comum: 1ª
  abertura 70 ms, seguintes 69 ms (medianas). 26 quadros acima de 100 ms, 19 deles em duas aberturas sem jogo

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-23.md` tem o texto inteiro até esta data (não ler na rotina)
