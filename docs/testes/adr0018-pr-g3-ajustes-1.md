# Ajustes no overlay

- ID ou PR: PR G3 do ADR 0018
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0018-pr-g3-perfis-1](adr0018-pr-g3-perfis-1.md).

1. [ ] **Dado** Ajustes, **quando** mudar só o FPS e apertar **A**, **então** a tela **não** pisca (log: `already the current mode, nothing sent to Windows`).
2. [ ] **Dado** o menu, **quando** **A** em Ajustes, **então** três linhas (Resolução, HDR, Limite de FPS); esquerda e direita mudam e marcam "PENDENTE" (a seta apaga no fim); **B** descarta; ao voltar, mostra os valores de antes.
3. [ ] **Dado** três valores mudados, **quando** **A**, **então** mudam de uma vez e o topo diz "ajustado"; a lista de resoluções traz as que a tela aceita (taxa atual), a do aparelho e as dos perfis.
4. [ ] **Dado** um valor, **quando** escolher **Original**, **então** volta ao de antes da transmissão; em FPS, **Sem limite** tira o limite do RTSS.
5. [ ] **Dado** valores ajustados, **quando** apertar **Y** e depois **A**, **então** voltam os valores do perfil e o topo deixa de dizer "ajustado".
