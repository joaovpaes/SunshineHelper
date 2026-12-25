# Estado do projeto
Última atualização: 2026-12-25 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- **Próximo: portão da `v0.2.0-rc.1`** (ROADMAP): dois testes completos seguidos no AP4 (com autorização do João) → notas, com o guia
  `docs/preview-como-usar.md` conferido por inteiro → issue de teste → "pode publicar"
- **E6 feita:** `checar_publicacao.py` diz se o auxiliar de administrador precisa de nova prova e se o Defender alertou; o pacote confere a assinatura.
  Para a `rc.1`: auxiliar igual ao da `preview.8` e nenhum alerta
- **Controle do estado fechado (CE1 a CE5):** provado no AP4 em 2026-12-25, com os 5 interruptores **ligados** de fábrica e fora da tela Geral (PV0):
  `closeGame.endStuck` (ADR 0016), `transitions.curtainExit` (0034), `closeGame.endLeftovers` (0068), `overlay.endOpenedBefore` (0021) e
  `overlay.desktopMode` (0070). No Xbox, só sentir o "Enter Mouse Mode" do modo desktop
- **REF2 e REF5 feitos:** overlay e `AppHost` por assunto. Provas: `comparador-ref4.zip`, `separador-ref5.zip` e `provas-ref10.zip`, em `docs/plano/briefings/`
- **Plano até a `rc.1`, aceito pelo João em 2026-12-23:** `docs/plano/plano-2026-12-23.md` (causa, prova, código e decisões de cada etapa)
- **O app publicado são dois arquivos** (`SunshineHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- App de uso do João: `main` f22289dc, extensão 1.6.0, com os 5 interruptores do CE ligados no arquivo dele; para voltar: `C:\Projetos\volta-1f33c52c`
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-25 · versão instalada (`main` f22289dc) no AP4, todos os blocos do CE: `saida`, `encerrar`, `desktop`, `preso` (novo, CE1) e `antes` (novo,
  CE4): 0 falhas, 0 ERROR. Lojas e programas de teste, sem loja de verdade. Provas em `provas-ce1-a-ce5-tablet.zip` (briefings)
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
