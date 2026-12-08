# Preview.15: gravação pelo overlay

- ID ou PR: preview.15 (PR J3)
- Versão: preview.15
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [preview15-regressao-1](preview15-regressao-1.md).

1. [ ] (J3) **Dado** o combo de fechar o jogo (este perfil e todos), **quando** gravar pelo overlay (solte, aperte, solte), **então** A salva, X grava de novo, B cancela; gravar Select + Y não fecha o jogo e gravar L3 + R3 não fecha o overlay.
2. [ ] (J3) **Dado** a gravação, **quando** tentar um botão só, Start + Select ou combo igual ao outro, **então** é recusado com o motivo.
3. [ ] (J3) **Dado** o combo do overlay salvo, **quando** segurar o novo, **então** confirma; sem segurar por 15 s ou fechando o overlay, fica o de antes.
4. [ ] (J3) **Dado** a gravação, **quando** não apertar nada por 10 s ou tirar a pilha do controle, **então** cancela.
5. [ ] (J3) **Dado** a tela, **quando** usar "Usar o global", "Voltar ao padrão (todos)" e ligar ou desligar o fechar o jogo, **então** funcionam; não há como desligar o combo do overlay por ela.
