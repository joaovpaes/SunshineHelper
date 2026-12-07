# Módulo de FPS via RTSS: aplicar e voltar

- ID ou PR: PR 6
- Versão: —
- Situação: automatizado
- Destino: TA2b: `RtssFakeProfileTests` (RTSS falso em arquivo: capturar, aplicar, sem limite, reverter); sobra só o OSD e "sem reabrir" no RTSS real, em `uso-do-dia-a-dia.md` (Fluidez)

**Antes:** RTSS instalado e aberto; fora de uma transmissão: `powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\rtss-module\run.ps1` (ou `run.bat`). As opções 1 e 2 (só leitura) funcionam num PowerShell comum; 3, 4 e 5 **precisam de administrador** (o perfil do RTSS fica em `Program Files`; sem elevação o RTSS "concorda", mas o arquivo não muda, por isso o módulo confere a permissão antes).

1. [ ] **Dado** o RTSS aberto e PowerShell de administrador, **quando** usar a opção 1, **então** o estado (instalado, limite atual) bate com o painel do RTSS.
2. [ ] **Dado** a opção 2, **quando** usar a 3 pedindo outro limite (ex.: 60), **então** o RTSS aplica **sem reabrir** (confirme no OSD num jogo ou no painel).
3. [ ] **Dado** um limite aplicado, **quando** usar a 4 ("sem limite", o `0` do RTSS), **então** o RTSS para de limitar.
4. [ ] **Dado** o limite capturado na opção 2, **quando** usar a 5, **então** ele volta exatamente.
