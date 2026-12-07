# HDR e resolução trocados juntos ficam na resolução da transmissão

- ID ou PR: F-3
- Versão: v0.1.0-preview.21
- Situação: dia a dia
- Destino: HDR visto na tela (uso-do-dia-a-dia.md)

**Antes:** pacote de prévia instalado, HDR **desligado** no Windows e um perfil que liga o HDR **e** troca a resolução
(ex.: 3840x2160 num monitor 2560x1440). O defeito era intermitente (3 de 32): repita o passo 1 pelo menos 5 vezes.

1. [ ] **Dado** o HDR desligado, **quando** iniciar a transmissão com esse perfil, **então** a tela fica na resolução do perfil com HDR ligado, e 3 s depois o `app.log` tem `unchanged since`; se tiver `SOMETHING CHANGED IT`, a linha seguinte é `back to the previous mode by itself: set ... again: Changed` e a tela termina na resolução do perfil.
2. [ ] **Dado** o passo 1, **quando** olhar o `app.log`, **então** entre `apply module 'hdr': Changed` e `display: requested` passam pelo menos 300 ms.
3. [ ] **Dado** uma transmissão aberta, **quando** encerrar a transmissão menos de 3 s depois de ela começar, **então** a tela volta à sua resolução de sempre e fica nela (o app não reaplica a resolução da transmissão depois do fim).
4. [ ] **Dado** um perfil **sem** HDR, **quando** transmitir e encerrar, **então** a resolução troca e volta como antes, sem espera a mais.
