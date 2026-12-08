# Salvar no perfil: Original, Sem limite e tela aberta

- ID ou PR: PR M1 do ADR 0023
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0023-pr-m1-salvar-1](adr0023-pr-m1-salvar-1.md).

1. [ ] **Dado** HDR em **Original** e FPS com outro valor, **quando** aplicar e salvar, **então** HDR vira "Deixar como está" e FPS valor fixo.
2. [ ] **Dado** FPS em **Sem limite**, **quando** aplicar e apertar X, **então** se for a única diferença, diz que não pode ser salvo; com outra mudança, a pergunta avisa que fica de fora.
3. [ ] **Dado** a tela Perfis aberta sem edição, **quando** salvar pelo overlay, **então** mostra os valores novos e o aviso de alteração fora dela.
4. [ ] **Dado** edição não salva no formulário, **quando** salvar pelo overlay, **então** a tela só avisa e não apaga a edição.
5. [ ] **Dado** o fim da transmissão, **quando** conferir e transmitir de novo, **então** a tela volta ao de antes e a próxima já aplica os valores salvos.
