---
name: sh-armadilhas-compilador
description: Armadilhas conhecidas do compilador e do CI do SunshineHelper (C# 14, .NET 10, WPF, avisos como erros) e dependências travadas. Use antes do push de um PR que muda código, quando o compilador, o dotnet format ou a CI der erro, e antes de atualizar CsWin32 ou xunit.v3.
---

# Armadilhas do compilador e do CI

Em sessão local (PC com SDK .NET 10) dá para compilar antes do push; em sessão na nuvem, não. Nos dois casos, quem
confirma é o CI.

## Armadilhas conhecidas

O ambiente do Claude não compila, então cada erro aqui custa um ciclo de CI. Antes de dar push, reler o código novo contra esta lista. Avisos são erros (`TreatWarningsAsErrors`).

- **Ordem dos `using`** (`dotnet format`): `System.*` primeiro, depois `SunshineHelper.*`. Nos testes: `Shouldly`, `SunshineHelper.*`, `Xunit`.
- **CA1305:** texto com número ou data usa `string.Create(CultureInfo.InvariantCulture, $"...")`. Sem interpolação aninhada: calcular antes em variáveis locais (`clientText`, `elapsedText`).
- **CA1861:** array constante em argumento (`new[] { "a", "b" }`) vira campo `static readonly`.
- **CA1826 e CA1859:** usar o indexador ou propriedade em vez de LINQ em lista/array, e o tipo concreto em campo ou variável privada quando der.
- **IDE1006:** campo privado `static readonly` também leva prefixo `_` (`_fakeSecret1`).
- **CA1716:** nome de membro de interface pública não pode ser palavra reservada de outra língua .NET (`Resume`, `Next`, `Stop`...): usar `Unfreeze`, `MoveNext` etc.
- **CA1001 também nos testes:** classe de teste que guarda um campo descartável (`SemaphoreSlim`, serviço `IDisposable`) precisa ser `IDisposable` e descartá-lo.
- **xUnit1051:** nos testes, passar `TestContext.Current.CancellationToken` a quem aceita token.
- **`T?` em tipo valor:** `int?` e `T?` com struct são `Nullable<T>`, não anotação. Conferir `.Value` e `is { } x`. Evitar `new(...)` de tipo-alvo quando o tipo for ambíguo.
- **WPF e WinForms:** nomes ambíguos (`ComboBox`, `MessageBox`) pedem o nome completo (`System.Windows.Controls.ComboBox`). Os usings implícitos do projeto WPF não incluem `System.IO`.
- **Cobertura:** o CI exige 80% em Domain e Application (`scripts/check-coverage.ps1`). Código novo nessas camadas sem teste derruba o CI.
- **gitleaks lê todos os commits do PR**, não só o último. Texto falso de teste que pareça segredo (`rikey=ABC...`) precisa ser plano e de pouca variedade (`qqqqqqqqqqqqqqqq`). Se um valor ruim já entrou num commit, recriar o branch a partir de um commit limpo e abrir outro PR. Nunca force-push nem arquivo de ignorar.
- **Hook de formatação apaga membro privado sem uso (IDE0051/IDE0052):** o `dotnet format` roda depois de cada edição e remove campo, propriedade ou método privado que ainda não tem quem chame. Escreva primeiro quem chama (ou tudo no mesmo arquivo de uma vez) e confira o arquivo se a compilação disser que o nome não existe (E19c-1).
- **BG1002 ou CS2001 num build que passava (sumiu um `.baml` ou `.g.cs`):** dois compiladores no mesmo `obj`. O do editor refaz tudo
  quando o `project.assets.json` muda, e cada troca entre `c:\` e `C:\` no nome da pasta o regrava. PowerShell e Git Bash usam
  `C:\`: script que abre o `dotnet` passa o `cwd` em `C:\` também. Voltou: encerrar só os `dotnet` do MSBuild que esta sessão
  abriu e compilar 2 vezes; na 2ª o arquivo não pode mudar.
- **Actions e permissões:** ação nova fixada por SHA e `permissions:` mínimo por job.
- **CI só roda em PR com base `main`:** não empilhar PRs (a fila por bloco, ADR 0064, respeita a regra: um PR por vez, a partir da `main` atualizada). Depois de outro merge, atualizar o branch (`update-branch`) antes de mesclar.

## Dependências travadas (de propósito)

A trava está em `.github/dependabot.yml` e em `Directory.Packages.props`.

| Pacote | Fica em | Por quê |
|---|---|---|
| `Microsoft.Windows.CsWin32` | 0.3.106 | A 0.3.371 muda as assinaturas geradas (handles `void*`, parâmetros `Span`) e quebra a compilação em cerca de 10 pontos |
| `xunit.v3` | 3.x (hoje 3.2.2) | A 4.x só roda pelo executor Microsoft.Testing.Platform do SDK do .NET 10 |

As ações `github/codeql-action/*` andam juntas num grupo: `init`, `autobuild` e `analyze` precisam da mesma versão.

## Como migrar (só quando o usuário pedir; um PR próprio para cada pacote)

- **CsWin32:** subir a versão em `Directory.Packages.props`, corrigir à mão cada chamada que mudou de assinatura,
  tirar a entrada em `ignore` do `.github/dependabot.yml` e o comentário da trava no mesmo PR.
- **xunit.v3 4.x:** primeiro refazer os passos de teste e de cobertura do CI para o Microsoft.Testing.Platform; depois
  subir a versão e tirar a trava.
- Falhou 2 vezes: parar (`docs/regras/diagnostico-e-falhas.md`).

## Supressões de aviso (registro do item N; conferido em 2026-12-24)

`Nullable`, `TreatWarningsAsErrors` e `AnalysisLevel latest-recommended` estão ligados em `Directory.Build.props`. As
únicas supressões do repositório são estas; nova supressão entra aqui no mesmo PR, com o motivo.

| Onde | Aviso | Por quê |
|---|---|---|
| `App/App.xaml.cs` (atributo na classe) | CA1001 | O campo descartável é liberado em `OnExit`, que o analisador não enxerga |
| `App/App.xaml.cs` (`OnStartup`) | VSTHRD100 | O WPF fixa a assinatura `async void`; o `try/catch` cobre o método inteiro |
| `Application/Overlay/IOverlayClock.cs` | CA1716 | `Start` e `Stop` são o vocabulário de todo temporizador; nenhuma outra linguagem .NET usa a interface |
| `Elevated/ElevatedClose/WindowsElevatedProcessSystem.cs` (2 `#pragma`) | CS0649 | Structs nativos: campos só existem para o layout ou são preenchidos pela chamada nativa |
| `Infrastructure/CloseGame/ProcessTree.cs` (`#pragma`) | CS0649 | Igual: struct preenchido pela chamada nativa, só alguns campos são lidos |
| `.editorconfig`, só em `tests/**` | CA1707 | Nomes de teste com sublinhado, para leitura (convenção do xUnit) |

## Analisadores VS Threading (M13c)
- `Microsoft.VisualStudio.Threading.Analyzers` entra por `GlobalPackageReference` (só compilação). As regras `VSTHRD*` estão em `WarningsNotAsErrors` do `Directory.Build.props` **com a lista de IDs**: o prefixo `VSTHRD` sozinho não vale. Regra nova que quebrar a compilação: acrescentar o ID ali.
- **VSTHRD100, 101 e 110 são erro desde o REF4** (tarefa que ninguém espera): a saída é o `SafeFire`, nunca devolver o ID à lista. `_ = FooAsync()` engana o compilador; quem barra é o `LooseTaskTests`, que barra também relógio sem `SafeFire.Run` e laço sem `SafeFire.RunLoopAsync`. No `Dispatcher`: `InvokeAsync(...).Task.Observe(...)`.
- **`Thread.Sleep`** só nos lugares da lista do `SleepingThreadTests`, todos fora da linha da tela (REF4). Na tela: `await Task.Delay`, e conferir
  depois se a janela ainda é a mesma.
- Linha de base (2026-12-24, só `src`): VSTHRD001 15, 002 6, 003 16, 103 1, 200 2. Código novo não aumenta a conta.
- O CI passa `--exclude-diagnostics VSTHRD...` ao `dotnet format` (sem isso ele reprova os avisos da linha de base); ao limpar uma regra, tire o ID dali também.
- Handler de tela: `private void OnX(...) => _host.Fire(OnXAsync(...), "ui", "OnX");` e a lógica em `OnXAsync`.
- Campo `static readonly` pede o prefixo `_` (IDE1006); o `verificar_rapido.ps1` não pega, só a CI.
