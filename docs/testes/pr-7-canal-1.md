# Auxiliar de gatilho e canal (pipe)

- ID ou PR: PR 7
- Versão: —
- Situação: testado no PC

**Antes:** num terminal, `powershell -ExecutionPolicy Bypass -File .\tools\manual-tests\trigger-channel\run.ps1` (não mexe em vídeo, HDR nem RTSS). Em outro terminal comum: `dotnet run --project src\SunshineHelper.Trigger -- start`, `echo $LASTEXITCODE`, o mesmo com `end`.

1. [x] **Dado** o harness aberto, **quando** rodar `start` e `end`, **então** os dois saem com código **0**, sempre (ADR 0002; outro valor aborta a transmissão). _Confirmado em 2026-11-23, com e sem administrador._
2. [x] **Dado** nenhuma variável `SUNSHINE_CLIENT_*`, **quando** rodar `start`, **então** funciona com o perfil padrão do harness.
3. [x] **Dado** nenhum `start` antes, **quando** rodar `end`, **então** responde sem travar nem demorar.
4. [x] **Dado** o terminal do auxiliar **como administrador**, **quando** repetir `start` e `end`, **então** funciona igual (a ACL do pipe deixa o usuário interativo e Administradores).
5. [x] **Dado** o harness fechado, **quando** rodar `start`, **então** o auxiliar desiste em cerca de **2 segundos** e sai com **0**.
