# 0044. Persistência de dados e regras de log

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação e 0.1 · C3
- Relacionados: 0038 (diagnóstico), 0045 (recuperação), pilares P2 e P11

## Contexto

Configurações, estado da sessão e logs eram gravados sem regra comum de versão, rotação nem limpeza.

## Decisão

| Dado | Onde | Regras |
|---|---|---|
| Configurações | `config\settings.json` | `schemaVersion`, gravação atômica, `.bak`, campos desconhecidos preservados |
| Estado | `state\current-session.json`, `paused.json`, `boot-recovery.json` | Regravado a cada passo; identidade de boot |
| Logs | `logs\app-AAAAMMDD.log` | Rotação por dia e a cada 10 MB; 14 dias ou 100 MB; Info padrão; Debug expira em 24 h; `EventId`; dados ocultos |
| Diagnóstico | `diagnosticos\` | Últimos 10 pacotes; problemas marcados por 30 dias |
| Cache | `cache\` | Descartável |
| Tarefa de boot | `%ProgramData%\SunshineHelper\boot-recovery.json` | Escrito pelo setup elevado; mínimo necessário |

Os caminhos relativos ficam sob `%LOCALAPPDATA%\SunshineHelper\`. Logs ocultam `rikey`, `uniqueid`, IPs, MACs e o
usuário do Windows (P11).

## Alternativas consideradas

- **Banco de dados local:** dependência a mais para poucos arquivos pequenos.
- **Log sem rotação:** cresce sem limite no PC do usuário.

## Consequências

- `docs/regras/desempenho-e-dados.md` traz as regras; a migração dos caminhos atuais é feita no 0.1 · C3 com testes.

## Adendo (2026-12-07): log assíncrono, arquivo ativo `app.log` e arquivos `app-AAAAMMDD.log` (PE1 + M26)

**Decisão:** `FileDiagnosticLog.Write` só enfileira a linha (fila de 10 000; cheia, descarta a nova) e uma thread própria
grava o que se acumulou numa única escrita, depois de uns 50 ms. `Flush()` e `Dispose()` esvaziam a fila (fim do app,
`OnFatalException`, saída do porteiro). O arquivo **ativo continua `logs\app.log`** (todos os leitores — tela Log,
pacote, relatório de sessão, problemas marcados — seguem iguais); ao virar o dia ou passar de **10 MB** ele é renomeado
para `app-AAAAMMDD.log` (`-2`, `-3` se já houver o do dia). Retenção, ao iniciar e a cada rotação: apaga arquivos com mais
de 14 dias e, somando o ativo, os mais antigos que passarem de 100 MB; o `app.log.1` do formato antigo é apagado.
**Por quê o nome ativo fixo:** o nome com data no arquivo ativo obrigaria cada leitor (e o porteiro, outro processo) a
recalcular o caminho na virada do dia. **Fica para depois:** Debug que expira em 24 h e `EventId` em toda linha.

## Adendo (2026-12-09, aceito pelo autor): código de evento em toda linha e resumo da sessão (M19)

**Problema:** o relatório da sessão (`SessionReport`) e o pacote de diagnóstico acham os eventos por **trechos de texto**
(`open report:`, `request answered: op 'session-start'`). Mudar a frase de um log quebra o relatório sem aviso, e não há
um resumo da sessão gravado no próprio log (o E43 precisa dele).

**Decisão (opção A do João):** peça própria, sem dependência nova.
- `DiagnosticEvent` (`Id` inteiro e `Name` curto) no Application; catálogo único `DiagnosticEvents`. Faixas por área,
  e **um código nunca é reaproveitado**: 0 = sem código · 1xxx canal e sessão · 2xxx overlay e controle · 3xxx pausa ·
  4xxx fechar jogo · 5xxx áudio · 6xxx launcher e Playnite · 7xxx monitoramento (log do Sunshine, vigia) · 8xxx aparelhos
  e janelas · 9xxx diagnóstico, custo e app. Um teste garante códigos únicos e dentro da faixa da área.
- `IDiagnosticLog` ganha `Write(level, area, DiagnosticEvent, message)`; o `Write` de 3 argumentos continua (código 0),
  para migrar as ~115 chamadas por área, sem um PR gigante.
- Linha: `AAAA-MM-DD HH:mm:ss.fff [INFO] overlay#2001: mensagem` (sem código: igual a hoje). O leitor de entradas aceita
  os dois formatos (logs antigos continuam legíveis); o relatório procura pelo código e, sem ele, pelo texto antigo.
- Fim da sessão: uma linha `session summary` com código próprio e campos `campo=valor;` (aparelho, perfil, duração, se
  aplicou e se reverteu bem), base do E43. Passa pelo `LogRedactor` como toda linha.
- Interruptor `diagnostics.eventIds`, desligado na primeira preview: desligado, a linha sai como hoje.

**Descartado:** Microsoft.Extensions.Logging com `LoggerMessage` (opção B; antes prevista na seção 16 do plano): troca o
log inteiro, traz dependência nova e PRs muito acima de ~400 linhas; volta a ser avaliada com a injeção de dependência
(M15, E7). **Custo (P13):** um inteiro a mais por linha, na mesma fila assíncrona; nada muda no caminho do overlay.

**PRs:** M19a (contrato, formato, leitor, catálogo, os 3 eventos do relatório, interruptor) · M19b (demais áreas, em 1
ou 2 PRs) · M19c (linha de resumo da sessão).
