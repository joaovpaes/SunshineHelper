# Estado do projeto
Última atualização: 2026-12-05 · PR #196 aberto

## Agora
- Marco: 0.1.0 · Estável (overlay controla a transmissão sem falhas)
- Situação: ciclo C1 aberto; o app voltou a mudar
- Ciclo: C1 (desde sexta 2026-12-04, 17h) · Itens: Q0, T9, M25, PF0 e os testes/tarefas do C1 no ROADMAP
- Resultado do teste no PC da semana: o autor testou e usa até a `preview.20` (informado em 2026-12-04); log em `%LOCALAPPDATA%\SunshineHelper\logs\app.log`
- Fase do ciclo: construção do C1 · Cota informada: 12% da semana e 55% da janela (2026-12-05, fim do T9c parte 1)
- Ideias sem triagem: 5 (`docs/progresso/ideias.log`: I-A8-1, I-A8-2, I1, I2, I3)
- Em andamento: T9c parte 2 (gatilhos na bandeja e no overlay), PR #196 aguardando "pode mesclar"
- Próxima tarefa: T9d (skill `sh-diagnostico`, `docs/diagnostico.md`, ADR 0038 aceita), em sessão nova. O gatilho do modo resgate foi para o E13
- Bloqueios: —
- A resolver: conferir RTSS 7.3.7 e o .NET do Playnite na fonte oficial (README); PR #171 fica ignorado (o projeto será reestruturado); 2 testes de Infrastructure falham em PC com a tarefa elevada instalada (CI não afetada)

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- A6 · revisar as propostas ADR 0029, 0030, 0050 e 0060 · DECISÃO · bloqueia: não (0029 e 0030 antes do Q1 do C1)
- A10 · Dependabot pode abrir mais de 2 PRs por semana sem mudar o `dependabot.yml` · DECISÃO · bloqueia: não
- A9 · ideias `I-A8-1/2` fora do formato que o `fechar_pr.py` lê (`I1`, `I2`) · DECISÃO · bloqueia: não
- A8 · apagar os ramos de teste dos PRs #176 e #177 · DECISÃO · bloqueia: não
- A10 · auditoria: completar IDs no ROADMAP, critério do 0.2 e título "Limite declarado"; instalar 3 plugins `dotnet` · DECISÃO/AÇÃO · bloqueia: não

## Últimos PRs
- #196 — pacote de diagnóstico pela bandeja e pelo overlay (T9c, parte 2)
- #195 — pacote de diagnóstico pela tela Log (T9c, parte 1)
- #194 — pacote de diagnóstico: telas, GPU, controle e processos (T9b, parte 2b)
- #193 — pacote de diagnóstico: última sessão e logs de eventos do Windows (T9b, parte 2a)
- #192 — pacote de diagnóstico: Playnite, seção Estado e ocultação de e-mails (T9b, parte 1)
- #191 — comando `--diagnose` e fontes do app e do Sunshine (T9a, parte 2)
- #190 — pacote de diagnóstico v2, regras puras e portão de privacidade (T9a, parte 1)
- #189 — uma linha de diagnóstico por abertura do overlay (Q0)
- #188 — auto-merge do Dependabot, rótulos de área, fluxo semanal, `checar_publicacao.py` e `ler_teste_semana.py` (A10)
- #185 — ADRs 0024 a 0060 escritos e índice conferido pela CI (A6)

## Pendente de teste no PC
- `docs/testes/INDICE.md` (situação por roteiro); na próxima preview: `q0-linha-abertura.md`, `t9a-diagnose-comando.md`, `t9b-diagnose-playnite.md`, `t9b-diagnose-sessao-eventos.md`, `t9b-diagnose-sistema.md`, `t9c-pacote-tela-log.md` e `t9c-gatilhos-bandeja-overlay.md`; o que a `preview.20` já cobriu: a confirmar

## Versões
- Estável atual: (nenhuma ainda) · Candidata: (nenhuma)
- Preview atual: v0.1.0-preview.20 · teste: aprovada (o autor testou e usa; informado em 2026-12-04)
- Próxima preview: o que entra: a confirmar (fechamento do C1) · interruptores novos (desligados): nenhum

## Histórico
`docs/historico/` (não ler na rotina)
