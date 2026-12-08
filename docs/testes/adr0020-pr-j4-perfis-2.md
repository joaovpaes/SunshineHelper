# Combos por perfil: overlay, salvar e transmissão

- ID ou PR: PR J4 do ADR 0020
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0020-pr-j4-perfis-1](adr0020-pr-j4-perfis-1.md).

1. [ ] **Dado** o combo do **overlay** pelo app, **quando** gravar, **então** pede para segurar o novo (porcentagem); sem segurar, fica o antigo.
2. [ ] **Dado** combo próprio, **quando** **Salvar** o perfil, **então** ele não é apagado.
3. [ ] **Dado** algum perfil com combo próprio, **quando** abrir a tela **Controle**, **então** há "Perfis com combo próprio: ..."; some sem nenhum.
4. [ ] **Dado** uma transmissão pelo celular, **quando** usar Select + Y e o combo do perfil, **então** só o do perfil fecha; trocar de perfil no overlay volta ao global em até 1 s.
5. [ ] **Dado** uma gravação em andamento, **quando** trocar de tela, **então** cancela sem salvar.
