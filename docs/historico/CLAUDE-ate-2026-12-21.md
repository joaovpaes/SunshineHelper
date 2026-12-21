> Registro histórico: o `CLAUDE.md` que valeu até 2026-12-21, encurtado no DOC5. **Não é regra.** As regras atuais estão no
> `CLAUDE.md` da raiz, em `.claude/rules/`, em `docs/regras/` e nas skills.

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
3. Sob demanda — regras do tema (`docs/regras/`), ADR completo, `docs/progresso/ABERTOS.md` (problemas em aberto, gerado), `docs/testes/<id>.md`, `.claude/skills/`, só os arquivos
   de código da área no MAPA.
4. Na adaptação (A1 a A10): o briefing do PR, `docs/plano/briefings/PR_<ID>.md` (pasta local, fora do git; nunca
   versionar). Leia só ele; seções citadas ficam em `docs/plano/briefings/secoes/`.
Precisou de algo fora de 0–2 mais de uma vez? Propor um resumo para a camada 2.

## Mapa de regras (abra o arquivo ANTES de mexer no tema; não copie as regras para cá)
| Se a tarefa envolve… | Leia antes |
|---|---|
| Cota, ciclo, janela de 5 h, fechamento do ciclo, sessões curtas, Projetos (beta) | `docs/regras/ciclo-e-cota.md` |
| Erro ou aviso que o usuário do app vê (um leigo precisa entender) | `docs/regras/mensagens-ao-usuario.md` |
| Performance, persistência de dados, logs | `docs/regras/desempenho-e-dados.md` |
| Dependências, pré-requisitos, Windows suportado, plugins e MCP | `docs/regras/dependencias-e-plataforma.md` |
| "Não configura jogos", aparelhos, jogos, controles e launchers de teste, vários monitores | `docs/regras/escopo-e-aparelhos.md` |
| Código novo que exija teste (estudo de automação; só vai ao João o que não dá para automatizar) | `docs/regras/testes-automatizados.md` |
| Git, PR, mesclar, versões, correção bloqueante, ideias | `docs/regras/git-e-releases.md` |
| Defeito, falha repetida, diagnóstico externo | `docs/regras/diagnostico-e-falhas.md` |
| Escrever pedido ao João, cartão, explicar erro | `docs/regras/comunicacao-com-o-joao.md` |
| Escrever código | skill `sh-padroes-codigo` |
| Telas, textos e avisos de UI | skill `sunrise-ds` |
| Publicar versão ou escrever notas | skill `sh-notas-release` |
| Erro de compilador ou de CI | skill `sh-armadilhas-compilador` |
| Defeito, teste que falhou no PC, pacote de diagnóstico | skill `sh-diagnostico` |

**Crescimento:** regra nova de tema específico vai para o arquivo do tema (ou para um arquivo novo em `docs/regras/` com
uma linha nesta tabela), **nunca direto aqui**. Este arquivo tem **teto de 220 linhas** (hoje cerca de 200); ao chegar perto, avise o usuário.

## Cota (resumo; detalhe em `docs/regras/ciclo-e-cota.md`)
- **Ciclo fecha por objetivo** (adendo do ADR 0055, 2026-12-08): o usuário define no começo o que entra; pronto, fecha mesmo que sobre cota (a sobra é folga para correções do dia a dia). Se a cota for o limite, a reserva de fechamento é ~8% (fecha a partir de ~92%; valor a recalibrar com a medição do próximo fechamento).
- Ciclo semanal (a cota reinicia toda sexta às 17h; ADR 0055): **construção** → **fechamento** (notas, issue
  de teste e **preview publicada quando o objetivo estiver pronto**) → **teste** (o usuário usa no dia a dia).
- Você **não vê** a cota (`/usage` é do usuário). **Não peça `/usage` nem rode `fechar_pr.py inicio`** a cada PR: o estudo de cota por PR foi encerrado (adendo 3 do ADR 0055). A cota só é registrada quando o João informar (`--cota`, ou `--semana/--janela`, opcionais); a medição do `fechar_pr.py` fica como recurso opcional (o `cota.log` foi apagado; o histórico está no git). O fechamento a partir de ~92% só vale quando o João avisar que a cota está perto do limite (ou objetivo pronto, ou "fechar o ciclo"): sem PR novo; faça o fechamento.
- Uma sessão nova por PR e uma a cada sexta; uma sessão local por vez; **não usar** Projetos (beta), threads nem agentes
  em nuvem (exceção: sessão na nuvem só para documentação, sem compilar, a pedido do João).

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
  Atualizar a seção Agora do ESTADO.md (até 3,5 KB, conferido por `python tools/checar_docs.py`; excedente para docs/historico/). **Fechar com o aviso de sessão.**
