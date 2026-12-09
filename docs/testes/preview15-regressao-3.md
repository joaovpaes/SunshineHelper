# Preview.15: pausa, tela Controle e regressão

- ID ou PR: preview.15 (PRs J3, J4)
- Versão: preview.15
- Situação: automatizado
- Destino: E48g: passo 1 por `OverlayInputGateTests.Combos_suspensos_so_uma_vez_enquanto_a_gravacao_segura_os_botoes`, `OverlayFreezeTests.Com_o_overlay_aberto_o_jogo_mantido_pausado_nao_volta_so_por_estar_na_frente` e `OverlayHostOpenCloseTests.Fechar_com_B_retoma_o_jogo_e_depois_devolve_o_foco`; passo 3 pela CI inteira (`--ui-test`, FlaUI e os testes de regra). Passo 2 (aviso dos perfis na tela Controle do app): melhoria contínua, como preview15-regressao-1 e 2

**Antes:** o mesmo de [preview15-regressao-1](preview15-regressao-1.md).

1. [ ] (J3) **Dado** a pausa ligada, **quando** gravar um combo, **então** o jogo fica pausado e volta ao fechar o overlay.
2. [ ] (J4) **Dado** perfis com combo próprio, **quando** abrir a tela Controle do app, **então** ela avisa quais.
3. [ ] **Dado** o que já funcionava (fechar o jogo, Restaurar agora, Perfis e Ajustes, atalhos, barra de tarefas sobre o Playnite da preview.14), **quando** usar, **então** nada quebrou.
