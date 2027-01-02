# Roadmap

Fonte da verdade de status (camada 2). Status possíveis: **a fazer · em andamento · feito · testado no PC**.
Tipo: **M** melhoria, **Q** correção do overlay, **E** épico ou entrega; "—" para os demais prefixos (T, PF, S e outros).
As referências "seção N" apontam para o documento da adaptação. Decisões: `docs/adr/README.md`.
**Itens feitos, marco 0.1 e lista M1 a M24:** `docs/historico/ROADMAP-feitos-ate-2026-12-08.md` e `ROADMAP-feitos-ate-2026-12-20.md` (mesmas colunas; dependências que citam esses IDs se resolvem lá). Aqui ficam só os itens a fazer, em andamento ou bloqueados.

## Objetivos (ADR 0065)

| Objetivo | Critério | IDs principais |
|---|---|---|
| 1. Configuração fácil e estável, com transmissão consistente (prioridade) | PC pronto em menos de 15 min; monitor volta sozinho em 20 de 20 quedas; frame pacing regular em 60, 90 e 120 fps com RTSS | E4, E5, E21, E22, E52, E55, S-ADB, E48 |
| 2. Controlar o PC inteiro pelo controle (diferencial) | Os três problemas do overlay resolvidos | E1, Q4, M9 |
| 3. Chegar aos usuários | Relatos de 2 ou 3 testadores de fora | E36, SITE1 a SITE4 (e `docs/validacao/`) |
| 4. Confiança e colaboração | SmartScreen sem aviso; primeiro colaborador externo | SS1, SS4, E42 (e `CONTRIBUTING.md`) |

## Marco 0.2 — Transições (uma preview ao fim de cada bloco; versão estável `0.2.0`)

