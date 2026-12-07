# CLAUDE.md — SunshineHelper

Instruções para o Claude neste repositório (camada 0: lida em **toda** sessão; o detalhe de cada tema fica em
`docs/regras/`, ver "Mapa de regras"). Regras completas no Projeto do Claude ("regras-git-github.md",
"padrao-modelo-esforco.md"). O Documento de Planejamento (PDF) é referência: não ler inteiro nas sessões.

## O projeto
App WPF (C# 14, .NET 10 LTS) de bandeja para Windows que complementa Sunshine e Moonlight: aplica perfil por aparelho
(resolução, HDR, FPS pelo RTSS), devolve o PC ao estado anterior e oferece um overlay pelo controle. Objetivo: experiência
de console em nuvem pessoal, cobrindo as deficiências da transmissão com complementos de código aberto.
**Limite declarado — não configura os jogos:** o ajuste por jogo e por aparelho é do usuário (ADR 0052).
Camadas: Domain ← Application ← Infrastructure/App; Trigger (NativeAOT) e Protocol compartilhado.

## Pilares (valem para toda tarefa; contrariar só com ADR)
- P1 A experiência de transmissão vem primeiro: overlay sem falhas antes de qualquer frente nova.
- P2 O PC sempre volta ao estado anterior: toda mudança passa pelo snapshot (Capture/Apply/Revert), inclusive congelar e silenciar; mudanças de tela são temporárias (o Windows volta sozinho no reinício); recuperação até antes do login (ADR 0045).
- P3 Nunca segurar a transmissão: o Trigger sempre sai 0 e respeita o orçamento (alvo 10 s, teto 55 s).
- P4 Privilégio mínimo: app sem administrador; operações elevadas fixas, estreitas e desconfiadas; no máximo um UAC por ação.
- P5 Orquestrador, não substituto: não mexe nas dependências (nem código nem binários de Sunshine, Moonlight, Playnite, RTSS, drivers); só configura pelos meios oficiais, com backup e desfazer; os recursos próprios orquestram a transmissão.
- P6 Bundleware de código aberto: GPL só como processo separado; exceções em ADR (RTSS, ADR 0024).
- P7 Escopo focado: Playnite é o único launcher; RTSS o único limitador; monitor virtual opcional; o ajuste interno de cada jogo é do usuário (ADR 0052).
- P8 Autoconfigurável: detectar nunca altera; aplicar mostra antes/depois, é idempotente e tem Desfazer.
- P9 Serve à comunidade: nada do PC do autor fixo no código; textos em pt-BR e en.
- P10 Qualidade comprovada: regra nova com teste; CI verde; comportamento do Windows comprovado no PC; decisões em ADR.
- P11 Segurança e privacidade: segredos nunca entram; logs ocultam rikey, uniqueid, IPs, MACs e usuário do Windows.
- P12 Interface consistente: toda UI segue a skill `sunrise-ds` (linguagem Xbox Series); nada de valor visual solto.
- P13 Custo invisível: performance é requisito. Respeitar o orçamento do ADR 0043; recurso que estoura não entra.
- P14 Pré-requisitos claros: hardware = o que o Sunshine exige; sistema = Windows 11 x64 na versão e build mais
  recentes (o ambiente de desenvolvimento e teste). Sem suporte a legado. O app não acrescenta nada; requisito a mais
  só em recurso opcional e desligado. README e notas de toda versão trazem os pré-requisitos (ADR 0051).

## Memória do projeto (ler nesta ordem e parar quando bastar)
0. Este arquivo (automático).
1. `docs/ESTADO.md` — marco, ciclo, próxima tarefa, bloqueios, resultado do teste no PC. Sempre.
2. Índices — `docs/plano/ROADMAP.md` (IDs M/Q/E e status), `docs/adr/README.md` (índice das decisões, já existe),
   `docs/MAPA-DO-CODIGO.md`.
3. Sob demanda — regras do tema (`docs/regras/`), ADR completo, `docs/testes/<id>.md`, `.claude/skills/`, só os arquivos
   de código da área no MAPA.
4. Na adaptação (A1 a A10): o briefing do PR, `docs/plano/briefings/PR_<ID>.md` (pasta local, fora do git; nunca
   versionar). Leia só ele; seções citadas ficam em `docs/plano/briefings/secoes/`.
Precisou de algo fora de 0–2 mais de uma vez? Propor um resumo para a camada 2.

## Mapa de regras (abra o arquivo ANTES de mexer no tema; não copie as regras para cá)
| Se a tarefa envolve… | Leia antes |
|---|---|
| Cota, ciclo, janela de 5 h, fechamento do ciclo, sessões curtas, Projetos (beta) | `docs/regras/ciclo-e-cota.md` |
| Performance, persistência de dados, logs | `docs/regras/desempenho-e-dados.md` |
| Dependências, pré-requisitos, Windows suportado, plugins e MCP | `docs/regras/dependencias-e-plataforma.md` |
| "Não configura jogos", aparelhos, jogos, controles e launchers de teste, vários monitores | `docs/regras/escopo-e-aparelhos.md` |
| Código novo que exija teste (estudo de automação; só vai ao João o que não dá para automatizar) | `docs/regras/testes-automatizados.md` |
| Escrever código | skill `sh-padroes-codigo` |
| Telas, textos e avisos de UI | skill `sunrise-ds` |
| Publicar versão ou escrever notas | skill `sh-notas-release` |
| Erro de compilador ou de CI | skill `sh-armadilhas-compilador` |
| Defeito, teste que falhou no PC, pacote de diagnóstico | skill `sh-diagnostico` |

**Crescimento:** regra nova de tema específico vai para o arquivo do tema (ou para um arquivo novo em `docs/regras/` com
uma linha nesta tabela), **nunca direto aqui**. Este arquivo tem **teto de 220 linhas** (hoje cerca de 200); ao chegar perto, avise o usuário.

## Cota (resumo; detalhe em `docs/regras/ciclo-e-cota.md`)
- Ciclo semanal (a cota reinicia toda sexta às 17h; ADR 0055): **construção** → **fechamento** (últimos ~15%: notas, issue
  de teste e **preview publicada antes de a cota acabar**) → **teste** (o usuário usa no dia a dia).
- Você **não vê** a cota (`/usage` é do usuário): no fim de cada PR peça "digite /usage e me diga a % da semana e da
  janela de 5 h" e grave com `fechar_pr.py --cota`. Com ~85% da semana (ou "fechar o ciclo"): sem PR novo; faça o
  fechamento.
- Uma sessão nova por PR e uma a cada sexta; uma sessão local por vez; **não usar** Projetos (beta), threads nem agentes
  em nuvem.

## Scripts por PR (quando cada um passa a existir)
Antes do PR indicado o script **não existe**: não o rode e faça à mão o que ele faria (as regras que o citam valem só
depois disso).
| Script | Existe a partir de | Antes disso |
|---|---|---|
| `tools/relatorio_progresso.py` | A2 | — |
| `tools/gerar_indices.py` | A4 | atualize o índice de testes à mão |
| `tools/fechar_pr.py`, `tools/conferir_ambiente.py`, `tools/verificar_rapido.ps1` (e os hooks) | A9 | ESTADO.md, diário e ROADMAP à mão; sem hook |
| `tools/checar_publicacao.py`, `tools/ler_teste_semana.py` | A10 | lista de publicação e leitura da issue à mão |
| `tools/simular_sessao.ps1` | C2 (código) | — |
| `tools/testar_ui.ps1`, `tools/aceitar_visual.ps1` | 0.2 (E37) | — |

## Protocolo de sessão
- Início: aviso de modelo/esforço e aviso de sessão → ler ESTADO → localizar o ID no ROADMAP → consultar o índice de ADRs (`docs/adr/README.md`) e o MAPA → plano curto.
- Fim (passagem de bastão, no corpo do PR): feito · decisões · pendente · próximo passo · arquivos tocados · roteiro.
  Atualizar a seção Agora do ESTADO.md (máx. ~3 KB; excedente para docs/historico/). **Fechar com o aviso de sessão.**
- Status e progresso por script, sem ler os arquivos: `python tools/fechar_pr.py ID STATUS --pr N --cota X% --obs "..."`
  (atualiza o ROADMAP e acrescenta a linha do diário); travamento, CI falhando 2x ou teste do PC falhando:
  `python tools/fechar_pr.py problema ID aberto N "resumo" --evidencia "..."`; ideias: `fechar_pr.py ideia|ideias|ideia-status` (seção "Ideias"). Índices: `python tools/gerar_indices.py`.
  Relatório: fluxo semanal do GitHub ou `python tools/relatorio_progresso.py`.
- Uma sessão por PR (nova a cada PR e a cada sexta); limpar o contexto ao trocar de assunto; plano antes de mudar mais de 2
  ou 3 arquivos.
- **Conferir antes de configurar:** antes de criar ou ajustar qualquer coisa (configuração do GitHub, rótulos,
  modelos de issue, rulesets, hooks, `.claude/settings.json`, arquivos do `ARQUIVOS.md`, ambiente do PC), leia o estado
  atual com comandos só de leitura e mexa **só no que falta ou está diferente**. O que já estava certo vira uma linha
  "já estava pronto" no PR; nunca recriar nem duplicar. Os passos de configuração precisam ser idempotentes.

## Correções no meio do ciclo (ADR 0046)
- **Bloqueante:**
  1. guarde o PR atual como rascunho;
  2. abra uma correção pequena a partir da `main` (ID F-N), com teste que reproduz o problema;
  3. depois de mesclar, retome o PR guardado.
- **Importante:** primeira tarefa do próximo ciclo. **Menor:** fila.
- A correção sai do orçamento de construção (75%), sem reserva à parte (ADR 0055); bloqueante primeiro. Bloqueante achado na fase de teste é a primeira tarefa do próximo ciclo.
- No máximo 1 PR do plano e 1 de correção abertos ao mesmo tempo.

## Ideias (ADR 0056)
- Ideia nova, do usuário ou sua: registre na hora (`python tools/fechar_pr.py ideia "resumo" --origem usuario|claude|teste --marco X`) e siga a tarefa; não implemente e não deixe só em "Sugestões". Se contrariar um ADR ou pilar, cite qual no resumo.
- Triagem na abertura de cada ciclo: `fechar_pr.py ideias` e `gh issue list --label ideia --state open`; uma por vez, pergunte o destino (aceita → novo E ou M no ROADMAP com marco, via `ideia-status`; depois; descartada; fora-do-escopo). Nada é implementado sem a decisão do usuário.
- Defeito não é ideia: vai para `problema` (gravidade).

## Código (PC1 a PC5)
- Antes de escrever código: carregar a skill `sh-padroes-codigo` e seguir a receita do tipo de peça e o exemplo de
  referência apontado no MAPA.
- Teste antes do código em regras novas; testes de caracterização antes de mexer em código sem teste.
- Mudança de comportamento atrás de interruptor de recurso, desligado na primeira preview.
- PR com até ~400 linhas fora de testes; maior, dividir (a CI avisa).
- Antes de abrir o PR: rodar a auto-revisão da skill e colar o resultado no PR.

## Interface (UI)
- Toda tela, controle, overlay, aviso ou texto de UI: carregar a skill `sunrise-ds` e seguir as regras dela
  (tokens, temas claro e escuro, contraste AA, foco no estilo Xbox, alinhamento, glifos do controle, respiro).
- Nunca cor, tamanho, raio, fonte ou duração literal no XAML/C#: só chaves dos dicionários de tema (`Color.*`,
  `Brush.*`, `Space.*`, `Radius.*`, `FontSize.*`, `Motion.*`). Faltou chave: propor no PR e atualizar `tokens.json`.
