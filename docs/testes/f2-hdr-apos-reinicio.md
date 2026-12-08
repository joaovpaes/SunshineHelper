# HDR devolvido depois de uma queda de energia

- ID ou PR: F-2
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: E48e: passos 2 e 3 por `RebootRecoveryTests` (depois do reinício o HDR é desfeito e a resolução não) e `SessionOrchestratorRestoreTests` (`RestoreAsync_apos_reinicio_desfaz_so_o_que_sobrevive_ao_reinicio`); passos 1 e 4 (HDR visto na TV) seguem no `uso-do-dia-a-dia.md` (Imagem e HDR)

**Antes:** pacote de prévia instalado, HDR **desligado** nas configurações de tela do Windows e um perfil que liga o HDR
numa transmissão pelo Moonlight. Salve o que estiver aberto: o passo 2 desliga o PC à força.

1. [ ] **Dado** o HDR desligado no Windows, **quando** iniciar a transmissão com esse perfil, **então** o HDR liga.
2. [ ] **Dado** a transmissão do passo 1 ainda aberta, **quando** desligar o PC segurando o botão de energia e ligar de novo, **então**, depois do login e com o app aberto, o HDR volta a ficar desligado e o `app.log` tem `restore start:` com `reboot detected: True` e **sem** `hdr` dentro de `leaving: [...]`.
3. [ ] **Dado** o passo 2, **quando** olhar a resolução da tela, **então** ela é a sua de sempre (a correção não mexe nela).
4. [ ] **Dado** o app aberto normalmente, **quando** transmitir e encerrar, **então** o HDR e a resolução voltam como antes, igual à versão anterior.