- Todo PR preenche `**Fecha:** <IDs>` ou `nada`; depois do merge, `python tools/fechar_pr.py mesclado N` escreve ROADMAP, diário e `problemas.log` (nunca à mão).
- Outro status, por script, sem ler os arquivos: `python tools/fechar_pr.py ID STATUS --pr N --obs "..."` (`--cota` ou `--semana/--janela` só se o João informar)
  (atualiza o ROADMAP e acrescenta a linha do diário); travamento, CI falhando 2x ou teste do PC falhando:
  `python tools/fechar_pr.py problema ID aberto N "resumo" --evidencia "..."`; ideias: `fechar_pr.py ideia|ideias|ideia-status` (seção "Ideias"). Índices: `python tools/gerar_indices.py`.
  Relatório: fluxo semanal do GitHub ou `python tools/relatorio_progresso.py`.
- Uma sessão por PR (nova a cada PR e a cada sexta); limpar o contexto ao trocar de assunto; plano antes de mudar mais de 2
  ou 3 arquivos.
- **Conferir antes de configurar:** antes de criar ou ajustar qualquer coisa (configuração do GitHub, rótulos,
  modelos de issue, rulesets, hooks, `.claude/settings.json`, arquivos do `ARQUIVOS.md`, ambiente do PC), leia o estado
  atual com comandos só de leitura e mexa **só no que falta ou está diferente**. O que já estava certo vira uma linha
  "já estava pronto" no PR; nunca recriar nem duplicar. Os passos de configuração precisam ser idempotentes.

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
- **O protótipo é o objetivo (João, 2026-12-10):** `C:\Projetos\plano\SunshineHelper_Telas_Prototipo.pdf`
  (42 telas, fora do repositório). Antes de qualquer UI, abrir as páginas da tela e seguir layout, conteúdo e textos dele;
  **não inferir design**: o que o PDF não mostra, contradiz uma regra/ADR ou exige função que não existe, perguntar ao
  João. Pedir a aprovação visual com protótipo e app lado a lado.
- PR que toca UI traz prints do tema claro e do escuro e marca o checklist da skill no corpo do PR.
- Mudanças de comportamento e de visual em PRs separados (marco 0.1 não muda visual; a remodelação é E18 e E19 no 0.2, e as telas novas E20 no 0.3).

## Git, correções e ideias (detalhe em `docs/regras/git-e-releases.md`; ADRs 0040, 0046, 0056)
O usuário não sabe git: o Claude faz tudo e explica em português simples.
- Nunca push em `main` nem force-push. Ramo `tipo/id-descricao`, PR pequeno, squash. Commits e título do PR em inglês (Conventional Commits); corpo em português com ID do plano, ADR e pilares.
- Só mesclar com CI verde **e** "pode mesclar" explícito; depois `gh pr merge --auto --squash` e acompanhar até MERGED. Não empilhar PRs.
- **Fila por bloco (ADR 0064):** "pode mesclar a fila" autoriza mesclar cada PR da fila com CI verde, um por vez, a partir da `main` atualizada; perde a validade nos casos do ADR (escopo, 2 falhas, Elevated/Trigger/admin, UI visível, dependência, interruptor, publicar, apagar, regra/ADR).
- **Ajuste pequeno de regra, skill ou documentação não vira branch/PR/CI próprio:** anote em "Ajustes de processo pendentes" do `docs/ESTADO.md` (máx. 5 linhas) e leve no próximo PR de trabalho; PR só de documentação apenas para limpeza grande e a pedido do João.
- Local primeiro, CI confirma; na nuvem, reler o código contra `sh-armadilhas-compilador` antes do push. CI com erro: só o resumo do job.
- **Conferir antes de configurar:** ler o estado atual (só leitura) e mexer só no que falta; os passos são idempotentes.
- Versões: testar antes de promover; preview só no fechamento do ciclo, depois de `checar_publicacao.py` e do "pode publicar"; notas em inglês primeiro (skill `sh-notas-release`). Ações do GitHub fixadas por SHA.
- **Correção no meio do ciclo (ADR 0046):** bloqueante interrompe o PR atual (rascunho) e abre F-N a partir da `main`, com teste; importante vai ao próximo ciclo; menor, à fila. No máximo 1 PR do plano e 1 de correção abertos.
- **Ideias (ADR 0056):** registre na hora com `fechar_pr.py ideia` e siga a tarefa; só implementa com decisão do usuário. Defeito não é ideia.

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
- **Cota:** só quando o João informar (cartão DADO opcional); sem /usage no início nem no fim de cada PR. Você não vê a cota.
- **Gatilhos (escreva na hora):** o usuário diz que vai pausar ou parar; informa ~92% da semana, o objetivo do ciclo está pronto ou diz "fechar o ciclo";
  sinais de contexto pesado (já houve /compact, mais de um PR na sessão, cerca de 40 trocas, releitura de arquivo grande,
  contradição com decisão anterior). A lista completa e o limite de tokens do `/context` estão em
  `docs/regras/ciclo-e-cota.md`.
