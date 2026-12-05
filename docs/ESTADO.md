# Estado do projeto
Última atualização: 2026-12-05 · SS0: texto ajustado ao formulário (#212)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: o autor informou em 2026-12-05 não ter percebido erro na `preview.21` (issue #206 marcada a pedido; roteiros passo a passo não confirmados um a um); log em `%LOCALAPPDATA%\SunshineHelper\logspp.log`
- Fase do ciclo: construção do C1 · Cota informada: 19% da semana e 37% da janela (2026-12-05, fim do texto do SS0, #211)
- Ideias sem triagem: 10 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1 a I8)
- Em andamento: SS0 (#211 mesclado; texto em `docs/assinatura-signpath.md`, falta o envio pelo autor). PC2a-2 mesclado (#210, 20 testes de caracterização). Limites no corpo do #210 (`ShortcutNames` fora das tomadas: levar no Q1). Roteiro `pc2a-overlay-tomadas.md` na preview.22. F-3 (#202) com teste no PC pendente. Fila de defeitos: vazia. PF0 (#199): fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: restantes do C1: S4, T7, T10, PF7, CQ1, AMB1 (a maioria depende do autor); Q1 é do C2
- Bloqueios: —
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); PR #171 ignorado; 2 testes de Infrastructure falham com a tarefa elevada instalada; A8: apagar ramos de teste dos #176 e #177?

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · ligar 2FA, enviar o formulário (`docs/assinatura-signpath.md`) e "pode mesclar" o #212 · AÇÃO · bloqueia: não (só o SS1)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A10 · Dependabot pode abrir mais de 2 PRs por semana sem mudar o `dependabot.yml` · DECISÃO · bloqueia: não
- A9/A10 · ideias `I-A8-1/2` fora do formato do `fechar_pr.py` · auditoria: completar IDs no ROADMAP, critério do 0.2 e título "Limite declarado"; instalar 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não

## Últimos PRs
- #212 — texto da inscrição SignPath com os campos reais, aberto
- #211 — política de assinatura e texto da inscrição SignPath (SS0), mesclado
- #210 — caracterização do overlay (PC2a-2), mesclado
- #209 — tomadas do overlay (PC2a-1), mesclado
- #205 — notas da preview.21 (publicada em 2026-12-05), mesclado
- #202 — resolução mantida depois de trocar o HDR (F-3), mesclado

## Pendente de teste no PC
- Issue #206 "Teste da v0.1.0-preview.21"; roteiros em `docs/testes/INDICE.md` (Q0, T9a a T9d, M25, F-2, F-3, BT-A e BT-B); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.21 (2026-12-05) · teste: aprovada pelo autor (sem erro percebido; #206)
- Próxima preview: preview.22 · o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
