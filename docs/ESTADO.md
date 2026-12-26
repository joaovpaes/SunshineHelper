# Estado do projeto
Última atualização: 2026-12-26 · estável `v0.1.0` · preview `v0.2.0-preview.8` (teste: #575)

## Agora
- **Próximo: provar as correções #638 e #639 (na `main` e no PC do João):** 1) ele clica em **Atualizar** (Geral › Jogos que rodam como
  administrador); 2) `tablet_e2e.ps1 -Only copia-JR2` (4 min) na 1ª transmissão do dia, a partir de 27/12 à 0h, sem ninguém abrir o
  Playnite antes; 3) os dois testes completos de novo, com autorização; 4) issue "Teste da v0.2.0-rc.1" (rascunho:
  `docs/plano/briefings/issue-teste-rc1.md`) → `checar_publicacao.py` → "pode promover" (ADR 0040)
- **Portão da `v0.2.0-rc.1` (#637), a refazer nos testes completos:** notas, guia e README conferidos; nenhum teste em quarentena.
  Exceção aceita pelo João (2026-12-26): um quadro de 358 ms no 2º teste (limite 250)
- **Adiados para depois da `v0.2.0` (João), avisados nas notas e no guia:** D-MODO-JANELA-NAO-VOLTA-NO-SAIR e D-OVERLAY-TRANCO-PLAYNITE
- **E6 feita:** `checar_publicacao.py` diz se o auxiliar de administrador precisa de nova prova e se o Defender alertou; o pacote confere a assinatura.
  Para a `rc.1`: o auxiliar **mudou** (ADR 0017, seção 9), então a issue leva a caixa da prova nova; nenhum alerta
- **Controle do estado fechado (CE1 a CE5):** provado no AP4 em 2026-12-25, com os 5 interruptores **ligados** de fábrica e fora da tela Geral (PV0):
  `closeGame.endStuck` (ADR 0016), `transitions.curtainExit` (0034), `closeGame.endLeftovers` (0068), `overlay.endOpenedBefore` (0021) e
  `overlay.desktopMode` (0070). No Xbox, só sentir o "Enter Mouse Mode" do modo desktop
- **Plano até a `rc.1`, aceito pelo João em 2026-12-23:** `docs/plano/plano-2026-12-23.md` (causa, prova, código e decisões de cada etapa)
- **O app publicado são dois arquivos** (`SunshineHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- App de uso do João: `main` 825266fd (com #638 e #639), extensão 1.6.0; para voltar: `C:\Projetos\volta-fab77642`
- Bloqueios: nenhum. Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2026-12-26 · **teste livre do João no Xbox** (27 min, `main` fab77642): fluidez ótima, funções ok, 0 ERROR; 3 problemas registrados
- 2026-12-25 · **portão da rc.1**, dois testes completos seguidos no AP4 (`main` fab77642): 72 de 72 casos nos dois, 1h25 cada. Overlay em jogo comum: 1ª
  abertura 67 e 63 ms, seguintes 58 e 60 ms (medianas), p95 até 100 ms. Quadros acima de 100 ms: 0 e 1. Provas em `portao-rc1-teste-1-2026-12-25` e
  `portao-rc1-teste-2-2026-12-25` (briefings)
- 2026-12-25 · `main` f22289dc no AP4, todos os blocos do CE: 0 falhas, 0 ERROR; provas em `provas-ce1-a-ce5-tablet.zip` (briefings)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, validação e nome · DECISÃO · NB1 e NB4 antes da `v0.2.0`
- SS0, ADR 0050 e limpeza pós-0.1 · assinatura, proposta a revisar e restos · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-23.md` tem o texto inteiro até esta data (não ler na rotina)
