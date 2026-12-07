# 0038. Pacote de diagnóstico v2: coleta de logs das dependências, linha do tempo e resumo, com dados sensíveis ocultos

- Status: aceita (com os limites declarados no adendo)
- Data: 2026-12-05
- Marco: 0.1 · C1 (T9)
- Relacionados: 0014 (relatório de diagnóstico atual), 0037 (testes medidos), 0044 (persistência e logs), pilar P11

## Contexto

Hoje o relatório de diagnóstico do app (tela Geral › Relatório de diagnóstico; `docs/diagnostico.md`) cobre só o
SunshineHelper; o resto chega em prints. O pacote v2 junta num **único arquivo de texto** o que o app e as dependências
registraram no mesmo intervalo, com o resumo no topo.

**Conferido no repositório (PR A6, 2026-12-05):** a linha de comando `SunshineHelper.exe --diagnose` **não existe** no
código, embora o plano diga que já existe. **O T9 precisa criá-la** (com `--horas N`) e atualizar o rótulo do
`bug.yml` que cita o comando (decisão A do autor, PR #184).

## Decisão (planejada)

**Arquivo:** `%LOCALAPPDATA%\SunshineHelper\diagnosticos\diagnostico-AAAAMMDD-HHMM.md` (até cerca de 200 KB):

| Seção | Conteúdo | Limite |
|---|---|---|
| 0 · Cabeçalho | Versão do formato, versão do app, data, fuso, janela coletada (padrão: última sessão; ou 1, 2 ou 24 h), motivo informado | 10 linhas |
| 1 · Resumo | Sessão (aparelho, perfil, duração, aplicação e reversão ok?); itens do painel de saúde com falha; erros e avisos por fonte; os 5 erros distintos mais frequentes agrupados por assinatura ("×37"); métricas da autoverificação; hipóteses simples | 30 linhas |
| 2 · Ambiente | Windows (versão e build), GPU e driver, monitores e modo atual; versões de Sunshine, Playnite (modo, tema, extensões), RTSS, ViGEmBus, driver de monitor aprovado (se houver), .NET; chaves relevantes do `sunshine.conf` (`min_log_level`, `gamepad`, `gamepad_driver`, `global_prep_cmd`, `dd_configuration_option`); nomes e comandos do `apps.json` | 40 linhas |
| 3 · Linha do tempo | Todas as fontes em `hh:mm:ss.fff · fonte · nível · área · mensagem`, mesmo fuso, com marcos | 300 linhas |
| 4 · Trechos por fonte | Só avisos e erros com 5 linhas de contexto; repetições agrupadas | 80 linhas por fonte |
| 5 · Estado | `current-session.json`, `paused.json`, processos relevantes, últimos resultados de foco | 40 linhas |
| 6 · Avisos da coleta | Fontes ausentes, sem permissão ou cortadas (a coleta nunca falha por isso) | — |

Opcional: "incluir arquivos completos" gera também um `.zip` com os logs inteiros, já com os dados ocultos.

**Fontes** (só leitura, sem administrador; cada uma atrás de uma interface comum, testável com arquivos de exemplo):
SunshineHelper (`app.log`, estado, `paused.json`, settings sem segredos, autoverificação); Sunshine (`sunshine.log` na
janela, chaves do `sunshine.conf`, nomes e comandos do `apps.json`; **nunca** `sunshine_state.json` nem credenciais);
Playnite (`playnite.log` e `extensions.log`, modo, tema, extensões); logs de eventos do Windows (falhas de aplicativo e
do .NET dos processos relevantes, reinício do driver de vídeo, erros do serviço do Sunshine); telas, GPU e controle
pelas APIs do Windows; Steam (trechos, só se o jogo veio de lá); driver de monitor virtual aprovado (se houver).

**Privacidade (P11):** antes de gravar, oculta `rikey`, `uniqueid`, IPs (últimos blocos), MACs, o nome do usuário do
Windows nos caminhos, o nome do PC, tokens e senhas. Testes com logs de exemplo cheios de dados falsos sensíveis são um
portão da CI. Antes de enviar, o usuário vê uma tela com o que foi ocultado.

**Gatilhos:** botão "Gerar pacote de diagnóstico" na tela Log, na bandeja, no overlay e no modo resgate; "Marcar
problema" (T3) gera um pacote curto dos últimos 10 minutos; e a linha de comando **`SunshineHelper.exe --diagnose`
(criada pelo T9, com `--horas N`)**, para o Claude gerar e ler **só o Resumo**, sem pedir prints.

**Skill:** o T9 cria a `sh-diagnostico` (leitura na ordem Resumo → Linha do tempo → trechos; quando encaminhar ao
diagnóstico externo e qual pacote pedir).

**Critério de aceite:** nos três cenários do Q0 (jogo comum, administrador, só Playnite), o pacote sai com as fontes
presentes, o resumo aponta o erro injetado e nenhum dado sensível dos exemplos aparece; arquivo abaixo de 200 KB.

## Alternativas consideradas

- **Pedir prints e logs soltos:** gasta tokens, perde a ordem dos eventos e arrisca dados pessoais.
- **Zip com os logs inteiros por padrão:** grande demais para ler; fica só como opção.

## Consequências

- O T9 entrega: coletor e fontes, o arquivo acima, os gatilhos (inclusive o `--diagnose` novo), a skill
  `sh-diagnostico`, o rótulo do `bug.yml` atualizado e `docs/diagnostico.md` revisto.
- Dividido em 4 PRs (decisão do autor, 2026-12-05): T9a núcleo e `--diagnose` (em 2 PRs pelo limite de tamanho); T9b mais fontes e Estado; T9c gatilhos na
  interface e tela do que foi ocultado; T9d skill, `docs/diagnostico.md` e aceite. Sem interruptor: o pacote só lê e
  só roda quando pedido. Padrão do `--diagnose` sem `--horas`: 2 h (a "última sessão" chega com o T9b).
- T9b também em 2 PRs: parte 1, Playnite, seção Estado e ocultação de e-mails; parte 2, eventos do Windows, telas, GPU,
  controle, processos e a janela "última sessão". As linhas de depuração do Playnite ficam fora do pacote.
- A parte 2 virou 2 PRs (decisão do autor, 2026-12-05): 2a, janela "última sessão" e logs de eventos do Windows; 2b,
  telas, GPU, controle e processos. A "última sessão" vai de 2 min antes do início até 10 min depois do fim
  (`session-end` ou a restauração do app), ou até agora se segue aberta; sem sessão em 7 dias, 2 h. Dos logs de eventos
  entram só avisos e erros: falhas e travamentos de Sunshine, Playnite, RTSS e do app, reinício do driver de vídeo e erros
  do serviço do Sunshine. Pacote novo: `System.Diagnostics.EventLog` (Microsoft, MIT), embutido; sem pré-requisito novo.
- T9c em 2 PRs (limite de tamanho): parte 1, botão na tela Log e a lista do que foi ocultado (contagem por tipo; o
  arquivo fica no PC, nada é enviado); parte 2, bandeja e overlay. O gatilho do **modo resgate** vai com o E13 (0.3),
  porque o modo resgate ainda não existe.
- Este ADR passa a "aceita" quando o T9d for mesclado.

## Adendo (2026-12-05, aceito pelo autor): fechamento do T9 e limites declarados

**Problema:** comparando o código mesclado (T9a a T9c) com a tabela acima, parte do planejado não foi entregue.

**Decisão:** aceitar o pacote como está e fechar o T9. Ficam de fora, cada um como ideia a triar: dados da sessão no
resumo (aparelho, perfil, duração, aplicação e reversão); itens do painel de saúde; `settings.json` sem segredos;
trechos da Steam e do driver de monitor virtual; o `.zip` com os logs completos. Métricas da autoverificação e o pacote
curto do "Marcar problema" seguem com T1 e T3; o gatilho do modo resgate, com o E13. O relatório antigo (tela Geral,
ADR 0014) continua no app.

**Aceite:** os três cenários do Q0 (jogo comum, administrador, só Playnite) viraram teste automático com as fontes de
arquivo (app, estado, Sunshine, Playnite): erro injetado no resumo, nenhum dado sensível falso no texto e arquivo abaixo
de 200 KB. Logs de eventos, telas, GPU e controle só se provam no PC (`docs/testes/t9d-aceite-cenarios.md`).

**Risco:** o resumo não diz o aparelho nem o perfil; quem diagnostica pergunta ou usa o relatório antigo.

## Adendo 2 (2026-12-07): `settings.json` no pacote (E44, ideia I5)

**Decisão:** a seção 5 (Estado) passa a trazer o `settings.json` do app, uma linha por chave do primeiro nível, lido
como JSON cru (campos que esta versão não conhece aparecem também, ver Q6). O valor de qualquer chave com palavra de
segredo (token, secret, passw, rikey, uniqueid, apikey, credential, auth), em qualquer nível, vira `<redacted>`; cada linha
é cortada em 240 caracteres e o texto todo ainda passa pelo `LogRedactor` (IPs, e-mails, usuário do Windows). Fonte nova:
`SettingsSource` (só leitura, sem interruptor, como as outras). Retira "`settings.json` sem segredos" da lista de
limites do adendo acima.
