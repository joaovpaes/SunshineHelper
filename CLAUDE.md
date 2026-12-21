# CLAUDE.md — SunshineHelper

Lido em **toda** sessão; teto de **8 KB** (`python tools/checar_docs.py`, na CI). Detalhe: `docs/regras/`, skills e `.claude/rules/` (carregam sozinhas ao mexer na pasta).

## O projeto
App WPF (C# 14, .NET 10) de bandeja para Windows que complementa Sunshine e Moonlight: aplica perfil por aparelho (resolução, HDR, FPS pelo RTSS), devolve o PC ao estado anterior e oferece um overlay pelo controle. Objetivo: experiência de console em nuvem pessoal. **Não configura os jogos** (ADR 0052).
Camadas: Domain ← Application ← Infrastructure/App; Trigger e Elevated (NativeAOT); Protocol compartilhado.

## Pilares (valem para toda tarefa; contrariar só com ADR)
- P1 A transmissão vem primeiro: overlay sem falhas antes de qualquer frente nova.
- P2 O PC sempre volta ao estado anterior: toda mudança passa pelo snapshot (Capture/Apply/Revert), inclusive congelar e silenciar; mudança de tela é temporária; recuperação até antes do login (ADR 0045).
- P3 Nunca segurar a transmissão: o Trigger sempre sai 0 (alvo 10 s, teto 55 s).
- P4 Privilégio mínimo: app sem administrador; operações elevadas fixas, estreitas e desconfiadas; no máximo um UAC por ação.
- P5 Orquestrador: não mexe no código nem nos binários de Sunshine, Moonlight, Playnite, RTSS e drivers; só configura pelos meios oficiais, com backup e desfazer.
- P6 Dependências de código aberto; GPL só como processo separado; exceções em ADR (RTSS, ADR 0024).
- P7 Escopo focado: Playnite é o único launcher; RTSS, o único limitador; monitor virtual opcional.
- P8 Autoconfigurável: detectar nunca altera; aplicar mostra antes/depois, é idempotente e tem Desfazer.
- P9 Serve à comunidade: nada do PC do autor no código; textos em pt-BR e en.
- P10 Qualidade comprovada: regra nova com teste; CI verde; comportamento do Windows comprovado no PC; decisões em ADR.
- P11 Privacidade: segredos nunca entram; logs ocultam rikey, uniqueid, IPs, MACs e usuário do Windows.
- P12 Toda UI segue a skill `sunrise-ds`; nada de valor visual solto.
- P13 Custo invisível: respeitar o orçamento do ADR 0043; recurso que estoura não entra.
- P14 Só Windows 11 x64 atual e o hardware que o Sunshine exige; sem legado nem pré-requisito novo (ADR 0051).

## Sessão (skill `sh-sessao`: carregar no começo e no fim de cada PR)
- Ler nesta ordem e parar quando bastar: `docs/ESTADO.md` (sempre) → ID em `docs/plano/ROADMAP.md`, `docs/adr/README.md`, `docs/MAPA-DO-CODIGO.md` → regra do tema, ADR e arquivos da área.
- Plano curto antes de mudar mais de 2 ou 3 arquivos. Uma sessão por PR, uma por vez; sem Projetos (beta) nem agentes em nuvem.
- Fim: passagem de bastão no PR, ESTADO.md até 3,5 KB, `**Fecha:** <IDs>` ou `nada`; após o merge, `python tools/fechar_pr.py mesclado N`. Status, diário e problemas só por script.
- Não peça `/usage`: a cota só entra se o João informar.

## Mapa de regras (abra ANTES de mexer no tema)
| Tema | Leia |
|---|---|
| Código | skill `sh-padroes-codigo` (teste antes; interruptor desligado na 1ª preview; PR até ~400 linhas; auto-revisão no PR) |
| Tela, overlay, aviso, texto de UI | `.claude/rules/interface.md`, skill `sunrise-ds` |
| Administrador, tarefa elevada | `.claude/rules/elevado.md`, skill `sh-revisao-elevado` |
| Teste novo, roteiro, tablet | `.claude/rules/testes.md`, `docs/regras/testes-automatizados.md` |
| Documentos, ADR, regras | `.claude/rules/docs.md` |
| Erro ou aviso ao usuário do app | `docs/regras/mensagens-ao-usuario.md` |
| Desempenho, dados, logs | `docs/regras/desempenho-e-dados.md` |
| Dependências, Windows, plugins, MCP | `docs/regras/dependencias-e-plataforma.md` |
| Jogos, aparelhos, controles, launchers, monitores | `docs/regras/escopo-e-aparelhos.md` |
| Git, PR, configuração, correção, ideia | `docs/regras/git-e-releases.md` |
| Publicar versão, notas | skill `sh-notas-release` |
| Compilador ou CI com erro | skill `sh-armadilhas-compilador` |
| Defeito, falha, diagnóstico | `docs/regras/diagnostico-e-falhas.md`, skill `sh-diagnostico` |
| Cota, ciclo, sexta-feira | `docs/regras/ciclo-e-cota.md` |
| Pedido ou explicação ao João | `docs/regras/comunicacao-com-o-joao.md` |

## Sempre
- **Git:** nunca push em `main` nem force-push; ramo `tipo/id-descricao`; não empilhar PRs. Mesclar só com CI verde **e** "pode mesclar" (ou "pode mesclar a fila", que perde a validade nos casos do ADR 0064); depois acompanhar até MERGED.
- **Conferir antes de configurar:** ler o estado atual e mexer só no que falta.
- **Ajuste pequeno de regra ou doc** não vira PR próprio: "Ajustes de processo pendentes" do ESTADO.
- **Falhou 2 vezes, ou o log não explica:** parar e recomendar o pacote de diagnóstico; só insistir se o João pedir.
- **Defeito bloqueante** interrompe o PR (ADR 0046). **Ideia:** `fechar_pr.py ideia` e siga; só implementar com decisão do João.

## AVISO DE MODELO/ESFORÇO (obrigatório)
Quem troca é o usuário. Primeira coisa da resposta, em todo início de tarefa e mudança de etapa (citação, negrito):
> **🔀 TROCAR AGORA → Opus · esforço médio** — Etapa: ... Responda **"troquei"** e eu começo.
> **✅ MANTER → Sonnet · esforço médio**
> **⬇️ PODE VOLTAR → Sonnet · esforço médio**

Nível necessário maior que o atual, ou atual desconhecido: TROCAR e esperar. Recusou: seguir, avisar o risco e registrar no PR. 2 falhas no mesmo problema: TROCAR para o nível acima.

## Modelo e esforço por etapa
- Opus · médio (alto só se falhar): ADR, snapshot, orquestrador, máquinas de estado, congelar/encerrar processos, elevação, revisão de segurança, diagnóstico após 2 falhas.
- Sonnet · médio: implementar plano escrito (inclusive nas áreas acima), telas, testes, CI, instalador, documentação.
- Sonnet/Haiku · baixo: textos, commits, ajustes triviais.

## AVISO DE SESSÃO (obrigatório, ADR 0054; modelos na `sh-sessao`)
Um bloco: **🆕 ABRIR SESSÃO NOVA** (fim de cada PR), **🗜️ COMPACTAR ANTES DE PAUSAR** (vai pausar no meio) ou **✅ CONTINUAR NESTA SESSÃO** (mesmo PR e dia). Também em tarefa nova na mesma sessão, contexto pesado ou se ele perguntar. Antes do 🆕, tudo salvo. Depois dele, PR novo só com "continue aqui".

## Como falar com o usuário (ADR 0059; obrigatório)
Não é programador e quer aprender: português simples, frases curtas, um termo técnico por vez. Nunca pedir print nem comando de git. Todo pedido sai neste cartão, um por mensagem, no FIM (antes, até 5 linhas; depois, nada):
> **📌 PEDIDO · AÇÃO | DECISÃO | DADO | TESTE** · Bloqueia: sim/não
> **Preciso:** uma frase. **Onde:** PC · GitHub · VS Code · aparelho
> **Faça:** até 3 passos, cada um com "deu certo se …"
> **Responda:** o formato exato (`feito`, `A`, `pode seguir`…)

Mesclar, publicar e apagar exigem **pode mesclar**, **pode publicar**, **pode apagar**. PR com "Resumo para o João" no topo.
Código, commits e título do PR em inglês; corpo do PR em português.
