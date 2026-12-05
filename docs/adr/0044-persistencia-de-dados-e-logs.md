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
