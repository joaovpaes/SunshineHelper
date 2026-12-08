# Extensão: portátil, remover e pasta alheia

- ID ou PR: PR L2 do ADR 0022
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0022-pr-l2-botao-1](adr0022-pr-l2-botao-1.md).

1. [ ] **Dado** a tela, **quando** **Escolher…**, **então** abre a janela de pastas e preenche a caixa.
2. [ ] (se tiver o portátil) **Dado** a pasta dele, **quando** instalar, **então** vai para `Extensions` dentro dela.
3. [ ] **Dado** instalada, **quando** **Remover**, **então** a pasta some e o estado volta a "Não instalada."
4. [ ] **Dado** uma pasta `Extensions\SunshineHelper.PlayniteBridge` com outro `extension.yaml` (Id diferente), **quando** abrir a tela, **então** diz que a pasta não é a nossa e **Instalar** e **Remover** não mexem nela. Apague depois.
5. [ ] **Dado** o idioma inglês, **quando** abrir a seção, **então** os textos estão em inglês.
