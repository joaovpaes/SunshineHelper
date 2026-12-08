# Perfis no overlay

- ID ou PR: PR G3 do ADR 0018
- Versão: —
- Situação: automatizado
- Destino: E48d: `--ui-test` (Perfis selecionada, aplica um perfil), `ProfilesModelTests` (EM USO, DESTE APARELHO, B volta) e `SessionOrchestratorChangeTests` (troca aplica; "deixar como está" volta ao estado de antes da transmissão); sobra a tela piscar e as cores ao trocar HDR, em `uso-do-dia-a-dia.md` (Imagem e HDR)

**Antes:** pacote de prévia, transmissão, pelo menos **dois perfis** (um com resolução e FPS fixos, outro "Seguir o dispositivo"), RTSS instalado e com permissão (ADR 0012). Anote resolução, HDR e FPS de **antes** de conectar. Veja as linhas `overlay: change…` e `orchestrator: change…`.

1. [ ] **Dado** o overlay aberto (L3 + R3), **quando** olhar o menu, **então** **Perfis** (selecionada) e **Ajustes** estão acesas; Janelas "EM BREVE".
2. [ ] **Dado** o menu, **quando** **A** em Perfis, **então** lista todos com resumo ("1920×1080 · HDR ligado · 60 FPS"), "EM USO" no atual e "DESTE APARELHO" no escolhido; **B** volta.
3. [ ] **Dado** outro perfil, **quando** apertar **A**, **então** "Aplicando…" e "Pronto: os valores novos estão valendo"; resolução, HDR e FPS mudam, a marca e o topo mudam e a transmissão continua.
4. [ ] **Dado** um perfil com resolução "sem mudança", **quando** trocar para ele, **então** a resolução volta ao **original de antes da transmissão**.
5. [ ] (risco do ADR) **Dado** perfis com HDR ligado e desligado, **quando** trocar, **então** a tela pisca; anote os segundos até a imagem voltar e se cores e HDR/SDR ficam certos no aparelho.
