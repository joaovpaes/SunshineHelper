# Aviso de nível de log

- ID ou PR: aviso de nível de log
- Versão: —
- Situação: a automatizar
- Destino: TA1

**Antes:** o caminho do log do Sunshine salvo. Em 2026-11-23 o aviso apareceu com o Sunshine em Info, só depois de reiniciar o app ([registro](../historico/testes-registro-2026-11.md)).

1. [ ] **Dado** o Sunshine em **Debug**, **quando** abrir o **Painel**, **então** só diz "Leitor do log ativo." (sem aviso).
2. [ ] **Dado** o nível em **Info**, **quando** reiniciar o Sunshine e o SunshineHelper, **então** o Painel mostra o aviso de nível baixo. Volte para Debug depois.
