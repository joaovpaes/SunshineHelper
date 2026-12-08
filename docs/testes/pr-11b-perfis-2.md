# Tela Perfis: editar, excluir e ponta a ponta

- ID ou PR: PR 11b
- Versão: —
- Situação: automatizado
- Destino: E48d: `ProfileFormTests` (editar mantém o id), FlaUI (Excluir com "Sim" apaga; idioma troca na hora) e `SessionOrchestratorChangeTests` com `ClientProfileSelectorTests` (perfil do aparelho aplica e volta); sobra o "Não" do Excluir e o perfil padrão depois de reabrir (passos 2 e 3), em melhoria contínua; a transmissão de verdade, em `uso-do-dia-a-dia.md` (Volta ao estado anterior)

**Antes:** um perfil salvo.

1. [ ] **Dado** um perfil, **quando** renomear e salvar, **então** o `id` no arquivo continua o mesmo.
2. [ ] **Dado** "Usar como perfil padrão" marcado e salvo, **quando** fechar e abrir o app, **então** continua marcado.
3. [ ] **Dado** um perfil, **quando** **Excluir**, **então** pede confirmação; "Não" não apaga; "Sim" apaga e limpa o padrão.
4. [ ] **Dado** a tela Perfis, **quando** trocar o idioma em Geral, **então** os textos mudam na hora.
5. [ ] (ponta a ponta; fecha a pendência do launcher e do nível de log) **Dado** um perfil que case com o seu Moonlight, **quando** conectar e depois desconectar, **então** resolução, HDR e FPS mudam e voltam.
