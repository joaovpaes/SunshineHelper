# Módulo de vídeo: resolução (PrimaryDisplayModule)

- ID ou PR: PR 5a
- Versão: —
- Situação: automatizado
- Destino: TA2b: `ResolutionSwitchTests` (troca e volta da resolução sem mudar a taxa, na CI); sobra só olhar a imagem e o logoff, em `uso-do-dia-a-dia.md` (Imagem e HDR)

**Antes:** repositório na máquina com o monitor de teste; fora de uma transmissão, sem precisar de administrador: `powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\display-module\run.ps1` (ou duplo clique em `run.bat` na mesma pasta).

1. [ ] **Dado** a ferramenta aberta, **quando** escolher a opção 1, **então** o modo mostrado bate com Configurações > Sistema > Vídeo.
2. [ ] **Dado** a opção 2 (captura), **quando** usar a 3 pedindo outra resolução (ex.: 3840×2160 se você usa 2560×1440), **então** a tela muda de resolução **sem** mudar a taxa de atualização.
3. [ ] **Dado** a resolução trocada, **quando** escolher a opção 4, **então** a tela volta exatamente ao que a opção 2 capturou.
4. [ ] **Dado** a ferramenta aberta, **quando** usar a opção 5 (pede 7680×4320), **então** falha de forma controlada, sem deixar a tela num estado estranho.
5. [ ] **Dado** a opção 3 aplicada, **quando** fechar a ferramenta sem reverter e fazer logoff e logon, **então** o Windows volta sozinho à resolução de antes (`dwFlags = 0` não gravou no registro). Se não voltar, rode a ferramenta e use a opção 4.
