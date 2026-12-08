# Casca da interface: janela, temas e idiomas

- ID ou PR: PR 9a
- Versão: —
- Situação: automatizado
- Destino: E48d: FlaUI (`Cada_item_do_menu_abre_a_sua_tela_e_so_ela`: cada tela com título próprio), `LanguageResolverTests` (segue o Windows; outro idioma cai em inglês) e `LocalizationTableTests` (nenhum texto vazio nos dois idiomas); sobra o visual (barra azul, troca de tema com o app aberto, texto cortado), em melhoria contínua até os testes de tela do E37

**Antes:** abrir o app (`dotnet run --project src\SunshineHelper.App`).

1. [ ] **Dado** o app fechado, **quando** abrir, **então** a janela aparece sem erro, com o menu lateral (Painel, Perfis, Dispositivos, Log, Geral), e título e descrição mudam ao clicar.
2. [ ] **Dado** a janela aberta, **quando** selecionar um item do menu, **então** ele tem a barra azul à esquerda (não só cor).
3. [ ] **Dado** o Windows no modo escuro, **quando** mudar para o claro com o app aberto (Configurações > Personalização > Cores), **então** a janela passa para o claro sozinha e o texto continua legível.
4. [ ] **Dado** o Windows em português ou inglês, **quando** abrir o app, **então** ele fala o mesmo idioma (outro idioma cai em inglês).
5. [ ] **Dado** as quatro combinações (escuro/claro × português/inglês), **quando** percorrer as telas, **então** nenhum texto fica cortado ou vazio.