- PR que toca UI traz prints do tema claro e do escuro e marca o checklist da skill no corpo do PR.
- Mudanças de comportamento e de visual em PRs separados (marco 0.1 não muda visual; a remodelação é E18 e E19 no 0.2, e as telas novas E20 no 0.3).

## Git (o usuário não sabe git: o Claude faz tudo e explica em português simples)
- Nunca push em `main` nem force-push. Ramo `tipo/id-descricao` (ex.: `feat/q2-freeze-before-show`), PR pequeno, squash.
- Commits e título do PR em inglês (Conventional Commits); corpo em português: O que mudou / Por quê / Como testar /
  Riscos / O que o usuário precisa fazer / Passagem de bastão. Citar ID do plano, ADR e pilares tocados.
- Só mesclar com CI verde **e** "pode mesclar" explícito. Não empilhar PRs; atualizar o ramo após outro merge.
- Local primeiro, CI confirma: em sessão local (PC com SDK .NET 10), o hook roda `tools/verificar_rapido.ps1` antes de
  `git push`/`gh pr create` e bloqueia com os erros resumidos. Em sessão na nuvem (sem compilar), reler o código contra
  a skill `sh-armadilhas-compilador` antes do push e deixar o CI compilar.
- CI com erro: ler só o resumo do job (até 20 linhas), nunca o log inteiro. Saídas sempre curtas (`-v q`, erros apenas).
- Depois do "pode mesclar": `gh pr merge --auto --squash` e **continuar acompanhando** (Monitor em `gh pr view`/`gh pr checks`) até o estado ser MERGED; conflito ou check vermelho: resolver e acompanhar de novo. Só então dizer "mesclado".
- Dependências são do Dependabot (patch e minor mesclam sozinhos); só tratar major quando o usuário pedir.
- Versões (ADR 0040, skill `sh-notas-release`): testar antes de promover. Preview no **fechamento do ciclo**, só depois de
  `python tools/checar_publicacao.py <etiqueta>` e do "pode publicar"; candidata (rc) no fim do marco e estável do mesmo
  commit, só com "pode promover". Número nunca reaproveitado. Notas em `docs/releases/<etiqueta>.md` no formato do
  `_modelo.md` (**inglês primeiro, depois português**), com Requirements, Known limits, Devices tested e Games tested (modelo na skill).
  Depois de funcionalidade grande, conferir README e guia contra o código (PR de docs pequeno).
