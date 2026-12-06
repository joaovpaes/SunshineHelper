# Permissão de administrador antiga pede para reinstalar

- ID ou PR: F-6b
- Versão: v0.1.0-preview.23
- Situação: testado no PC

**Antes:** versão nova (com o `SunshineHelper.Elevated.exe`) num PC que já tinha clicado em **Permitir** numa versão até a `preview.22` (ADR 0061). Se o Defender pôs a cópia e a tarefa antigas em quarentena, **não restaure**: comece pelo passo 3.

1. [ ] **Dado** a permissão antiga, **quando** abrir a tela **Geral** nos temas claro e escuro, **então** aparece "Precisa reinstalar" e os botões **Reinstalar** e **Remover** estão ligados.
2. [ ] **Dado** o mesmo estado e uma transmissão com um jogo de administrador (JR4), **quando** segurar o combo de fechar, **então** o jogo não fecha e o `app.log` traz `the task needs reinstalling, target Legacy`.
3. [ ] **Quando** clicar em **Reinstalar** (ou **Permitir**) e aprovar o aviso do Windows, **então** aparece "Permitido", `C:\Program Files\SunshineHelper` tem o `SunshineHelper.Elevated.exe` sem o `SunshineHelper.Trigger.exe`, e o combo fecha o jogo de administrador.
4. [ ] **Dado** "Permitido", **quando** apagar o `SunshineHelper.Elevated.exe` dessa pasta (o Windows pede confirmação de administrador) e reabrir a tela **Geral**, **então** aparece "Algo da permissão sumiu" e **Reinstalar** volta a "Permitido".
5. [ ] **Quando** clicar em **Remover**, **então** aparece "Não permitido" e a pasta some; com um jogo comum, o combo continua fechando como antes.