Plano da revisão 40, ajustado pelo João em 2026-12-20 e em 2026-12-23. Ordem: **Fase 0** (documentação e evidência) → **Fase 1**
(defeitos e funções que faltam, em previews) → **Antes do refino** (#584, D-E2E-RESOLUCOES, e FL1) → **Refino** → **Fluidez** →
**Controle** (do estado do app) → `v0.2.0-rc.1` → `v0.2.0` (o mesmo commit da candidata). A linha de base do Refino é um teste completo
depois do FL1, com o app no formato publicado. Causa, prova, código e decisões de cada etapa nova: `docs/plano/plano-2026-12-23.md`.
Itens feitos do marco: `docs/historico/ROADMAP-feitos-ate-2026-12-20.md`.

**Portão da `v0.2.0-rc.1`:** nenhum defeito alto aberto, e os médios só com decisão registrada; dois testes completos
seguidos no AP4 sem falha do app; overlay com p95 < 150 ms (jogo comum e de administrador); nenhum quadro > 250 ms nas
telas do overlay, **sem contar os quadros durante uma troca de tela (resolução, HDR)**; interruptores no estado final (PV0);
L1 e L2 obrigatórios e nenhum teste novo em quarentena; depois do refino, o teste completo igual ao da linha de base e tempos
não piores que 10%; PF4 no orçamento; 15 min de uso livre do João; notas com os pré-requisitos (ADR 0051).

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| DOC1 | Dieta do `docs/ESTADO.md` (até 3 KB; texto antigo em `docs/historico/`) | — | 0.2 | Fase 0 | feito | — | — | — |
| DOC2 | `docs/progresso/ABERTOS.md` gerado do `problemas.log` (`tools/gerar_abertos.py`, com teste) | — | 0.2 | Fase 0 | feito | — | — | — |
| DOC4 | ROADMAP só com itens abertos; marco publicado em `docs/historico/`; lista "não agora" (NB6) | — | 0.2 | Fase 0 | feito | — | — | — |
| DOC9 | Apagar o `cota.log` (os scripts aceitam a falta dele) | — | 0.2 | Fase 0 | feito | — | 0055 | — |
| DOC3 | Campo `Fecha: <ID>` no modelo de PR; `tools/fechar_pr.py` escreve as linhas do `problemas.log` e do `diario.log` | — | 0.2 | Fase 0 | feito | — | — | — |
| DOC6 | `tools/checar_docs.py` na CI: ESTADO até 3,5 KB, IDs citados existem, ESTADO coerente com o ABERTOS; o limite do CLAUDE.md entra com o DOC5 | — | 0.2 | Fase 0 | feito | — | — | — |
| DOC5 | CLAUDE.md até 8 KB; regras por área em `.claude/rules/*.md` com `paths` (interface, elevado, testes, docs), com tabela de conferência no PR; tirar a seção "Congelamento", vencida. Tema sem pasta (cota, comunicação) continua em `docs/regras/` | — | 0.2 | Fase 0 | feito | — | — | — |
| CI1 | Quarentena: teste instável com ID no `problemas.log` roda em job separado, que não bloqueia; sai depois de 20 execuções verdes | — | 0.2 | Fase 0 | feito | — | 0036 | — |
| CI2 | Evidência em toda falha da CI (TRX, prints do FlaUI, imagens do teste de pixels, `app.log` de teste, `perf-smoke.json`); `--blame-hang-timeout` e `--blame-crash` | — | 0.2 | Fase 0 | feito | — | 0036 | — |
| EV1 | Pacote por execução do `tools/tablet_e2e.ps1`: `results.json` (caso, resultado, tempos, commit, versão), trecho do `app.log` por caso, logcat com dados ocultos, prints só na falha. Formato interno da bancada, sem promessa de compatibilidade | — | 0.2 | Fase 0 | feito | — | — | — |
| EV2 | Resumo de até 3 KB com a diferença contra a execução anterior (novo, consertado, persistente) | — | 0.2 | Fase 0 | feito | EV1 | — | — |
| EV6 | Métricas no resumo: abertura do overlay (1ª e seguintes; comum e administrador; mediana e p95) e quadros > 100 ms por tela, com as trocas de tela à parte | — | 0.2 | Fase 0 | feito | EV1 | — | — |
| PV0 | **Decisão do João (2026-12-21):** todos os interruptores provados vêm ligados de fábrica, menos `diagnostics.markProblem`; extensão 1.5.0 lê chave ausente como ligada (adendo do ADR 0035) | — | 0.2 | Fase 1 | feito | — | 0035 | — |
| PV0b | Tela Geral com três grupos: **Recursos** (preferências permanentes: silenciar o Playnite, launchers, mouse, barra, tela preta), **Recursos em teste** (só o que ainda não passou no aparelho; escondido quando vazio) e **Debug** (`markProblem`, `eventIds`); regra na skill `sh-padroes-codigo` e ADR | — | 0.2 | Fase 1 | feito | PV0 | — | — |
| PV13 | Remover os interruptores de lançamento já provados e o caminho antigo, em PRs por área (overlay; Playnite e porteiro; telas e experiência); extensão sem as chaves que lê sozinha. Antes da `rc.1` (João, 2026-12-21) | — | 0.2 | Fase 1 | feito | PV0b | — | — |
| PV14 | D-SESSAO-APP-DESKTOP: ocultar mouse, barra e tela preta só na transmissão do Playnite (com o porteiro), não no app Desktop. Antes da `preview.8` | — | 0.2 | Fase 1 | feito | PV0 | 0034 | — |
| PV2 | Abertura do overlay com jogo (D-OVERLAY-PRIMEIRA-ABERTURA): preparar enquanto o combo é segurado (proposta); fechar sem travar a animação (D-OVERLAY-FECHAR-TRAVA) | — | 0.2 | Fase 1 | feito | — | 0029 | — |
| PV3 | Telas Ajustes e Perfis do overlay com quadros longos (D-OVERLAY-AJUSTES-TRAVA): medir por tela e corrigir o mais lento | — | 0.2 | Fase 1 | feito | EV6 | — | — |
| PV6 | E23-AVISO-INICIO: fechar ou reproduzir com o log novo | — | 0.2 | Fase 1 | feito | — | — | — |
| PV8 | Triagem com o João: D-MUSICA-TELA, D-SAIR-JOGO-ABERTO, D-DIAG-SETTINGS-BOM e A7 (fechar, adiar com motivo ou corrigir) | — | 0.2 | Fase 1 | feito | — | — | — |
| PV9 | Relógio do Playnite atrás do cartão de espera do controle: decisão do João | — | 0.2 | Fase 1 | feito | — | — | — |
| PV10 | I29, aviso quando um item do perfil falha no começo da transmissão: decisão do João | — | 0.2 | Fase 1 | feito | — | — | — |
| PV11 | CT1: autoverificação, pacote de diagnóstico e aviso em linguagem simples quando o Sunshine não usa `gamepad_driver = vigembus` com `gamepad = x360`, ou o ViGEmBus não está instalado | — | 0.2 | Fase 1 | feito | — | 0042 | — |
| PV12 | Playnite em modo janela antes da transmissão: a tela cheia às vezes fecha e abre de novo no começo; reproduzir no AP4 com `-DesktopFirst`; corrigir ou documentar | — | 0.2 | Fase 1 | feito | — | 0062 | — |
| I41 | Ocultar o mouse na transmissão: I41a ponteiros transparentes pelo snapshot (`session-cursor`, `transitions.hideCursor` desligado); I41b aba "Ajustes e recursos" do overlay (Tela; Recursos: RTSS sai de Atalhos e entra a chave "Mouse"), com protótipo e aprovação visual | — | 0.2 | Fase 1 | feito | — | 0066 | — |
| I42 | **Criar perfil pelo overlay** para o aparelho que está usando o perfil padrão: nome do aparelho, ajustes em uso, confirmação; o perfil padrão não muda. Antes do código: adendo ao ADR 0023 (hoje, criar perfil é só pela tela Perfis) e desenho da tela aprovado pelo João | — | 0.2 | Fase 1 | testado no PC | — | 0023 | — |
| I43 | **Encerrar sessão pelo overlay** (opção A do João, 2026-12-21), em três PRs: **I43a** (mesclado, #532; testado no celular, 2026-12-21) linha "Encerrar sessão" na aba Início, com pergunta (A encerra, B cancela): fecha o jogo, pede ao Playnite `--shutdown`, o porteiro termina e o Sunshine encerra a transmissão, sem a senha do Sunshine; se o jogo não fechar, nada é forçado e a tela avisa; **I43c** (mesclado, #534; testado no celular, 2026-12-21) espera até 45 s o jogo que já fechou a janela, sem mouse nem aviso por cima da cortina, e cortina ao sair pelo Playnite; **I43b** (mesclado, #533) cortina de saída, com desenho aprovado antes (o protótipo não tem). Antes do código: ADR e prova da sequência num aparelho | — | 0.2 | Fase 1 | em andamento | #532 | 0068, 0062, 0016, 0034 | — |
| E18 | Sunrise DS · temas e controles base (seção 10.3); as mudanças aparecem como diferenças visuais aprovadas pelo autor; **ícone do app e da bandeja, marca unificada, editor de perfil e o campo `curtain` do perfil (seção 38)**; corrigir as 3 exceções do L1 (`docs/progresso/problemas.log`, A7) | E | 0.2 | Fase 1 | feito | E37 | 0033, 0060 | — |
| E23 | **Cortina de transição**: conectar, iniciar, fechar e forçar fechamento sem o Windows aparecer; launcher pedindo atenção; início cancelado ou sem janela → "Voltar ao Playnite" (seção 11.1); **cartões com 4 fontes de capa e cache (seção 38.3)**. Falta a saída da cortina quando a pessoa fecha a loja (CE2) | E | 0.2 | Fase 1 | feito | E12, S1 | 0034, 0060 | — |
| E24 | **Launchers silenciosos**: detecção pelo próprio app e abertura silenciosa por launcher no início da sessão; fechamento gracioso e com atraso no fim; **só o Steam liga por padrão** (testado); os previstos (GOG, EA, Ubisoft, Epic, Battle.net e, no E24d, Riot, CD Projekt RED, Rockstar, Amazon, itch.io e HoYoPlay) ficam desligados e etiquetados em Geral › Lojas de jogos; o app Xbox só tem a cortina (seções 11.1 e 34) | E | 0.2 | Fase 1 | feito | S3 | 0034, 0057 | — |
| FL1 | **Soltar o freio do RTSS no overlay** (D-RTSS-FREIA-OVERLAY): o pacote deixa o `PresentationFramework.dll` fora do arquivo único, e o RTSS para de limitar o app | — | 0.2 | Antes do refino | feito | — | 0024 | — |
| I34 | = REF2. Avaliar separar o `OverlaySession.cs` (1.402 linhas; 2.147 com as partes) por função | — | 0.2 | Refino | feito | — | — | — |
| REF1 | Testes de caracterização da OverlaySession (abas, voltar, fechar, restaurar, congelar, controle, fim da sessão), sem mudar nada | — | 0.2 | Refino | feito | — | — | — |
| REF8 | Testes de caracterização da cortina, do fechar jogo, da pausa e do encerrar sessão, sem mudar nada | — | 0.2 | Refino | feito | — | — | — |
| REF9 | **Um só dono do estado da sessão** (que jogo e que loja estão abertos, o que a tela mostra, o que pode vir depois): desenho em ADR novo, com Opus e aprovação do João; depois, uma fatia por PR | — | 0.2 | Refino | feito | REF1, REF8 | 0069 | — |
| REF9a | O registro, a regra e o dono; a cortina passa a ler dele a sessão e o jogo contado pelo Playnite | — | 0.2 | Refino | feito | REF9 aceito, linha de base no tablet | 0069 | — |
| REF9b | Processo e janela do jogo, pedido de fechar, janela que sumiu e etapas de encerrar no registro | — | 0.2 | Refino | feito | REF9a | 0069 | — |
| REF9c | Uma leitura só do `playnite-game.json` no app, com as duas respostas (jogo aberto; jogo que pode ter ficado aberto) | — | 0.2 | Refino | feito | REF9a | 0069 | — |
| REF9d | A loja e a tela do app no registro; saem os atalhos entre as janelas | — | 0.2 | Refino | feito | REF9b | 0069 | — |
| REF2 | Separar a OverlaySession por função, um PR por fatia; nenhum arquivo acima de ~500 linhas; desenho com Opus | — | 0.2 | Refino | feito | REF1, REF9 | — | — |
| REF2a | O que a tela mostra (janela, menu, nota, linha de estado, ocupado): `OverlayPresenter` | — | 0.2 | Refino | feito | REF9 | — | — |
| REF2b | Quem está na frente (pedir, conferir e devolver o foco; calar o Playnite): `OverlayFocus` | — | 0.2 | Refino | feito | REF2a | — | — |
| REF2c | A abertura (congelar antes de mostrar, uma ida só ao auxiliar, preparar a janela): `OverlayOpening` e `OverlayWarmUp` | — | 0.2 | Refino | feito | REF2b | — | — |
| REF2d | Trocar ajustes, restaurar, salvar e criar perfil: `OverlaySessionChanges` e `OverlayProfileSaving` | — | 0.2 | Refino | feito | REF2b | — | — |
| REF2e | A olhada de 1 segundo e as linhas do RTSS e do mouse: `OverlayStatusWatch` e `OverlayFeatureRows` | — | 0.2 | Refino | feito | REF2d | — | — |
| REF2f | Aba Janelas, "Voltar ao Playnite" e gravar combo: `OverlayWindowsTab` e `OverlayControlTab` | — | 0.2 | Refino | feito | REF2b | — | — |
| REF2g | Fechar o jogo, encerrar a sessão, atalhos, pacote e marcar problema: `OverlayLeaving` e `OverlayProblemTab` | — | 0.2 | Refino | feito | REF2f | — | — |
| REF3 | `catch (Exception)` da OverlaySession e do SessionOrchestrator: nenhum sem registro ou justificativa | — | 0.2 | Refino | feito | — | — | — |
| REF4 | `_ = ...Async()` pelo SafeFire e `Thread.Sleep` fora da thread da tela (contar de novo antes) | — | 0.2 | Refino | feito | — | — | — |
| REF5 | Avaliar OverlayWindow.xaml.cs e AppHost.cs: separar só com risco baixo; decisão registrada (M15 e M16 não mudam) | — | 0.2 | Refino | feito | — | — | — |
| REF10 | Organização do projeto (pedido do João, 2026-12-23): destino de cada arquivo acima de 500 linhas, nomes de pasta e `docs/MAPA-DO-CODIGO.md` em dia | — | 0.2 | Refino | feito | REF2, REF9 | — | — |
| REF7 | `/code-review` local uma vez sobre o refino; achados tratados ou descartados com motivo | — | 0.2 | Refino | feito | — | — | — |
| FL2 | A imagem do jogo continua na troca de resolução pelo overlay (D-FOTO-PRETA-RESOLUCAO) | — | 0.2 | Fluidez | feito | — | 0015 | — |
| FL3 | Overlay sem trancos com o Playnite ocupado por trás (D-OVERLAY-TRANCO-PLAYNITE): provar a causa, depois corrigir | — | 0.2 | Fluidez | feito | FL1 | 0030 | — |
| FL4 | Saída do overlay ao fechar o jogo (D-OVERLAY-FECHAR-TRAVA): medir depois do FL1 e corrigir se precisar | — | 0.2 | Fluidez | feito | FL1 | 0015 | — |
| CE1 | **Forçar o jogo que não fecha em 45 s** (D-FECHAR-SEM-JANELA, D-PLAYNITE-PRESO-EM-EXECUCAO). Decisão do João (2026-12-23); a regra passa por ele antes do código | — | 0.2 | Controle | testado no PC | REF9 | 0016, 0017, 0068 | — |
| CE2 | **Toda cortina com saída escrita**; loja fechada pela pessoa volta ao Playnite; capa depois da retomada (D-LOJA-FECHADA-CORTINA, D-CORTINA-SEM-CAPA-RETOMADA). Fecha o E23; regra aprovada antes do código | — | 0.2 | Controle | testado no PC | REF9 | 0034 | — |
| CE3 | **"Encerrar sessão" confere se a transmissão acabou** e trata o que a segura (D-ENCERRAR-NAO-TERMINA); regra aprovada antes do código | — | 0.2 | Controle | testado no PC | REF9 | 0068, 0062 | — |
| CE4 | **Encerrar programas abertos antes da transmissão**, com confirmação. Decisão do João (2026-12-23); a regra passa por ele antes do código | — | 0.2 | Controle | testado no PC | REF9 | 0016, 0021 | — |
| CE5 | **Modo desktop, só para corrigir erros**: Playnite minimizado, aviso e volta pelo overlay. Decisão do João (2026-12-23); a regra e a tela passam por ele antes do código | — | 0.2 | Controle | testado no PC | REF9, CE4 | 0062, 0034, 0066 | — |
| E6 | Rotina por versão (SS3; M20): conferir a assinatura, quando houver; WDSI e aviso nas notas **só se o Defender alertar** (adendo do ADR 0047, 2026-12-20) | E | 0.2 | Candidata | feito | — | 0047 | — |
| NM1 | **Troca de nome (ADR 0071):** o nome do app num lugar só do código | — | 0.2 | Candidata | feito | — | 0071 | — |
| NM2 | Dados da pasta antiga levados para a nova na primeira abertura; iniciar com o Windows | — | 0.2 | Candidata | feito | NM1 | 0071 | — |
| NM3 | Auxiliar de administrador com nome novo; retira a tarefa e a pasta antigas (adendo do ADR 0017) | — | 0.2 | Candidata | feito | NM1 | 0071 | — |
| NM4 | A virada: programas, pacote, telas, textos, extensão, aviso no Painel, logo e favicon | — | 0.2 | Candidata | feito | NM2, NM3 | 0071 | — |
| NM5 | Nome por dentro do código (pastas, projetos, espaços de nomes), sem mudar comportamento | — | 0.2 | Candidata | feito | NM4 | 0071 | — |
| NM6 | README, guia, regras, skills, inscrição da SignPath e nome do repositório | — | 0.2 | Candidata | feito | NM5 | 0071 | — |
| NM7 | Portão da `v0.2.0-rc.2` e atualização do PC do João | — | 0.2 | Candidata | feito | NM6 | 0071 | — |
| T10 | **Aparelhos de referência AP1 a AP6 e a matriz** (`docs/matriz-dispositivos.md`, criada no A5): bateria BT-A e BT-B **só no AP4** (tablet Redmi; adendo 2 do ADR 0053); os outros aparelhos são uso do dia a dia e complementam a matriz (seção 31) | — | 0.2 | contínuo | em andamento | — | 0053 | — |
| PF7 | **Comparação com e sem o app** por aparelho (mesma resolução, HDR e FPS; Prep Command desligado): prova de que o app não piora a latência nem a fluidez (P13); feita no AP4 (adendo 2 do ADR 0053) | — | 0.2 | contínuo | em andamento | — | 0043 | — |
| S4 | Teste dos controles do autor (Xbox Series e Elite 2): todos os botões, traseiros, Share, vibração e resposta, pelo ViGEmBus como Xbox 360; resultado na matriz. **Estendido (ADR 0053):** o caminho do controle no AP4; AP1 e AP3 viram uso do dia a dia (adendo 2); e o possível conflito dos combos com **View** com o Menu rápido do Moonlight Xbox (seção 31.7). **Só teste, sem código** (ADR 0042) | — | 0.2 | contínuo | em andamento | — | 0042, 0053 | — |
| AMB2 | MCP Microsoft Learn instalado pelo usuário, numa semana sem outra mudança de ambiente (seção 27) | — | 0.2 | contínuo | a fazer | — | 0049 | — |
| SS4 | Revisar as políticas da SignPath quando o workflow mudar (contínuo; depende do SS1) (E42) | — | 0.2 | contínuo | a fazer | SS1 | 0047 | — |
| E48 | **Cobertura automatizada** (decisão do João, 2026-12-07; `docs/plano/revisao-testes-2026-12-07.md`): só chega ao João o que não dá para automatizar; o resto dos roteiros vira teste. Vem **antes** do C3/C4. Meta: Domain e Application ≥ 90%, Infrastructure ≥ 75%, App ≥ 50% | E | 0.2 | contínuo | em andamento | TA0 a TA7, S-ADB | — | — |
| E50 | Agrupar tarefas pequenas da mesma área num único PR (regra do plano, para gastar menos cota por PR) | E | 0.2 | contínuo | a fazer | — | 0055 | — |

**Sob demanda** (revisão 40; só entram quando um defeito ou o portão pedir, decisão do João em 2026-12-20):

| ID | O quê | Entra quando |
|---|---|---|
| DOC7, DOC8 | MAPA gerado por script; subagente que lê a evidência e devolve um resumo | o mapa ou o contexto atrapalhar |
| EV3, EV4 | Perfis `smoke`, `completo` e `repetir`; mapa caso → área | o teste curto ou a repetição fizer falta (hoje: `-Only`) |
| EV5 | Painel de filtros do Playnite pela automação de UI (o AP4 já provou a correção, #486) | o defeito voltar |
| EV7, EV8 | uiautomator2 no Moonlight; vídeo com scrcpy | falhas de navegação se repetirem, ou uma falha não se explicar pelos prints |
| EV9, EV11, EV13 | Conferência por imagem; estatísticas do Moonlight; relatório visual | a experiência da Fase 1 pedir |
| EV10 | PresentMon (ritmo de quadros; tarefa elevada só na bancada) | o ritmo de quadros do jogo virar defeito ou critério |
| EV12, EV14 | Queda de Wi-Fi repetida; saúde do tablet no começo e no fim | medir "20 de 20 quedas"; falha suspeita de aparelho quente ou Wi-Fi fraco |
| CI3, NB8 | Taxa semanal de testes instáveis; downloads por versão no relatório | houver quarentena; houver divulgação |
| REF6 | Stryker.NET semanal | depois do refino |
| E54 | Importar a configuração de quem vem do Apollo ou do Vibepollo, por tradução e com relatório (estudo pronto: `docs/plano/e53-resultado.md`); saiu do 0.3 por decisão do João em 2027-01-01 | o app estiver completo **e** houver issue ou pedido explícito de usuário |

Feitos ou vencidos da revisão 40: CI4 (#506) e CI5 (a CI já pula o job do Windows em PR só de documentação e cancela a execução
antiga); PV1 (#454, #486), PV4, PV5 e PV7 (fechados no `problemas.log`).

**Não agora (NB6):** vários usuários e usar o PC durante a transmissão; área de transferência, arquivos, microfone e USB; HDR
dinâmico no codificador; biblioteca no cliente; PC Linux; jogos como itens no Moonlight; claude-code-action;
Microsoft.Testing.Platform; Appium e Perfetto.

## Marco 0.3 — Confiança (cerca de 10 ciclos; versão estável `0.3.0`)

As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S5 | Spike: Velopack × Trigger protegido e novo instalador `.msi` do Sunshine com o winget | — | 0.3 | Ciclo 0 | feito | — | 0028 | — |
| E4 | Velopack e atualizador: avisa de versão estável nova, baixa com autorização e instala no **Atualizar agora**, nunca na transmissão (Prep Commands apontam para a pasta fixa do Trigger, nunca para a do Velopack); em 3 partes, E4a a E4c (ADR 0028). A assinatura saiu daqui: SS1, na 1.0 | E | 0.3 | Bloco A · Instalação | feito | S5 | 0028 | — |
| T8 | Quem usa preview ou candidata só recebe aviso de versão **estável** mais nova; junto do E4c (ADR 0028, seção 3; era a preview atualizar para preview, E42) | — | 0.3 | Bloco A | feito | E4 | 0028 | — |
| E21 | Dependências: detectar e instalar obrigatórias, recomendadas e opcionais, **só versões estáveis da lista aprovada** (seções 11 e 22); avisar de atualização delas pela regra do ADR 0028, seção 3; em 4 partes, E21a a E21d (ADR 0027) | E | 0.3 | Bloco A | feito | — | 0027, 0041 | — |
| E5 | Smart wizard: detectar, componentes, propor, aplicar com um UAC, verificar, vigiar, painel de saúde, Desfazer (M22); fixa `gamepad = x360` e um `gamepad_driver` que inclua o ViGEmBus; desliga as opções de monitor do Sunshine (`dd_*`); o painel de saúde alerta sobre fork ou pré-versão instalada (D17); **passo Monitores** que sempre pergunta o monitor de transmissão e o perfil, sem opção pré-marcada (seção 29; vai para o 0.4 com o E38, adendo do ADR 0050); a detecção de pré-requisitos só confere o que as dependências exigem e diz qual delas exige (P14) | E | 0.3 | Bloco A | testado no PC | E4, E21 | 0027, 0042 | — |
| E40 | **Limite declarado nas telas** (seção 30.5): aviso no assistente (Detectar e Conclusão), cards nas telas Geral e Perfis e linha no aparelho novo, com link para o guia; **Must** pequeno (cerca de 0,3 ciclo, dentro da folga do marco) | E | 0.3 | Bloco A | feito | — | 0052 | — |
| E22 | Sunshine e Playnite **na instalação**: apps Playnite e Resgate no Sunshine; extensão instalada; tela cheia para o controle; Solaris opcional; guia de melhor experiência (seção 11) | E | 0.3 | Bloco A | feito | — | 0027 | — |
| E13 | Modo resgate pelo Moonlight (antecipado do antigo marco de Playnite); inclui o gatilho "Gerar pacote de diagnóstico" (ADR 0038, adiado do T9c) | E | 0.3 | Bloco B · Rede de segurança | testado no PC | E22 | 0027 | — |
| E20 | Sunrise DS · telas novas (Saúde, Assistente, Resgate) já no padrão (seção 10.3); a tela da cortina entra com o E23, no 0.2 | E | 0.3 | Bloco B | feito | — | 0033 | — |
| E26 | Aparelho novo reconhecido: o overlay propõe o perfil na primeira conexão (**Could**); reaproveita a criação pelo overlay da I42 (0.2); em 3 partes, E26a a E26c | E | 0.3 | Bloco B | testado no PC | I42 | 0023 | — |
| E7 | Higiene: M28 SafeHandle nos handles nativos (Trigger elevado primeiro); M34 `StringComparison` nos 4 `Contains`; M14 `catch (Exception)`; M15 injeção de dependência; M18 testes de interface com FlaUI; M24 memória ociosa (meta do ADR 0043). Em 6 partes: E7a M28 no auxiliar elevado; E7b M28 no resto; E7c M34 e M14; E7d M18; E7e M15; E7f M24 | E | 0.3 | Bloco B | feito | — | — | — |
| E36 | **Wiki para usuários** gerada de `docs/wiki/` pelo fluxo `wiki-sync` (seção 23). Em 4 partes: E36a gerador, fluxo, página inicial e instalação; E36b perfis e overlay, versões e testes, desligamento e queda de energia; E36c problemas e FAQ, EXT1 e EXT2; E36d links do app e do README | E | 0.3 | Bloco B | feito | — | — | — |
| E52 | **Assistente de configuração: princípios** (ADR 0027, adendo de 2026-12-08): ler antes de escrever; mudar o mínimo (só os `dd_*` e os comandos do Trigger; encoder, bitrate e rede ficam como o usuário deixou); mostrar a diferença antes de aplicar; cópia de segurança e desfazer, inclusive ao desinstalar; vale para `sunshine.conf` e `apps.json`. Base do E5 e do E22; em 3 partes, E52a a E52c | E | 0.3 | Bloco A | feito | — | 0027 | — |
| E53 | **Estudo de formatos do Apollo e do Vibepollo** (`sunshine.conf` e apps), **sem código**: base para a importação por tradução (E54) | — | 0.3 | Bloco B | feito | — | 0027 | — |
| E56 | **Tirar os 5 interruptores do controle do estado fechado** (`closeGame.endStuck`, `transitions.curtainExit`, `closeGame.endLeftovers`, `overlay.endOpenedBefore`, `overlay.desktopMode`): os recursos ficam sempre ligados e o caminho antigo sai; prazo era a `v0.2.0`. A conferência semanal passa a achar prazo escrito em texto. Antes do 2º teste completo | E | 0.3 | Antes do teste | feito | — | — | — |
| E57 | **Ligar de fábrica os 7 recursos novos da 0.3** (`programs.fixedFolder`, `app.updates`, `app.components`, `app.sunshineSetup`, `app.setupAssistant`, `app.rescue`, `overlay.offerProfile`), já testados; wiki, README e guia no mesmo PR. Antes do 2º teste completo | E | 0.3 | Antes do teste | feito | E56 | 0027, 0028, 0023 | — |
| E55 | **Recomendar limites de FPS pela frequência e pelo VRR do monitor:** dica com os limites que dividem a frequência do monitor, sem detectar o VRR (decisão do João, 2027-01-01; ADR 0024, adendos). Teste do monitor de 180 Hz feito em 2027-01-01: sem VRR, só o 120 ficou irregular | E | 0.3 | Bloco B | feito | — | 0024 | — |
| S-VALOR-AMD | **Recomendar o ajuste de vídeo do João em placa AMD** (`amd_max_au_size = 6400000` e `av1_mode = 1`), como terceira parte do cartão Configuração do Sunshine, só com o codificador da AMD e sem trocar o que a pessoa já escolheu; NVIDIA e Intel ficam no padrão (ADR 0027, adendo de 2026-12-29) | E | 0.3 | Bloco A | feito | E52 | 0027 | — |
| SITE1 | **Página do projeto** em `site/`, em português e inglês, com o Sunrise DS, pronta para os buscadores e sem script nem cookie; fluxo que publica no GitHub Pages só à mão (pedido do João, 2027-01-02) | E | 0.3 | Antes da rc.1 | em andamento | — | 0072 | — |
| SITE2 | **Domínio** gamestreaminghelper.com.br: registros no registro.br (feitos pelo João), verificação no GitHub, HTTPS e troca do endereço nas páginas | — | 0.3 | Antes da rc.1 | a fazer | SITE1 | 0072 | — |
| SITE3 | **Vídeo de demonstração** de cerca de 1 min, legendado nos dois idiomas, no próprio site e sem jogo comercial | E | 0.3 | Antes da rc.1 | a fazer | SITE1 | 0072 | — |
| SITE4 | **Doações pelo GitHub Sponsors:** `FUNDING.yml`, trecho na página e no README e cartão no fim da tela Geral; nunca obrigatória nem durante a transmissão | E | 0.3 | Antes da rc.1 | a fazer | SITE1 | 0072 | — |

### Acréscimos da revisão 40 no 0.3

Ordem proposta: S5 → E4, T8, E21 → E52, E5, E40 → E22, E13 → E20, E26 → E7 → E53, E55, S-VALOR-AMD → E36 → E56, E57 → SITE1 a SITE4.

| ID | O quê | Junto de |
|---|---|---|
| CT2 | O assistente instala o ViGEmBus 1.22.0 (SHA-256 conferido) e fixa `gamepad_driver = vigembus` e `gamepad = x360` (ADR 0042) | E5, E22 |
| CT3 | Detectar ViGEmBus anterior à 1.22 e o atualizador com endereço antigo; orientar a atualizar | E5 |
| T-PCL, T-PCL2 | Teste do PC limpo no Windows Sandbox; no tablet, "primeira transmissão depois do assistente" | E5, E22 |
| EXT1, EXT2 | Pacote de diagnóstico pedido no modelo de issue; guia de 10 minutos para testadores | E36 |
| MK2 | Guia de HDR e linha no painel de saúde; o app não mexe no codificador | E5 |
| MK3 | O assistente lê antes de mudar, muda o mínimo, mostra a diferença e desfaz (diferença para o Sunshine-AIO) | E52 |
| NB9 | Terceiros: baixar do release oficial com SHA-256 em vez de embutir; conferir licença; THIRD_PARTY_LICENSES | E21 |
| TM5 | O assistente oferece o tema, só se o tema existir (adiado, ver "Tema do Playnite") | E22 |
| E55+, E5+ | E55 com o PresentMon (EV10); painel de saúde com as medidas do EV6 | E55, E5 |

### Por que esta divisão e esta ordem (0.2 e 0.3)

- **Capacidade:** a priorização RICE contra a capacidade (seção 28) mostrou que o antigo 0.2 somava cerca de 18 ciclos,
  não 11. Foi dividido em dois marcos com versão estável própria; os seguintes avançam um número (0.4 Sem monitor,
  0.5 Continuidade).
- **Pilar P1:** o 0.2 entrega o que o usuário sente em toda sessão; o 0.3 serve a PCs novos e a outras pessoas (P9).
  Nada nas transições depende do instalador.
- **Ciclo 0:** riscos de dependência resolvidos antes do código que depende deles.
- **0.2 · A:** referências de UI antes da remodelação; extensão C# antes de qualquer recurso depender dela.
- **0.3 · A:** o assistente depende do instalador e da detecção de dependências; o resgate é instalado como app do
  Sunshine pelo E22.
- **Linha de corte:** os itens **Could** (parte "Não perturbe" do E25, E26) são os primeiros a passar para o marco
  seguinte; o E36 (wiki) pode sair logo depois do `0.3.0`; o E39 (**Should**) vai para o 0.4 com o E10 se não couber.
  Nunca saem: E12, E23, E37, E38 e UX4 no 0.2; E4, E21, E5, E40, E22 e E13 no 0.3.
- **Vários monitores (revisão 23):** o E38 vem depois do E25 porque estende a cortina e o fundo preto a todas as telas;
  o E39 vem depois do E13 porque o perfil Exclusivo desliga telas e só é liberado com o Restaurar monitores no resgate.

ADRs: 0033, 0034, 0035, 0048 e 0050 no 0.2; 0027 e 0028 no 0.3; 0051 já na adaptação.

## Marco 0.4 — Sem monitor (fases V1 a V5, seções 22 e 35; sem adaptador HDMI)

**Monitor virtual = recurso adicional, não prioridade** (decisão de 04/12/2026): o E28 e o M16 vêm primeiro; o bloco S7, E35 e E8 a E11 vai por último e nunca bloqueia outro marco. As linhas estão na ordem de execução.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E28 | Ligar o PC de longe (Wake-on-LAN orientado pelo assistente) e suspender depois de X minutos do fim, por perfil | E | 0.4 | — | a fazer | — | — | — |
| M16 | Dividir o SessionOrchestrator | M | 0.4 | — | a fazer | — | — | — |
| S7, E35 | **Recuperação antes do login (R2, porta do bloco do monitor virtual):** S7 confirma no PC do autor; E35 instala uma tarefa de boot (SYSTEM, antes do login) que, havendo sessão pendente de outro boot, desliga o monitor virtual e devolve a saída física (o monitor real). Critério: desligar a tomada durante a sessão 20 vezes e a tela de login voltar no monitor real em 20 | E | 0.4 | — | a fazer | — | 0045 | — |
| E8 | **V1 · spike S9 e ADR 0026/0058 (zero código):** estuda o driver de monitor virtual no método do Vibepollo (seção 35.5): assinatura, licença, controle em tempo de execução, modos, HDR, queda e captura pelo Sunshine oficial. **Antes: ponto de restauração do Windows.** Resultado: driver principal e reserva, ou "sem monitor virtual" | E | 0.4 | — | a fazer | E35 | 0026, 0058 | — |
| S8b | Spike de risco da topologia de monitores com o **monitor virtual como segunda tela** (decisão do João, 2026-12-12): desligar monitor e trocar o principal sem gravar no Windows; volta sozinha após reinício e corte de energia em 20 de 20; ID estável do monitor virtual. Sem driver aprovado no S9, precisa de segunda tela física (o João decide) | — | 0.4 | — | a fazer | E8 | 0050 | — |
| E38 | **Vários monitores** (seção 29): monitor de transmissão por ID estável; resolução, HDR e FPS miram esse monitor; snapshot de topologia; perfis **Principal** e **Preservar**; cortina e fundo preto em todas as telas; Playnite e cursor no monitor de transmissão; escolha na tela Geral, perguntada na primeira sessão com mais de um monitor, sem opção pré-marcada | E | 0.4 | — | a fazer | E25, S8b | 0050 | — |
| E39 | **Perfil Exclusivo** (só o monitor de transmissão ligado e principal durante a sessão) e **Restaurar monitores** no modo resgate; movido para o 0.4 com o E38 (adendo do ADR 0050, 2026-12-12) (seção 29) | E | 0.4 | — | a fazer | E13, E38 | 0050 | — |
| E9 | **V2 e V3:** interface de provedor (**Nenhum** e **Driver**) e `VirtualDisplayModule` no snapshot (primeiro a aplicar, último a desfazer, monitor real conferido ao restaurar), **reaproveitando o snapshot de topologia do E38** | E | 0.4 | — | a fazer | E8, E38 | 0026, 0058 | — |
| E10 | **V4:** "Restaurar monitores" na bandeja, no overlay e no modo resgate; atalho de emergência | E | 0.4 | — | a fazer | E9 | — | — |
| E11 | **V5:** o assistente instala o driver aprovado (opcional), no método do Vibepollo: versão e SHA-256 fixados, conferência da assinatura e da versão, um único UAC, consentimento se houver certificado, reserva e desinstalação limpa | E | 0.4 | — | a fazer | E8 | 0058 | — |

Se o S9 não aprovar nenhum driver, o marco fecha com o E10 e o E28 e o monitor virtual continua "Planejado" (o PC continua exigindo monitor ligado). *Adendo de 2026-12-08 (ADR 0026):* o monitor virtual é **escolha do usuário, implantada sem prioridade**, depois da experiência sólida com monitor físico + RTSS; o S9 não será antecipado e o bloco não sai "por causa da cota". **Nenhuma fase com monitor virtual é liberada sem o E35 aprovado.**

**Acréscimos da revisão 40 no 0.4.** Ordem proposta: E28 → M16 → S7, E35 → E8 (S9), S8b → E38, E39 → E9, E10, E11. M16 com
testes de caracterização e linha de base; E28 com o caso "PC suspenso → acorda pela rede → a transmissão abre"; S9 com os
critérios C9 a C12 do ADR 0058, medidos contra o monitor físico; E38 com casos de topologia no tablet.

## Marco 0.5 — Continuidade

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| S6 | **Spike, primeiro:** o que o Sunshine informa ao retomar uma sessão (se roda de novo o Prep Command e se diz qual aparelho reconectou). E29 e E30 dependem disso | — | 0.5 | — | a fazer | — | — | — |
| E29 | Congelar o jogo quando a conexão cai e, ao reconectar, perguntar "Continuar?" | E | 0.5 | — | a fazer | S6 | — | — |
| E30 | Trocar de aparelho no meio do jogo, aplicando o perfil do novo aparelho com o jogo congelado | E | 0.5 | — | a fazer | S6 | — | — |
| E14 | Ler o controle sem depender do tipo (Windows.Gaming.Input ou HID): saída do ViGEmBus (M23, ADRs 0031 e 0042) | E | 0.5 | — | a fazer | — | 0031, 0042 | — |
| E34 | Opção "Xbox 360 / DualShock 4" no assistente, **só depois do E14**; escolha única para o PC, não por perfil (ADR 0042) | E | 0.5 | — | a fazer | E14 | 0042 | — |
| E31 | Teclado virtual pelo controle | E | 0.5 | — | a fazer | — | — | — |
| E32 | App e assistente navegáveis pelo controle; tamanho do texto do overlay por perfil | E | 0.5 | — | a fazer | — | — | — |

**Acréscimos da revisão 40 no 0.5.** Ordem proposta: S6 → E29, E30 → E14, E34 → E31, E32. S6 usa as quedas do EV12; E30 ganha a
troca de aparelho semiautomática (**EV15**: tablet automatizado, celular à mão); E32 com a navegação pelo controle testada no
FlaUI; **CT4**, só com o E14: comparar o que o overlay e três jogos veem com o ViGEmBus e com o Virtual HID.

## Marco 1.0 — Pública

- **Reavaliação de anticheat e multiplayer online (ADR 0057, seção 34.4):** decisão do autor; sem épico próprio até lá.

| ID | Título | Tipo | Marco | Ciclo | Status | Dependências | ADR | Issue |
|---|---|---|---|---|---|---|---|---|
| E15 | Documentação | E | 1.0 | — | a fazer | — | — | — |
| E16 | Suporte | E | 1.0 | — | a fazer | — | — | — |
| E17 | Formatos congelados | E | 1.0 | — | a fazer | — | — | — |
| SS1 | **Assinatura digital** (com o SS2; era o E4d): nova inscrição na SignPath quando houver vários testadores e estrelas; depois, assinar na CI os programas, o instalador e o pacote de atualização (decisão do João, 2026-12-29) | — | 1.0 | — | a fazer | — | 0047 | — |

**Acréscimos da revisão 40 na 1.0.** E15 gerada da wiki e das capturas do `--ui-test`; E16 com modelos de issue e o pacote EXT1;
E17 congela settings, pipe v1, `playnite-*.json` e o pacote de diagnóstico, com teste de compatibilidade (o `results.json` da
bancada fica de fora: é interno). **Portão da 1.0:** assinatura resolvida ou aviso documentado; 2 ou 3 testadores com relato;
matriz AP1 a AP6 coberta; nenhum interruptor vencido; E14 feito ou ViGEmBus ainda aceito pelo Sunshine.

## Todos os marcos (revisão 40)

- **U1, revisão do que mudou fora, a cada marco:** o que Sunshine, Moonlight ou Playnite passarem a resolver é desligado ou
  removido aqui. U1-CT: o Sunshine ainda aceita o ViGEmBus? U1-VD: ele já cria o monitor virtual? U1-XM (MK1): o modo Xbox
  mudou? U1-TM: versões do tema Solaris.
- Arquivo grande só se divide com o método do refino: testes de caracterização primeiro, uma fatia por PR.

### Mercado e divulgação

| ID | O quê | Quando |
|---|---|---|
| NB1 | Números de corte de `docs/validacao/hipotese-e-criterios.md`: ouvir 5 pessoas; 3 ou mais "sim" valida, 1 ou 2 é nicho, nenhum revê o escopo (decisão do João) | decidido em 2026-12-28 |
| NB4 | Uso do nome "Sunshine": sem regra publicada (a lista oficial aceita nomes de terceiros). O João decidiu trocar o nome do app: ADR 0071, itens NM1 a NM7 | decidido em 2026-12-27 |
| NB5 | Frase de valor do README no que só o app faz | feito em 2026-12-28, com o README da `v0.2.0` |
| RV1 | Congelar o plano até a rc.1: revisão só por defeito ou fato novo do Sunshine, Moonlight ou Playnite (decisão do João) | agora |
| RV2 | 3 a 5 testadores externos antes da `v0.2.0` (decisão do João) | até a rc.1 |
| RV3 | Decidir NB4 e NB1 antes de divulgar (decisão do João) | cumprido: os dois decididos até 2026-12-28 |
| RV5 | Marcar os itens do 0.3 em diante como hipóteses, sem remover nada (decisão do João) | Fase 0 |
| NB3 | `v0.2.0` → divulgação; a nova tentativa na SignPath ficou para o fim (SS1). Contradição aberta com o RV2 (3 a 5 testadores antes da `v0.2.0`): falta dizer de onde viriam | depois da `v0.2.0` |
| NB2, NB7 | Avisar "não suportado, pode funcionar" em Apollo, Vibepollo ou Foundation; 3 a 5 "good first issues" reais | depois da `v0.2.0` |
| MK4 | Trazer o E28 do 0.4 para o 0.3? (decisão do João; o mesmo vale para o E14, do 0.5) | na revisão do 0.3 |
| MK5 | Jogos como itens no Moonlight ficam fora | decidido: adendo do ADR 0025 (2026-12-21) |

### Tema do Playnite (fork do Solaris): adiado

Decisão do João em 2026-12-20 (ADR 0067): só o **TM0** (conversa com o autor do tema: colaboração, fork e nome) pode seguir. TM1
(repositório do fork), TM2 (cores e medidas do Sunrise DS), TM3 (uso só com o controle), TM4 (complementos) e TM5 esperam
haver usuários.

## Riscos de dependência

Cada spike gera uma nota curta no ADR correspondente antes do código que depende dele (Apêndice A5 do Documento de
Planejamento).

| # | Dependência | Risco | Prevenção | Quando |
|---|---|---|---|---|
| D1 | Playnite · extensão | O Playnite 11 remove as extensões PowerShell (aviso da documentação oficial) | E12 em C# no início do 0.2; ADR 0035 | 0.2 · E12 |
| D2 | Playnite · eventos | PID do jogo nem sempre válido; início cancelado | Q2 usa pasta e árvore de processos (M11 em C3); cortina trata cancelamento e limite de tempo | 0.1 · C3; 0.2 · E23 |
| D3 | Playnite · opções | "Não minimizar" pode não estar no SDK ou não valer ao vivo | S2; alternativa com o Playnite fechado e backup | Ciclo 0 |
| D4 | Sunshine · controle | `gamepad_driver` e driver novo pago (Virtual HID); Xbox 360 só pelo ViGEmBus (encerrado); licença pode falhar no boot; DualSense e Xbox Series podem não aparecer por XInput | Assistente fixa `gamepad = x360` e um `gamepad_driver` com ViGEmBus; alerta de sessão sem controle; S4 com os controles do autor; E14 e E34 como saída (ADR 0042) | 0.1 · C1 (S4); E5; 0.5 |
| D5 | Sunshine · formatos | Log, `sunshine.conf` e `apps.json` mudam entre versões; pré-versões e mudanças que quebram; instalador agora `.msi` | Só estáveis da lista aprovada (ADR 0041); testes de contrato; versão mínima; `.msi` conferido (`s5-resultado.md`) | E5; Ciclo 0 |
| D6 | Velopack | Atualização troca a pasta; Prep Command apontando para ela falha e cancela a transmissão | Trigger e porteiro numa pasta fixa do usuário, fora da do Velopack; atualizar só fora de sessão (ADR 0028) | Ciclo 0; E4 |
| D7 | winget | Ausente, bloqueado ou com IDs alterados | Versões aprovadas com SHA-256 e download oficial | E21 |
| D8 | Launchers | Parâmetros não oficiais; EA e Xbox sem parâmetro; fechar no fim pode cortar sincronização de saves; **só Steam e app Xbox são testados; GOG, EA, Ubisoft, Epic e Battle.net são previstos (ADR 0057)** | S3 com o modelo de previsão; cortina minimiza qualquer janela; fechar só de forma graciosa e com atraso; abertura silenciosa **só no Steam** por padrão | Ciclo 0; E24 |
| D9 | Janela da cortina | Roubar foco do jogo, atrapalhar tela cheia exclusiva ou aparecer na captura | Janela sem ativação e sem clique; sai antes de o jogo pedir a tela cheia; S1 | Ciclo 0 |
| D10 | Congelar processos | Anticheat ou pasta protegida de jogo da loja da Microsoft negam a suspensão | Exceção automática por anticheat detectado; aviso "jogo não pausado"; o JR3 (loja da Microsoft, sem administrador) cobre o caso da pasta protegida; **anticheat e multiplayer online: adiados (ADR 0057), sem jogo de referência e sem teste: risco aberto de propósito** | 0.1 · C6 |
| D11 | Ambiente de sessão | Trocar papel de parede perde apresentação de slides ou Spotlight; Não perturbe sem API oficial | Janela de fundo preta do app; Não perturbe só com meio estável | E25 |
| D12 | APIs do Windows | Foco e suspensão mudam com atualizações | Congelamento como garantia; matriz revista a cada atualização grande | contínuo |
| D13 | RTSS | Fechado; formato do perfil pode mudar | ADR 0024; conferência no painel de saúde | contínuo |
| D14 | Monitor virtual | Nenhum driver é "projeto original" (ADR 0041); o driver pode ser auto-assinado (confiança no certificado), mudar de protocolo ou ser experimental; antivírus pode reagir | Exceção controlada (ADR 0058, C1 a C8); S9 antes do código; driver principal e reserva; consentimento do certificado; interface de provedor; **sem adaptador HDMI** | 0.4 · S9 e E8 |
| D15 | Retomar sessão | Sunshine pode não rodar o Prep Command nem informar o aparelho ao retomar | S6 no início do 0.5 | 0.5 |
| D22 | Windows · topologia de monitores | Troca de principal ou monitor desligado ficar gravado; numeração `DISPLAYn` muda; `output_name` sem ID estável em alguma versão | S8 (um monitor) e S8b (com o monitor virtual) antes do código; mudança sem gravar no Windows; snapshot de topologia; Restaurar monitores no resgate antes do Exclusivo | 0.2 · S8; 0.4 · S8b, E38, E39 |
| D23 | Requisitos e plataforma | O Sunshine sobe o requisito de hardware; o Windows muda numa build nova e quebra algo; ou o app passa a exigir algo a mais | P14 e ADR 0051; tabela do README conferida a cada versão aprovada; testar sempre na build mais recente e registrar a build nas notas; assistente diz quem exige | A5 e contínuo |
| D24 | Expectativa errada | O usuário acha que o app deixa cada jogo otimizado, ou o Claude passa a propor perfis por jogo ou "otimização automática" | ADR 0052: limite declarado no README, no guia, no assistente, em Geral, em Perfis e nas notas; regra no `CLAUDE.md`; pedidos nessa direção vão para "Sugestões" como fora do escopo | Adaptação (A1, A5, A6) e 0.3 (E40) |
| D25 | Cliente ou aparelho fraco visto como falha do app | TV e Fire TV Stick com latência nos comandos e imagem oscilando (observado pelo autor; causa não confirmada) | Bateria BT-A e BT-B; comparação com e sem o app (PF7); isolamento de causa (31.6); limite declarado (ADR 0052); portão da candidata só exige AP1 a AP4 | 0.1 · C1 a C6 |
| D26 | Cliente principal é da comunidade | O Moonlight Xbox (aparelho principal do autor) não é oficial, é beta e pode mudar; os combos com View podem conflitar com o Menu rápido dele | ADR 0053: testado e usado, sem promessa de suporte; problema só dele é "limite do cliente"; S4 estendido; matriz registra a versão do cliente em cada bateria | 0.1 · C1 |
| D27 | A cota acaba antes de a preview ser publicada | O fechamento não cabe na cota restante, ou a % não é informada e o Claude constrói até o fim | O ciclo fecha por objetivo (adendo do ADR 0055, 2026-12-08); se a cota for o limite, fechamento a partir de cerca de 92% (~8% reservados para publicar; valor a recalibrar com a medição real do próximo fechamento); o Claude pede a % a cada PR; se acabar antes, a publicação é a primeira tarefa da sexta ou o workflow manual no GitHub (seção 33.2) | Adaptação (A1, A10) |
| D16 | Processo com o Claude | Cota; verificação dos arquivos precisa de Python ou Node | Reserva de cota; verificação em Python e Node no `ARQUIVOS.md` | Adaptação |
| D18 | Queda de energia com monitor virtual ativo deixa o PC sem tela no login | Mudanças de tela persistidas pelo Windows; o app só restaura depois do login | R1 (C3); R2/E35 como porta do 0.4 (o Vibepollo faz igual: tarefa de restauração no boot); emergência manual no manual | 0.1 · C3; 0.4 |
| D20 | SignPath recusa ou demora; editor exibido é a fundação; reputação leva algumas versões | Aviso do SmartScreen continua | Inscrição no C1; desbloqueio no manual; WDSI; nada pago | 0.1 |
| D21 | Testes de UI instáveis no runner (sem desktop interativo, fontes) | Falsos alarmes | L2 fora da tela; runner e DPI fixos; tolerância; UX-S1; L3 local | 0.2 · Ciclo 0 |
| D19 | O orquestrador pesa no jogo ou na transmissão | Latência, FPS ou codificação piores | P13; orçamento; PF0 a PF5; recurso que estoura não entra | 0.1 |
| D17 | Fork ou pré-versão como dependência | Sugerir ou instalar fork, nightly ou beta | Regra no `CLAUDE.md`; lista de versões aprovadas só com estáveis; alerta no painel de saúde (ADR 0041) | Adaptação; E5 |
