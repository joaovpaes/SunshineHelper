# Módulo de HDR (HdrModule): ligar, desligar e voltar

- ID ou PR: PR 5b
- Versão: —
- Situação: dia a dia
- Destino: HDR visto na tela (uso-do-dia-a-dia.md)

**Antes:** máquina com monitor que suporta HDR; fora de uma transmissão, sem administrador: `powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\hdr-module\run.ps1` (ou `run.bat` na mesma pasta).

1. [ ] **Dado** a ferramenta aberta, **quando** escolher a opção 1, **então** o estado bate com Configurações > Sistema > Tela > HDR.
2. [ ] **Dado** o HDR desligado, **quando** usar a 2 e depois a 3 (ligar), **então** o Windows liga o HDR (confira na tela ou nas Configurações).
3. [ ] **Dado** o HDR ligado, **quando** usar a 4 (desligar), **então** o Windows desliga.
4. [ ] **Dado** o estado capturado na opção 2, **quando** usar a 5, **então** o HDR volta exatamente a ele.
