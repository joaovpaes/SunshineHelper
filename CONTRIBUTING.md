# Como contribuir / Contributing

## Getting started

1. **Build:** on Windows with the .NET 10 SDK (the version in `global.json`; NativeAOT publishing also needs the C++ build tools, see "Ambiente" below), run `dotnet build SunshineHelper.sln` from the repository root.
2. **Run the tests:** `dotnet test SunshineHelper.sln`. Rules that change behavior need a test; the CI runs the same checks on `windows-latest`.
3. **Open a PR:** branch from `main` as `type/short-description` (`feat/`, `fix/`, `docs/`, ...), keep it small (about 400 changed lines at most), and use a Conventional Commit title in English.
4. **What the maintainer reviews:** the PR is in scope (see below), has tests, passes the CI, follows the code and UI conventions of this repository, and never leaks secrets or personal data in logs or fixtures. Only the maintainer merges.
5. **Where the decisions live:** the ADRs (architecture decision records) are in [`docs/adr/`](docs/adr/README.md). Project state is in [`docs/ESTADO.md`](docs/ESTADO.md), and the plan is in [`docs/plano/ROADMAP.md`](docs/plano/ROADMAP.md). Most docs are in Portuguese; English is fine in issues and PRs.
6. **Out-of-scope PRs:** scope and goals are in [ADR 0065](docs/adr/0065-visao-e-objetivos-ate-a-primeira-versao-estavel.md). A PR outside them is not a rejection of the idea: the maintainer will point to the ADR, and the scope can be revisited with evidence of use. Open an issue first if you are unsure.
7. **Bringing a new area:** if you bring an area that is outside the scope today (another launcher, Linux as the host, ...), you become its owner: code, tests and upkeep.
8. **Good first issues** and **test reports** are welcome; see [`docs/validacao/`](docs/validacao/modelos-de-issue.md) for the templates.

## Fluxo

1. `main` é protegido: nada entra direto. Todo trabalho acontece em um branch `tipo/descricao-curta` (`feat/`, `fix/`, `docs/`, `test/`, `chore/`, `ci/`, `refactor/`) e vira um Pull Request pequeno (cerca de 400 linhas alteradas, no máximo).
2. Commits seguem [Conventional Commits](https://www.conventionalcommits.org/), em inglês: `feat(display): restore resolution after session end`.
3. Título do PR em inglês; corpo em português (modelo em `.github/PULL_REQUEST_TEMPLATE.md`). Issues podem ser em português ou inglês.
4. O PR só é mesclado (squash) com o CI verde e a aprovação do mantenedor.

## Regras de qualidade

- C# 14 / .NET 10, avisos tratados como erro, formato conforme `.editorconfig` (`dotnet format --verify-no-changes`).
- Cada mudança traz testes. Parser de log: sempre com fixtures em `tests/fixtures/`.
- Nada do ambiente de uma pessoa fica fixo no código (caminhos, GPU, monitor, nomes de aparelho, idioma do Windows).

## Segurança e privacidade

- **Logs do Sunshine contêm segredos** (`rikey`, `uniqueid`, IPs e MACs). Antes de virar fixture, troque esses valores por marcadores (`<REDACTED>`, `192.0.2.x`).
- Nunca commite tokens, chaves, certificados ou binários de build.
- Vulnerabilidades: não abra issue pública; use a aba Security do repositório (aviso privado).

## Ambiente

Windows com .NET 10 SDK (`global.json` fixa a versão mínima). O CI compila e testa em `windows-latest`.

Para publicar os binários NativeAOT (Trigger e auxiliar elevado) no próprio PC: Visual Studio Build Tools 2026 com C++ e o SDK do Windows, e a pasta do `vswhere.exe` (`C:\Program Files (x86)\Microsoft Visual Studio\Installer`) no `PATH`. Só para desenvolvimento; quem usa o app não precisa disso.

## Revisão de PRs de outros colaboradores

Pull requests de colaboradores (não só os que o Claude abre) também passam pela Claude Code: ele lê o diff completo, os arquivos mudados e o resultado do CI, confere contra as regras deste arquivo (convenções de commit, testes, segredos, redação de logs) e aponta problemas, podendo comentar direto no PR.

- A revisão é um apoio ao mantenedor, não o substitui: **o "pode mesclar" continua sendo do mantenedor**, mesmo com CI verde e revisão sem apontamentos.
- Nível de modelo/esforço da revisão: PR com risco de segurança (processos, privilégio elevado, parsing de dados externos como o log do Sunshine, manipulação de estado do sistema) pede **Opus · esforço médio** (esforço alto só se o médio não resolver); PR comum (documentação, testes, módulo isolado, ajuste de UI) fica em **Sonnet · esforço médio**. A tabela completa está no `CLAUDE.md`, "Modelo e esforço por etapa".
