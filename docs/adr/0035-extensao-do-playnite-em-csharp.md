# 0035. Extensão do Playnite em C# (Playnite 11 remove PowerShell); canal de eventos com o app

- Status: planejada (só o registro; a decisão é tomada no marco 0.2)
- Data: —
- Marco: 0.2 (E12)
- Relacionados: 0022 (extensão atual em script), 0025 (escopo Playnite), 0034 (transições), 0029 (alvo pela extensão)

## Contexto

- A extensão atual (ADR 0022) é um script **PowerShell** que conta o nome do jogo ao app. O **Playnite 11 remove as
  extensões PowerShell**: a extensão precisa ser reescrita em C#.
- O plano das transições (ADR 0034) e do overlay (ADR 0029) depende de avisos que só a extensão pode dar a tempo:
  "jogo iniciando" (no clique em Jogar, antes de o Playnite sair da tela, com origem, pasta de instalação, caminho da
  capa e PID), "início cancelado" e "jogo parou".
- A extensão também aplica e devolve os ajustes de sessão do Playnite (tabela do ADR 0034) e abre o resgate pelo
  Playnite (M10, M11).

## Decisão

A registrar no marco 0.2 (E12), depois do spike S2 (SDK do Playnite e canal de eventos com o app).

## Alternativas consideradas

A registrar no marco 0.2.

## Consequências

- Aceito, o ADR 0022 recebe "quanto à linguagem da extensão, substituída por 0035".
- Item E12 no ROADMAP (antecipado no 0.2, bloco A).
