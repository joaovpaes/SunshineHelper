---
name: sh-padroes-codigo
description: Padrões de código do SunshineHelper (C# 14, .NET 10, WPF). Use antes de escrever ou alterar qualquer código em src/ ou tests/, e antes de abrir um PR que mude código. Traz uma receita por tipo de peça, a ordem teste antes do código, o interruptor de recurso e a auto-revisão. Não use para documentação pura.
---

# Padrões de código · SunshineHelper

## Quando parar e perguntar (protocolo de escalada)
Pare e pergunte ao usuário quando: o trabalho exige algo fora da issue (escopo novo); mais de 30% do comportamento
não está definido; muda contrato público, formato de arquivo ou comportamento de sessão sem ADR; toca privilégio,
segurança ou dados pessoais; não há como medir um requisito de performance. Pergunte sempre neste formato (curto,
modo professor): **Bloqueio** (ID) · **Pergunta** objetiva · **Opções** A e B com prós e contras · **Recomendação** ·
**O que fica parado** enquanto isso. Nunca pergunte "o que devo fazer?" sem opções.

## Antes de escrever
1. Leia no `docs/MAPA-DO-CODIGO.md` os arquivos de entrada da área; abra só esses.
2. Escolha a receita abaixo pelo tipo de peça.
3. Ache o **exemplo de referência** da receita no MAPA (coluna "Exemplo de referência") e copie a forma, não o
   conteúdo. Se a área ainda não tem exemplo, o primeiro PR que seguir a receita vira o exemplo: registre no MAPA.

## Ordem de trabalho (teste antes do código)
- **Regra nova ou comportamento novo:** escreva primeiro o teste que descreve o critério de aceite da issue, veja-o
  falhar, depois escreva o código mínimo que o faz passar e só então organize.
- **Mudança em código existente sem teste (ex.: OverlayHost):** primeiro **testes de caracterização**, que fotografam o
  comportamento atual. Só depois mova ou altere o código. Se o comportamento muda de propósito, o teste muda no mesmo
  PR, com a razão no Resumo para o João.
- **Comportamento do Windows** (foco, suspender, janelas): teste da lógica com interfaces falsas na Application; a
  parte real fica no adaptador da Infrastructure, coberta pelo roteiro de teste no PC e pela autoverificação.

## Receitas
| Peça | Onde | Regras | Teste |
|---|---|---|---|
| **Regra pura** (decisão, cálculo, máquina de estados) | `SunshineHelper.Domain` | Sem I/O, sem Windows, sem relógio direto (receba `TimeProvider` ou o instante); tipos imutáveis (`record`) quando possível; nada de `static` com estado | xUnit no Domain.Tests; teste antes do código; tempo com FakeTimeProvider |
| **Serviço de aplicação** (orquestra regras e adaptadores) | `SunshineHelper.Application` | Depende só de interfaces; `async` com `CancellationToken` em toda chamada que espera; erros esperados viram resultado, não exceção; log com `LoggerMessage` e código de evento | Application.Tests com fakes das interfaces |
| **Adaptador do Windows** (Win32, arquivos, processos, Sunshine, Playnite) | `SunshineHelper.Infrastructure` | Implementa uma interface da Application; P/Invoke pelo CsWin32; nunca decide regra de negócio; captura só exceções específicas e devolve resultado; tudo que muda o PC passa pelo snapshot (P2) | Testes de contrato com arquivos de exemplo (Verify) quando lê ou gera formato; resto pelo roteiro no PC |
| **Tela ou janela** | `SunshineHelper.App` | ViewModel com CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`); XAML só com chaves do design system (skill `sunrise-ds`); nada de lógica no code-behind além de ligação de eventos de janela | Lógica no ViewModel testada como Application; visual pela checklist da `sunrise-ds` |
| **Trigger** (NativeAOT) | `SunshineHelper.Trigger` | Sem reflexão; sai sempre com código 0 (P3); orçamento de tempo; nunca roda elevado (ADR 0061) | Teste do binário publicado na CI |
| **Auxiliar elevado** (NativeAOT) | `SunshineHelper.Elevated` | Sem reflexão; só a lista fixa de operações (skill `sh-revisao-elevado`) | Elevated.Tests + teste do binário publicado na CI |
| **Script de ferramenta** | `tools/` | Python sem dependências externas ou PowerShell; saída curta (até 20 linhas); nunca falha por arquivo ausente: avisa | Teste rápido com pasta temporária no próprio PR |

## Regras transversais
- **Async:** nada de `async void`, exceto handler de evento da interface, que chama um utilitário de disparo seguro
  que registra exceções. Nada de `.Result` ou `.Wait()`. Tarefa disparada sem `await` só pelo utilitário, o `SafeFire`:
  `Observe` para a tarefa; `Run` para o que um relógio (`CreateTimer`) ou um aviso do Windows chama (erro ali **fecha o
  app**); `RunLoopAsync` para começar um laço que dura o app inteiro. Cada volta do laço aguenta o próprio erro
  (`ObserveAsync`) e a seguinte vem do mesmo jeito.
- **Fora do escopo (ADR 0052):** nada que configure jogos, leia ou edite configuração de jogos, crie perfil por jogo ou
  escolha o "melhor ajuste" por jogo ou aparelho. A ideia vira sugestão (fora do escopo); critério de aceite nunca
  depende de "ficar bom em um jogo".
- **Erros:** `catch (Exception)` só na borda (handler de interface, ponto de entrada, utilitário de disparo), sempre
  com log e código de evento. No resto, capture o tipo específico.
- **Nulos:** `Nullable` ligado; sem `!` para calar aviso sem comentário do motivo.
- **Log:** `LoggerMessage` gerado, com `EventId` da faixa da área (ex.: overlay 2000–2099) e campos nomeados; nada de
  dado sensível (P11).
- **Configuração nova:** campo novo no settings exige subir `schemaVersion`, migração e teste de ida e volta (Q6).
- **Recurso novo que muda comportamento** (congelar, cortina, launchers, ambiente de sessão): atrás de um
  **interruptor de recurso** (abaixo).
- **Pré-requisitos (P14):** hardware = o que o Sunshine exige; sistema = Windows 11 x64 na versão e build mais
  recentes (o ambiente de desenvolvimento e teste). Nada de runtime à parte, driver, hardware ou ajuste manual a mais.
  Sem código de compatibilidade para Windows 10, builds antigas ou Arm64 (fora do escopo); APIs do Windows 11 atual
  podem ser usadas. Se precisar de algo além disso, pare e use o protocolo de escalada.
- **Telas e monitores (ADR 0050):** resolução, HDR e FPS miram o monitor de transmissão pelo ID estável, nunca
  "o principal" nem `\\.\DISPLAYn` fixo; mudança de topologia só temporária e pelo snapshot; taxa de atualização nunca
  muda.
- **Orçamento de performance (P13, ADR 0043; tabela completa em `docs/regras/desempenho-e-dados.md`):** ocioso
  CPU < 0,2% e memória < 350 MB (na CI, recém-aberto, < 120 MB); sessão com overlay fechado CPU < 0,5% (pico < 2%) e GPU 0%; controle em thread própria
  a cada 16 ms sem alocação por leitura; log assíncrono em lote; abrir o overlay < 150 ms; aplicar o perfil < 10 s (teto
  55 s); monitorar processos por evento (consulta periódica só a cada ≥ 2 s). Recurso que estoura não entra.
- **Tamanho:** PR com até cerca de 400 linhas alteradas fora de testes. Se passar, divida: primeiro a estrutura sem
  mudar comportamento, depois a mudança.

## Interruptor de recurso (feature flag)
- Chave booleana em `features` no settings (ex.: `features.freezeBeforeShow`), lida por um serviço `IFeatureFlags` na
  Application; nunca `if` espalhado lendo o arquivo.
- Na tela Geral (PV0b, adendo do ADR 0039), cada chave tem um `FeatureGroup` em `FeatureCatalog`: chave nova de
  lançamento é `Testing` (cartão "Recursos em teste", desligada); provada no aparelho vira `Proven` (ligada, fora da
  tela, removida depois); preferência que fica é `Preference` ("Recursos") e ferramenta de diagnóstico é `Debug`, ambas
  `permanente` no registro.
- **Primeira preview:** a chave vem desligada; o usuário liga para testar. **Preview seguinte:** se o teste passou, vem
  ligada. **Versão estável seguinte:** a chave e o caminho antigo são removidos (registre no ROADMAP como limpeza).
- Desligar a chave volta exatamente ao comportamento anterior, sem reiniciar o app.
- **Registro obrigatório** em `docs/interruptores.md` (uma linha por chave): chave, tipo (`lançamento`, removida depois;
  ou `permanente`, preferência do usuário), o que liga, criada em (versão), **remover até** (versão estável seguinte),
  estado (desligada / ligada / removida). Chave sem linha no registro não entra no PR.
- O fluxo semanal avisa chave de lançamento vencida (versão estável já publicada e chave ainda no código).
- Interruptor não serve para mudança só visual (essa vai por PR com aprovação visual).

## Auto-revisão antes de abrir o PR (rode sozinho e cole o resultado no PR)
- [ ] Peça na camada certa (receita) e sem referência proibida (o teste de arquitetura passa)
- [ ] Teste novo para a regra nova, escrito antes; caracterização antes de mexer em código sem teste
- [ ] Sem `async void` novo, sem `.Result`/`.Wait()`, sem `catch (Exception)` fora da borda
- [ ] Log com `EventId` e sem dado sensível
- [ ] Erro ou aviso ao usuário: um leigo entende (o que houve, por quê, o que ficou valendo, o que fazer); sem código ou
      nome interno; texto nos arquivos de idioma (`docs/regras/mensagens-ao-usuario.md`)
- [ ] Mudança de comportamento atrás de interruptor, desligado na primeira preview e registrado em `docs/interruptores.md`
- [ ] Settings: `schemaVersion` e migração se mudou o formato
- [ ] Custo medido dentro do orçamento de performance (P13), se tocou sessão, controle, overlay ou log
- [ ] Nenhum pré-requisito novo (P14), nenhum código para Windows legado; se mudou requisito, README atualizado
- [ ] Nada que configure jogos ou escolha ajuste por jogo/aparelho (ADR 0052)
- [ ] Li as regras do tema em `.claude/rules/` e `docs/regras/` (Mapa de regras do `CLAUDE.md`), ou não se aplica
- [ ] UI: checklist da `sunrise-ds` (se tocou tela)
- [ ] Até ~400 linhas fora de testes (ou motivo no PR)
- [ ] `verificar_rapido.ps1` verde
- [ ] Bloco "Resumo para o João" e "O que você precisa fazer" preenchidos
