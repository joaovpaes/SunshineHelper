# Estado do projeto
Última atualização: 2026-12-05 · D-LOG-VER fechado (já corrigido no #37)

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 · Cota informada: 17% da semana e 16% da janela (2026-12-05, fim do D-LOG-VER, #204)
- Ideias sem triagem: 10 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1 a I8)
- Em andamento: — (F-3 mesclado, #202: espera de 300 ms depois do HDR e reaplicação única da resolução; teste no PC pendente). Fila de defeitos: vazia (D-LOG-VER já estava corrigido desde o #37). PF0 (#199): fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: escolher no C1 (os itens de código estão feitos; restam testes e tarefas do João: S4, T7, T10, PF7, SS0, CQ1, AMB1)
- Bloqueios: —
- A resolver: RTSS 7.3.7 e .NET do Playnite na fonte oficial (README); PR #171 ignorado; 2 testes de Infrastructure falham com a tarefa elevada instalada; A8: apagar ramos de teste dos #176 e #177?

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A10 · Dependabot pode abrir mais de 2 PRs por semana sem mudar o `dependabot.yml` · DECISÃO · bloqueia: não
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A10 · auditoria: completar IDs no ROADMAP, critério do 0.2 e título "Limite declarado"; instalar 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não

## Últimos PRs
- #202 — resolução mantida depois de trocar o HDR (F-3), mesclado
- #201 — HDR devolvido depois de reinício (F-2), mesclado
- #200 — estudo da queda de energia (R1a), mesclado
- #199 — ferramentas de medição e linha de base de performance (PF0), mesclado

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); na próxima preview: `q0-linha-abertura.md`, `t9a-diagnose-comando.md`, `t9b-diagnose-playnite.md`, `t9b-diagnose-sessao-eventos.md`, `t9b-diagnose-sistema.md`, `t9c-pacote-tela-log.md`, `t9c-gatilhos-bandeja-overlay.md` e `t9d-aceite-cenarios.md`, `m25-tratador-global.md`, `f2-hdr-apos-reinicio.md` e `f3-hdr-e-resolucao.md`; o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
