# Auxiliar publicado em NativeAOT

- ID ou PR: PR 7
- Versão: —
- Situação: automatizado
- Destino: TA4: `scripts/ci-smoke-published.ps1` (Trigger publicado sai 0 e dentro do orçamento)

**Antes:** o harness de [pr-7-canal-1](pr-7-canal-1.md) aberto.

1. [ ] **Dado** o auxiliar publicado com `dotnet publish src\SunshineHelper.Trigger --configuration Release --runtime win-x64 -p:PublishAot=true`, **quando** repetir `start` e `end` com o `.exe` publicado, **então** o binário roda na sua máquina e sai com 0.
