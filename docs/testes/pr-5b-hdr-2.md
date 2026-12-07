# Módulo de HDR: comparação e monitor sem HDR

- ID ou PR: PR 5b
- Versão: —
- Situação: dia a dia
- Destino: HDR visto na tela (uso-do-dia-a-dia.md)

**Antes:** a mesma ferramenta de [pr-5b-hdr-1](pr-5b-hdr-1.md).

1. [ ] (pedido do autor, antes de descartar a ferramenta externa) **Dado** a mesma máquina, **quando** repetir ligar e desligar com o `HDRSwitch.exe`, **então** Configurações > Sistema > Tela mostra o mesmo resultado nos dois casos. Só depois disso o `HDRSwitch.exe` deixa de ser alternativa.
2. [ ] (se houver) **Dado** o HDR desligado num monitor que **não** suporta HDR, **quando** usar a opção 3, **então** falha com mensagem clara, sem travar.
