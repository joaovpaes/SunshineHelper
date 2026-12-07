# Preview.15: abrir, perfil do celular e overlay

- ID ou PR: preview.15 (PRs J1, J3, J4)
- Versão: preview.15
- Situação: a automatizar
- Destino: TA5

**Antes:** faça na ordem; detalhes nos roteiros dos PRs J1, J3 e J4. Anote o que falhar e mande o `app.log`.

1. [ ] (J1) **Dado** os dois `.exe` substituídos, **quando** abrir o app, **então** abre sem erro e os perfis continuam.
2. [ ] (J4, J1) **Dado** o perfil do celular com combo próprio (tela Perfis ou overlay), **quando** usar LB + RB + Y, **então** fecha o jogo e Select + Y não.
3. [ ] (J4) **Dado** esse combo, **quando** salvar o perfil, **então** o combo não é apagado.
4. [ ] (J1) **Dado** uma transmissão pelo celular, **quando** olhar o log, **então** há `closeGame (profile 'celular'), overlay (global)`; trocar de perfil nos Ajustes volta ao global em até 1 s.
5. [ ] (J3) **Dado** o overlay → Controle, **quando** abrir, **então** mostra os combos e a origem; esquerda e direita mudam o tempo com "Salvo.".
