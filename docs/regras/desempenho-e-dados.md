# Desempenho e dados (ADRs 0043 e 0044; pilar P13)

Abra este arquivo antes de mexer em código de sessão, leitura do controle, overlay, logs, configurações ou estado.

## Performance (P13, ADR 0043)
- Durante a sessão, com o overlay fechado: CPU média do app abaixo de 0,5% (pico abaixo de 2%), GPU 0%, nada de laço
  ocupado; leitura do controle em thread própria a cada 16 ms, sem alocação; log assíncrono em lote.
- Abrir o overlay em menos de 150 ms; aplicar o perfil em menos de 10 s. Ocioso: CPU abaixo de 0,2% e memória abaixo
  de 350 MB (adendo 4 do ADR 0043); recém-aberto, a CI exige menos de 120 MB.
- Todo PR que toca código de sessão registra o custo medido na auto-revisão. O teste de fumaça de performance da CI
  (PF3) precisa passar. Ele mede o app **publicado**: as opções do `dotnet publish` em `ci.yml` e `build-package.yml` ficam
  iguais, sem `EnableCompressionInSingleFile` (custa cerca de 95 MB de memória; adendo do ADR 0043).
- O app publicado são **dois arquivos**, `SunshineHelper.exe` e `PresentationFramework.dll`; quem copia leva os dois (adendo do
  ADR 0024). Fluidez só se mede no app publicado e copiado assim.
- Toda sexta o fluxo semanal grava a seção PERFORMANCE (microbenchmarks contra a base e contra a semana anterior, PF4/PF5);
  a candidata (rc) e a estável só saem com esse veredito "dentro" (`checar_publicacao.py` barra).

## Persistência e logs (ADR 0044)
- Tudo em `%LOCALAPPDATA%\SunshineHelper\`, dividido em `config\`, `state\`, `logs\`, `diagnosticos\` e `cache\`.
  Gravação atômica; `schemaVersion`; `.bak` antes de migrar.
- Logs `app-AAAAMMDD.log`: rotação por dia e a cada 10 MB; retenção de 14 dias ou 100 MB; Info por padrão (Debug
  desliga sozinho em 24 h); `EventId` em toda linha; dados sensíveis ocultos na gravação.
