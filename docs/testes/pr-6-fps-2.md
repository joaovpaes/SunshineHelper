# Módulo de FPS via RTSS: casos de falha

- ID ou PR: PR 6
- Versão: —
- Situação: automatizado
- Destino: TA2b: `RtssFakeProfileTests` (sem permissão, RTSS não instalado, RTSS sumido na volta)

**Antes:** a mesma ferramenta de [pr-6-fps-1](pr-6-fps-1.md).

1. [ ] **Dado** um PowerShell comum (sem administrador), **quando** usar a opção 3, **então** falha explicando que falta permissão de administrador, e **não** diz "aplicado".
2. [ ] **Dado** o RTSS instalado mas fechado e PowerShell de administrador, **quando** capturar, aplicar e reverter, **então** o módulo acha o RTSS pelo registro ou pelo caminho padrão, sem precisar abri-lo.
3. [ ] **Dado** o RTSS não instalado (desinstale temporariamente ou use outra máquina), **quando** usar 1 e 2, **então** dizem "RTSS não instalado" sem erro; a 3 falha explicando que não há RTSS (falha esperada).
