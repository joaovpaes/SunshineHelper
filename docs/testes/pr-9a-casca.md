# Casca da interface: janela, temas e idiomas

- ID ou PR: PR 9a
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (FlaUI) e passar a "automatizado"

**Antes:** abrir o app (`dotnet run --project src\SunshineHelper.App`).

1. [ ] **Dado** o app fechado, **quando** abrir, **então** a janela aparece sem erro, com o menu lateral (Painel, Perfis, Dispositivos, Log, Geral), e título e descrição mudam ao clicar.
2. [ ] **Dado** a janela aberta, **quando** selecionar um item do menu, **então** ele tem a barra azul à esquerda (não só cor).
3. [ ] **Dado** o Windows no modo escuro, **quando** mudar para o claro com o app aberto (Configurações > Personalização > Cores), **então** a janela passa para o claro sozinha e o texto continua legível.
4. [ ] **Dado** o Windows em português ou inglês, **quando** abrir o app, **então** ele fala o mesmo idioma (outro idioma cai em inglês).
5. [ ] **Dado** as quatro combinações (escuro/claro × português/inglês), **quando** percorrer as telas, **então** nenhum texto fica cortado ou vazio.
