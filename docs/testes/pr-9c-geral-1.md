# Tela Geral: idioma e caminho do log

- ID ou PR: PR 9c
- Versão: —
- Situação: automatizado
- Destino: E48d: FlaUI (`Idioma_e_caminho_do_log_ficam_no_settings_json`: troca na hora e grava; caminho inválido recusado; caminho bom salvo) e `LogPathRuleTests` (aspas, caixa vazia desliga o leitor); sobra o botão Procurar e a frase do Painel (passos 3 a 5), em melhoria contínua

**Antes:** abrir o app e ir em **Geral**.

1. [ ] **Dado** o seletor em "Seguir o Windows", **quando** escolher **English**, **então** a janela muda na hora; **Sair** na bandeja e abrir de novo mantém inglês. Volte para "Seguir o Windows".
2. [ ] **Dado** um caminho sem letra de disco (`sunshine.log`), **quando** clicar **Salvar**, **então** aparece "Caminho inválido" e nada é salvo.
3. [ ] **Dado** o caminho completo do `sunshine.log` (pode ter aspas), **quando** Salvar, **então** aparece "Salvo" e o Painel diz "Leitor do log ativo." sem reabrir.
4. [ ] **Dado** a tela Geral, **quando** clicar em "Procurar..." e escolher um arquivo, **então** a caixa é preenchida.
5. [ ] **Dado** a caixa vazia, **quando** Salvar, **então** aparece "O leitor do log está desligado" e o Painel diz o mesmo.