- Ações do GitHub fixadas por SHA; `permissions:` mínimo por job.

## AVISO DE TROCA DE MODELO/ESFORÇO (obrigatório)
O Claude não troca o próprio modelo nem o esforço; quem troca é o usuário. Em todo início de tarefa e em toda mudança
de etapa, a primeira coisa da resposta é um destes blocos (citação, negrito):
> **🔀 TROCAR AGORA → Opus · esforço médio** — Etapa: ... Responda **"troquei"** e eu começo.
> **✅ MANTER → Sonnet · esforço médio**
> **⬇️ PODE VOLTAR → Sonnet · esforço médio**
- Nível necessário maior que o atual, ou desconhecido: TROCAR AGORA e esperar o "troquei". Não adivinhar.
- Usuário recusou: seguir, avisar o risco em uma frase e registrar no PR.
- Falhou 2 vezes no mesmo problema: TROCAR AGORA para o nível acima.

## AVISO DE SESSÃO (obrigatório, ADR 0054)
O Claude não abre nem fecha sessões: quem abre é o usuário (VS Code: nova sessão ou /clear; aba Code: </> › Criar). O Claude diz **quando**, no mesmo
estilo do aviso de modelo. Ele **não vê** o medidor de contexto nem o relógio; por isso o aviso nasce de **eventos**
(abaixo) e, na dúvida, ele pede: "digite /context e me diga o total de tokens".
Blocos (citação, negrito, uma linha de motivo):
> **🆕 ABRIR SESSÃO NOVA** — Motivo: ... Tudo salvo (ESTADO.md, PR #N). **Como:** VS Code: Ctrl+Shift+P › Claude Code › nova sessão (ou /clear); aba Code: </> › Criar (mesma pasta). **Modelo sugerido:** Sonnet · médio. **Primeira mensagem:** `Sessão do PR <ID>. Leia docs/ESTADO.md e docs/plano/briefings/PR_<ID>.md e siga o briefing à risca.` (depois da adaptação: `continue a partir do ESTADO.md; próximo: <ID>`)
> **🗜️ COMPACTAR ANTES DE PAUSAR** — Motivo: ... ESTADO.md atualizado. Digite /compact antes de sair; ao voltar com o PR concluído, abra sessão nova.
> **✅ CONTINUAR NESTA SESSÃO** — Motivo: mesmo PR e mesmo dia.
Quando escrever:
- **Sempre:** ao **fim de cada PR** (depois de `fechar_pr.py`), o 🆕; só use ✅ se o próximo passo ainda for do mesmo PR
  (correção de CI, ajuste pedido na revisão). E ao **começar uma tarefa nova numa sessão que já teve outra**, ao lado do aviso de modelo (em sessão recém-aberta, nada).
- **Cota no fim de cada PR:** junto do aviso, peça "digite /usage e me diga a % da semana e da janela de 5 h" (você não vê
  a cota) e grave com `fechar_pr.py --cota`.
- **Gatilhos (escreva na hora):** o usuário diz que vai pausar ou parar; informa ~85% da semana ou diz "fechar o ciclo";
  sinais de contexto pesado (já houve /compact, mais de um PR na sessão, cerca de 40 trocas, releitura de arquivo grande,
  contradição com decisão anterior). A lista completa e o limite de tokens do `/context` estão em
  `docs/regras/ciclo-e-cota.md`.
- **Quando o usuário perguntar** ("preciso abrir sessão nova?"), responda com um dos blocos.
Antes de pedir 🆕, deixe tudo salvo: `fechar_pr.py` rodado, `ESTADO.md` atualizado (máx. ~3 KB), passagem de bastão no PR,
ramo enviado e nada pendente no PC (`git status` limpo). Se algo faltar, faça primeiro e diga.
Se o usuário disser "continue aqui": continue, avise o custo em uma frase e registre "sessão mantida a pedido" na
passagem de bastão. Nunca comece o PR seguinte na mesma sessão depois de um 🆕 sem esse "continue aqui".
Na sessão nova, a primeira resposta lê o `ESTADO.md`, diz onde parou e traz o aviso de modelo.

## Modelo e esforço por etapa (ajustado ao Claude Pro)
- Opus (médio; alto só se falhar): decidir — ADR, plano de mudança em snapshot, orquestrador, máquinas de estado,
  congelamento e encerramento de processos, elevação e setup elevado; revisão de segurança; diagnóstico após 2 falhas.
- Sonnet · médio: implementar a partir do plano escrito (inclusive nas áreas acima), módulos, telas WPF no Sunrise DS,
  testes, CI, instalador, smart wizard, documentação.
- Sonnet/Haiku · baixo: textos, commits, ajustes triviais.

## Diagnóstico antes de correção
- Comportamento do Windows se corrige com evidência do `app.log`; se o log não explica, o primeiro PR adiciona o log.
- Falhou 2 vezes ou o log não explica: **parar** (é a economia padrão), dizer em uma frase o que tentou e recomendar ao
  usuário que gere o pacote de diagnóstico e o envie à **ferramenta de diagnóstico externo**: o Microsoft 365 Copilot
  que ele usa no chat (`docs/diagnostico.md`). Lembrar o usuário de conferir o arquivo antes de compartilhar.
- **Exceção, só a pedido do usuário** ("continue tentando"; ele pode não ter outra LLM à mão): siga **sem pedir de
  novo**. Cada tentativa **muda de abordagem** (nunca repita a anterior), vira uma linha (`fechar_pr.py problema ID
  aberto N ...`) e, a cada 2 tentativas, escreva **uma linha** de situação, sem parar. Vale só para aquele problema.
  Pare se resolver, se o usuário mandar parar, se o fechamento do ciclo começar (~85%) ou se a janela de 5 h acabar. O
  aviso de troca de modelo (2 falhas → nível acima) continua valendo.
- Ao pedir o diagnóstico externo, diga exatamente o que enviar: o pacote (`diagnostico-*.md`, botão "Gerar pacote de
  diagnóstico", tela Log), uma frase do problema e, se útil, o `relatorio-progresso.log`. Nunca peça prints.

## Como falar com o usuário (modo professor; PEDIDO AO JOÃO, ADR 0059; obrigatório)
Ele não é programador nem opera o GitHub; quer aprender. Frases curtas, um termo técnico por vez (explique na primeira vez,
com uma comparação do dia a dia), nomes exatos de botões e pastas. Nunca peça print nem comando de git; o texto a colar vem exato.
**Todo pedido a ele sai neste cartão, no FIM da mensagem, um por mensagem** (vários assuntos: o mais bloqueante primeiro; o
resto vai para "Aguardando o João" no ESTADO.md, máx. 5 linhas). Antes do cartão, no máximo 5 linhas (feito · falta); depois, nada.
> **📌 PEDIDO · AÇÃO | DECISÃO | DADO | TESTE** · Bloqueia: sim/não
> **Preciso:** uma frase. **Onde:** PC · GitHub · VS Code · aparelho (AP1…)
> **Faça:** 1) … 2) … 3) … (máx. 3 passos; cada um com "deu certo se …")
> **Responda:** AÇÃO `feito` ou `erro: <texto que apareceu>` · DECISÃO `A`, `B` ou `pode seguir` (= minha recomendação, sempre marcada) · DADO no formato dado, ex.: `semana 62%, janela 40%` · TESTE `AP3 ok; AP5 falhou no passo 2` · sem saber: `não sei`
- "ok" e "pode seguir" aprovam só o que está no cartão. Mesclar, publicar e apagar exigem **pode mesclar**, **pode publicar**, **pode apagar**.
- Sem resposta: não repita; siga o que não depende dele e deixe em "Aguardando o João" (mostre a lista ao abrir sessão nova).
- Mais de 3 passos: vira checklist em arquivo ou issue; o cartão só aponta e pede `testei: N ok, M falhas`.
- Antes de uma sequência de permissões do Claude Code, diga em uma linha o que vai pedir e que é seguro permitir.
- Check vermelho ou erro: explique primeiro em português, depois corrija. "Explique melhor": refaça mais simples, não mais longo.
- Todo PR traz no topo "Resumo para o João" (o que mudou, por quê, o que testar, risco; até 5 linhas sem jargão). Detalhe: skill `sh-sessao`.

## Congelamento
- Até o fim da adaptação (A10), nenhum PR muda `src/` ou `tests/`. Código do app volta no ciclo C1 do marco 0.1.
- Se uma tarefa exigir mexer no app antes disso, pare e pergunte ao usuário.

## Estilo
Português simples com o usuário (dizer "mesclar" e "versão"). Código, commits e identificadores em inglês.
Textos de UI nos arquivos de idioma (pt-BR e en), com os nomes Xbox dos botões (View, Menu, LS, RS, LB, RB).
