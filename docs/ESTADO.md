# Estado do projeto
Última atualização: 2026-12-05 · F-2 no PR #201, aguardando "pode mesclar"

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 · Cota informada: 15% da semana e 6% da janela (2026-12-05, fim do R1a)
- Ideias sem triagem: 10 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1 a I8)
- Em andamento: **F-2** no PR #201 (`HdrModule.SurvivesReboot => true`, teste e adendo no ADR 0002); mesclar só com CI verde e "pode mesclar". Fila de defeitos: D-HDR-RES (HDR+resolução volta à nativa em 3 de 32) e D-LOG-VER (versão mascarada como IP). PF0 (#199): fora do orçamento (memória em repouso 246 MB, meta < 120; p95 do overlay)
- Próxima tarefa: depois do #201, escolher no C1 (os itens de código estão feitos; restam testes e tarefas do João: S4, T7, T10, PF7, SS0, CQ1, AMB1) ou antecipar D-HDR-RES como correção F-3 (Opus · médio)
- Bloqueios: —
- A resolver: conferir RTSS 7.3.7 e o .NET do Playnite na fonte oficial (README); PR #171 fica ignorado (o projeto será reestruturado); 2 testes de Infrastructure falham em PC com a tarefa elevada instalada (CI não afetada); A8: decisão de apagar os ramos de teste dos PRs #176 e #177 (saiu da lista do João pelo limite de 5)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A10 · Dependabot pode abrir mais de 2 PRs por semana sem mudar o `dependabot.yml` · DECISÃO · bloqueia: não
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- F-2 · informar `/usage` (% da semana e da janela de 5 h) · DADO · bloqueia: não
- A10 · auditoria: completar IDs no ROADMAP, critério do 0.2 e título "Limite declarado"; instalar 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não

## Últimos PRs
- #201 — HDR devolvido depois de reinício (F-2), aberto
- #200 — estudo da queda de energia (R1a), mesclado
- #199 — ferramentas de medição e linha de base de performance (PF0), mesclado
- #198 — tratador global de exceções que devolve o PC (M25), mesclado
- #197 — pacote de diagnóstico: skill, guia e aceite (T9d)
- #196 — pacote de diagnóstico pela bandeja e pelo overlay (T9c, parte 2)

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); na próxima preview: `q0-linha-abertura.md`, `t9a-diagnose-comando.md`, `t9b-diagnose-playnite.md`, `t9b-diagnose-sessao-eventos.md`, `t9b-diagnose-sistema.md`, `t9c-pacote-tela-log.md`, `t9c-gatilhos-bandeja-overlay.md` e `t9d-aceite-cenarios.md` `m25-tratador-global.md` e `f2-hdr-apos-reinicio.md`; o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