- **Quando o usuário perguntar** ("preciso abrir sessão nova?"), responda com um dos blocos.
Antes de pedir 🆕, deixe tudo salvo: `fechar_pr.py` rodado, `ESTADO.md` atualizado (até 3,5 KB), passagem de bastão no PR,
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

## Diagnóstico antes de correção (detalhe em `docs/regras/diagnostico-e-falhas.md`)
- Comportamento do Windows se corrige com evidência do `app.log`; se o log não explica, o primeiro PR adiciona o log.
- Falhou 2 vezes ou o log não explica: **parar**, dizer em uma frase o que tentou e recomendar o pacote de diagnóstico (`diagnostico-*.md`) para a ferramenta externa (Microsoft 365 Copilot). Nunca pedir prints.
- Exceção só a pedido do usuário ("continue tentando"): regras completas no arquivo do tema.

## Como falar com o usuário (modo professor, ADR 0059; obrigatório; detalhe em `docs/regras/comunicacao-com-o-joao.md` e skill `sh-sessao`)
Ele não é programador nem opera o GitHub; quer aprender. Frases curtas, um termo técnico por vez, nomes exatos de botões e pastas. Nunca peça print nem comando de git.
**Todo pedido a ele sai neste cartão, no FIM da mensagem, um por mensagem**; antes dele, no máximo 5 linhas; depois, nada. Pedidos extras vão para "Aguardando o João" no ESTADO.md (máx. 5 linhas).
> **📌 PEDIDO · AÇÃO | DECISÃO | DADO | TESTE** · Bloqueia: sim/não
> **Preciso:** uma frase. **Onde:** PC · GitHub · VS Code · aparelho (AP1…)
> **Faça:** 1) … 2) … 3) … (máx. 3 passos; cada um com "deu certo se …")
> **Responda:** AÇÃO `feito` ou `erro: <texto que apareceu>` · DECISÃO `A`, `B` ou `pode seguir` (= minha recomendação, sempre marcada) · DADO no formato dado, ex.: `AP4, 120 fps, HDR ligado` · TESTE `AP3 ok; AP5 falhou no passo 2` · sem saber: `não sei`
- "ok" e "pode seguir" aprovam só o que está no cartão. Mesclar, publicar e apagar exigem **pode mesclar**, **pode publicar**, **pode apagar**.
- Todo PR traz no topo "Resumo para o João" (até 5 linhas, sem jargão). Check vermelho: explique em português antes de corrigir.

## Congelamento
- Até o fim da adaptação (A10), nenhum PR muda `src/` ou `tests/`. Código do app volta no ciclo C1 do marco 0.1.
- Se uma tarefa exigir mexer no app antes disso, pare e pergunte ao usuário.

## Estilo
Português simples com o usuário (dizer "mesclar" e "versão"). Código, commits e identificadores em inglês.
Textos de UI nos arquivos de idioma (pt-BR e en), com os nomes Xbox dos botões (View, Menu, LS, RS, LB, RB).
