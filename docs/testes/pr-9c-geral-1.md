# Tela Geral: idioma e caminho do log

- ID ou PR: PR 9c
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado"

**Antes:** abrir o app e ir em **Geral**.

1. [ ] **Dado** o seletor em "Seguir o Windows", **quando** escolher **English**, **então** a janela muda na hora; **Sair** na bandeja e abrir de novo mantém inglês. Volte para "Seguir o Windows".
2. [ ] **Dado** um caminho sem letra de disco (`sunshine.log`), **quando** clicar **Salvar**, **então** aparece "Caminho inválido" e nada é salvo.
3. [ ] **Dado** o caminho completo do `sunshine.log` (pode ter aspas), **quando** Salvar, **então** aparece "Salvo" e o Painel diz "Leitor do log ativo." sem reabrir.
4. [ ] **Dado** a tela Geral, **quando** clicar em "Procurar..." e escolher um arquivo, **então** a caixa é preenchida.
5. [ ] **Dado** a caixa vazia, **quando** Salvar, **então** aparece "O leitor do log está desligado" e o Painel diz o mesmo.
