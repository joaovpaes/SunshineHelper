# Estado do projeto
Última atualização: 2026-12-05 · roteiro S4 (controles) escrito

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: em 2026-12-05 o autor não percebeu erro na `preview.21` (#206; roteiros não confirmados um a um); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 · Cota informada: 19% da semana e 38% da janela (2026-12-05, fim do SS0, #212)
- Ideias sem triagem: 10 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1 a I8)
- Em andamento: S4 (roteiros prontos, falta o teste). SS0 feito (resposta da SignPath pendente). PC2a-2 mesclado (#210; `ShortcutNames` fora das tomadas: levar no Q1). `pc2a-overlay-tomadas.md` entra na preview.22. F-3 (#202) com teste no PC pendente. Fila de defeitos: vazia. PF0 (#199): fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: restantes do C1: S4 (roteiro pronto: `s4-controles-1.md` no AP2), T7, T10, PF7, CQ1, AMB1 (a maioria depende do autor); Q1 é do C2
- Bloqueios: —
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); PR #171 ignorado; 2 testes de Infrastructure falham com a tarefa elevada instalada; A8: apagar ramos de teste dos #176 e #177?

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SS0 · avisar quando a SignPath responder por e-mail (formulário enviado em 2026-12-05) · DADO · bloqueia: não (só o SS1)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A9/A10 · Dependabot pode passar de 2 PRs/semana · ideias `I-A8-1/2` fora do formato · auditoria (IDs no ROADMAP, critério do 0.2, "Limite declarado") · 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não
- S4 · rodar o roteiro `s4-controles-1.md` no celular (AP2) · TESTE · bloqueia: não

## Últimos PRs
- #213 — roteiros do S4 e cota do SS0, aberto
- #212 — texto da inscrição SignPath com os campos reais, mesclado
- #211 — política de assinatura e texto da inscrição SignPath (SS0), mesclado
- #210 — caracterização do overlay (PC2a-2), mesclado
- #209 — tomadas do overlay (PC2a-1), mesclado

## Pendente de teste no PC
- Issue #206 "Teste da v0.1.0-preview.21"; roteiros em `docs/testes/INDICE.md` (Q0, T9a a T9d, M25, F-2, F-3, BT-A e BT-B); o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.21 (2026-12-05) · teste: aprovada pelo autor (sem erro percebido; #206)
- Próxima preview: preview.22 · o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
