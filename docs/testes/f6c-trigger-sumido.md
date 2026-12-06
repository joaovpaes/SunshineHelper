# Aviso de Trigger sumido

- ID ou PR: F-6c
- Versão: v0.1.0-preview.23
- Situação: testado no PC

**Antes:** versão nova aberta, com o caminho do `sunshine.log` preenchido na tela **Geral** e o Sunshine apontando para o `SunshineHelper.Trigger.exe` dessa pasta (ADR 0061, seção 3).

1. [ ] **Dado** o Trigger no lugar, **quando** abrir o app e a tela **Painel**, **então** não há aviso de Trigger e uma transmissão abre e encerra como antes.
2. [ ] **Quando** renomear o `SunshineHelper.Trigger.exe` para `SunshineHelper.Trigger.exe.teste` e esperar 30 s, **então** aparece **uma** notificação do Windows "O Trigger sumiu" e o `app.log` traz `Sunshine runs a Trigger that is gone`.
3. [ ] **Dado** o mesmo estado, **quando** abrir o **Painel** nos temas claro e escuro, **então** o texto mostra o caminho que falta, legível nos dois.
4. [ ] **Quando** voltar o nome original e esperar 30 s, **então** o texto some do Painel, o log traz `a missing Trigger is back` e a transmissão volta a abrir.
5. [ ] **Quando** fechar o app, renomear de novo e abri-lo, **então** a notificação aparece logo na abertura. Volte o nome ao final.
