# Estado do projeto

Uma página para retomar o trabalho sem reler tudo. O Claude atualiza este arquivo no fim de cada PR
(regra no `CLAUDE.md`); não há trava no CI. Última atualização: **2026-11-29**, `main` após o PR 127.

## Onde estamos

**Fase 1 (núcleo): feita.** Estão prontos (o que já foi testado no PC do autor está em `docs/testes-manuais.md`): snapshot atômico e recuperação,
orquestrador, módulos de resolução, HDR, FPS (RTSS) e launcher, canal do pipe com o auxiliar de gatilho,
leitor do log do Sunshine, bandeja e janela (Painel, Geral, Perfis), log de diagnóstico e relatório de
diagnóstico. As decisões D2 (falha de um módulo vira aviso) e D3 (sessão anterior presa é restaurada antes da
nova) estão no ADR 0011 e passaram no teste do PC. Situação do portão: `docs/fase1-portao.md`.

**Último PR mesclado:** #132 (notas da `preview.11`, versão publicada) e o PR do aviso (#131; correção do temporizador logo depois). Antes, #130 (o detector de combos passa a avisar quando a segurada começa e quando é cancelada; ADR 0015). Antes, #129 (roadmap: uso de memória), #128 (roadmap: gravar combos pelo overlay) e #127 (roadmap: aviso ao segurar o combo de fechar o jogo). Antes, #126 (notas da `preview.10`). Antes, #125 (o botão que fecha o overlay não chega mais ao jogo; tarefa agendada fora do mesmo segundo; soltura sem resposta tenta de novo), #124 (ESTADO), #123 (sondagem de janela de administrador com mensagem registrada, achado da revisão no Opus; notas da `preview.9`) e #122 (pausa e "Fechar janela" de jogos de administrador pela tarefa). Antes, #108 (PR I3: LT e RT valem no combo, dica na tela Controle). Antes, #107 (PR I2: jogos de administrador também pausam, pela tarefa agendada) e #106 (PR I1: pausar o jogo com o overlay aberto, desligado de fábrica). Antes, #105 (ADR 0019). Antes, #104 (foco do overlay mais firme), #93 (Atalhos nas notas da `preview.7`), #92 (PR H2: tela Atalhos no app), #91 (PR H1: tela Atalhos no overlay, envia as teclas por SendInput), #90 (notas da `preview.7`). Antes, #89 (PR G3: telas Perfis e Ajustes na janela do overlay), #88 (ADR 0018, PR G2: lógica das telas Perfis e Ajustes), #87 (PR G1: núcleo da troca de perfil no meio da sessão, sem tela; o ADR 0018 veio no #86), #85 (texto do log), #84 (ADR 0015, PR F: janela do overlay com L3 + R3, tela Início e "Restaurar agora") e #83 (PR E: tela Controle para gravar os combos e testar o tempo de segurar), #82 (ESTADO) e #81 (notas da `preview.6`). Antes, #80 (README e guia atualizados com o combo, revisão do analisador) e #79 (resultados do teste do D2c). Antes, #78 (ADR 0017, D2c: o combo fecha jogos de administrador pela tarefa agendada; testado no PC com o Mario Recomp elevado, com o Playnite com e sem administrador). Antes, #77 (ADR 0017, D2b: permitir e remover pela tela Geral, com cópia em Program Files e tarefa agendada; testado no PC: a tarefa roda sem aviso do Windows). Antes, #76 (ADR 0017, D2a: modo `elevated-close` no auxiliar; testado à mão no PC com o MKW Recomp elevado: fechou), #75 (ADR 0017) e #74 (fechar o jogo pelo controle no Windows, desligado de fábrica; testado no PC com um jogo comum: fecha e o Playnite volta). Antes, #73 regras do "fechar o jogo", #72 regra A/B do overlay, #71 leitor XInput, #70 detector de combo e seção `controller`, #69 ADRs 0015 e 0016.
**Versão de testes atual:** `v0.1.0-preview.10` (o B que fecha o overlay não chega mais ao jogo), publicada e **testada no PC** em 2026-11-29: pausa e volta de jogos de administrador (Mario Recomp e "wonder" elevados) sem a espera de 12 s, e "Fechar janela" fechando o Mario pela tarefa. Nessa rodada o Windows não deu o foco ao overlay nenhuma vez (com a pausa ligada não atrapalha). Antes, a `preview.9` (pausa e Alt + F4 de jogos de administrador) e a `v0.1.0-preview.8` (foco do overlay mais firme, pausa opcional do jogo, inclusive de administrador, e LT/RT nos combos), as duas de 2026-11-29. Antes delas, a `v0.1.0-preview.7` (overlay com Perfis, Ajustes, Atalhos e Restaurar agora; telas Controle e Atalhos), publicada em 2026-11-28. A `preview.7` foi testada no PC do autor em 2026-11-29: overlay, troca de perfil, ajustes, troca de HDR no meio da transmissão (0,5 a 0,9 s por troca), atalhos, telas Controle e Atalhos e a volta no fim da sessão funcionaram. Problema achado: com o overlay aberto o jogo continua recebendo o controle (risco R8), mesmo quando o overlay pega o foco (o Super Mario Odyssey Recomp lê o controle em segundo plano); em 2 de 6 aberturas o Windows nem deu o foco. O Windows mostra o aviso do SmartScreen porque não há assinatura de código.

## Próximos PRs

Ordem completa e modelos em `docs/fase1-plano.md`, "Próximos PRs".

| PR | O quê | Modelo |
| --- | --- | --- |
| feito (#84) | PR F do ADR 0015: janela do overlay (L3 + R3) com a tela Início e "Restaurar agora" (roteiro "PR F do ADR 0015" em `docs/testes-manuais.md`; ainda sem teste no PC) | Sonnet · médio |
| feito (#86, #87) | ADR 0018 e PR G1: o orquestrador troca o ambiente no meio da sessão sem tirar foto nova (só testes no CI; a troca só dá para testar no PC depois do G3) | Opus · alto |
| feito (#88) | PR G2: lógica das telas Perfis e Ajustes no modelo do overlay | Sonnet · médio |
| feito (#89) | PR G3: as telas Perfis e Ajustes na janela do overlay, ligadas à troca no meio da sessão (roteiro "PR G3 do ADR 0018" em `docs/testes-manuais.md`; ainda sem teste no PC) | Sonnet · médio |
| feito (#91) | PR H1: tela Atalhos no overlay (A fecha o overlay, devolve o foco e manda as teclas por SendInput), seção `shortcuts` no `settings.json` com os quatro atalhos de fábrica (roteiro "PR H1 do ADR 0015"; ainda sem teste no PC) | Sonnet · médio |
| feito (#92) | PR H2: tela Atalhos no app (criar, gravar as teclas, editar, reordenar, apagar e restaurar o padrão de fábrica; roteiro "PR H2 do ADR 0015"; ainda sem teste no PC) | Sonnet · médio |
| feito (#104) | Foco do overlay mais firme: pedido simples, depois com uma tecla sem uso, depois juntando a entrada da janela da frente; o log diz qual caminho funcionou | Opus · alto |
| feito (#105) | ADR 0019: pausar o jogo com o overlay aberto (opção desligada de fábrica), jogos de administrador pela tarefa, LT e RT no combo, combo de fábrica novo, driver na Fase 4 | Opus · alto |
| feito (#106) | PR I1 do ADR 0019: pausa no app (`paused.json`, volta ao fechar, ao sair, ao abrir depois de queda, no fim da sessão e depois de 10 minutos) (roteiro "PR I1 do ADR 0019"; ainda sem teste no PC) | Opus · alto |
| feito (#107) | PR I2: jogos de administrador pausam pela tarefa (`suspend` e `resume` no modo elevado). Feito no Sonnet por escolha do autor; vale uma revisão de segurança com Opus. Precisa clicar em **Atualizar** na tela Geral (roteiro "PR I2 do ADR 0019"; ainda sem teste no PC) | Opus · alto |
| feito (#108) | PR I3: LT e RT no combo e dica na tela Controle (roteiro "PR I3 do ADR 0019"; ainda sem teste no PC) | Sonnet · médio |
| feito (#122, #123) | Correção do teste da `preview.8`: a pausa de um jogo de administrador que o Windows deixa "abrir" (o app o via como comum) agora tenta a tarefa agendada quando a pausa direta é recusada; o atalho "Fechar janela" (Alt + F4) com um jogo de administrador na frente passa pelo caminho do "Fechar jogo" (tarefa, mesmas proteções) em vez de dizer que mandou as teclas. Revisão de segurança no Opus (#123): a sondagem de janela usava `WM_NULL`, que passa pelo UIPI; trocada por mensagem registrada (roteiro: pausa e Alt + F4 com o Mario; ainda sem teste no PC; sai na `preview.9`) | Sonnet · médio, revisado no Opus · alto |
| depois | **Salvar no perfil pelo overlay:** botão "Salvar no perfil" na tela Ajustes, para gravar o ajuste feito no meio da transmissão (resolução, HDR, FPS) no perfil ativo e valer nas próximas. Hoje a troca vale só até o fim da sessão (ADR 0018) e o perfil só muda pela tela Perfis do app. A decidir antes: salvar só no perfil ativo ou também criar perfil novo; pedir confirmação no overlay para um toque sem querer não mudar o perfil de vez. Precisa de ADR curto | Opus · alto no ADR, Sonnet · médio na tela |
| feito (aguarda teste no PC) | **Aviso na tela ao segurar o combo de fechar o jogo** (pedido do autor, 2026-11-29): janela no canto superior direito, no visual do overlay, sem foco e sem clique, com o nome do jogo, a barra até o tempo de segurar, "Cancelado" ao soltar e o resultado por ~4 s. Detector no #130; janela neste PR. **Fica para depois:** usar o mesmo aviso para o combo do overlay e o resultado "segure de novo" com contagem regressiva. | Sonnet · médio |
| depois | **Gravar os combos pelo overlay** (pedido do autor, 2026-11-29): no PC, fora da transmissão, quase nunca há controle ligado, então a tela Controle do app pouco serve. Uma tela "Controle" no overlay com, para cada combo (abrir o overlay e fechar o jogo): gravar, tempo de segurar, ligar/desligar e voltar ao padrão. **Gravar com o mesmo controle que navega:** em modo de gravação o overlay para de navegar; a pessoa aperta e segura os botões novos e a gravação termina quando ficam parados por uns 2 s; sem nada em 10 s, cancela. Mesmas regras da tela do app (reaproveitar o gravador de combo); combo que não passa é recusado com o motivo. **Não ficar trancado fora:** ao trocar o combo que abre o overlay, pedir para apertar o novo uma vez; sem confirmação em 15 s, volta ao anterior. O jogo fica pausado durante a gravação (com a pausa ligada). Salva no mesmo `settings.json`, e a tela do app mostra a mudança. | Opus · alto na gravação e confirmação (máquina de estados do combo), Sonnet · médio na tela |
| depois (quando o app estiver mais maduro) | **Analisar o uso de memória do app** (preocupação do autor, 2026-11-29): com o app ocioso, o Gerenciador de Tarefas mostra cerca de **190 MB** para o `SunshineHelper.exe` (o Sunshine usa cerca de 15 MB ocioso). Considerado alto para um app de bandeja. Ponto bom: **durante a transmissão o uso não sobe** (continua em ~190 MB). Só anotar por ora; analisar depois das funcionalidades principais. Por onde começar: medir o que ocupa (WPF e .NET já pesam; ver se há janela ou tela carregada à toa, se o `Server GC` está ligado, se a configuração `TieredPGO`/`ReadyToRun` ou o corte de assemblies ajudam, se o overlay mantém imagens em memória) e comparar com o app minimizado na bandeja. | Sonnet · médio (medição), Opus só se mexer na arquitetura |
| depois | Combo de fábrica novo do overlay, escolhido no teste do PC (candidatos LT + RT + Select ou LT + RT) | Sonnet · baixo |

## Decisões em aberto

- **D1, FPS sem administrador:** decidida no ADR 0012 (permissão só no arquivo `Profiles\Global`, concedida
  uma vez pelo UAC). Confirmada no PC (teste do 15b-1).

## Pendências de teste manual

Lista viva em `docs/testes-manuais.md`, "Ainda pendente":

- Calibração do atraso do launcher (0 / 3000 / 5000 ms, 3 rodadas cada).
- Fechar o jogo (PR D): o caminho principal passou (jogo comum fecha e o Playnite volta). Faltam os outros itens do roteiro
  "PR D do ADR 0016" (segunda segurada encerra, pausa, jogo sem menu).
- ADR 0017: do roteiro "PR D2c do ADR 0017" faltam a segunda segurada (encerrar), sem a permissão, jogo aberto fora do
  Sunshine e jogo comum. Fechar pedindo já passou, com o Playnite com e sem administrador.
- Tela Controle (PR E) e overlay (PR F): roteiros "PR E do ADR 0015" e "PR F do ADR 0015" em `docs/testes-manuais.md`,
  ainda sem teste no PC (precisa do pacote de prévia do PR ou de uma `preview.7`).
- Aviso na tela ao segurar Select + Y (PR da janela, ADR 0016 seção 3b): ainda sem teste no PC. Conferir: aparece depois de ~0,5 s, no canto superior direito, com o nome do jogo e a barra enchendo; soltar antes mostra "Cancelado"; no fim mostra o resultado por ~4 s; a janela não tira o foco do jogo nem reage a clique; aperto rápido não faz aparecer nada.
- Controle: numa transmissão (2026-11-28 05:04) o app não viu o controle até o celular reconectar, e o combo não
  disparou. Observar se repete (o controle virtual é criado pelo Sunshine).
- No teste do PR D o log disse que o Windows não deixou trazer o Playnite para a frente (ele já estava na frente). Rever a
  mensagem para não parecer erro.
- Opcional: relatório de diagnóstico com o caminho do log do Sunshine vazio.

- **Defender e a `preview.8`:** o Windows Defender chamou o zip de `Trojan:Script/Wacatac.H!ml` (heurística de aprendizado de máquina; VirusTotal 0 de 66). Provável causa: arquivo novo sem assinatura que congela processos (`NtSuspendProcess`) e junta entradas de janelas. Fazer: o autor envia o arquivo ao Microsoft WDSI como falso positivo, falar disso nas notas da próxima versão, e a assinatura de código (por exemplo SignPath Foundation, conferir os termos) sobe na prioridade do instalador.
- Teste da `preview.8` no PC (2026-11-29): pausa de jogo comum funcionou; jogo de administrador não pausou e Alt + F4 não o fechou (corrigido em #122 e #123, para testar na `preview.9`).
- **`preview.9` testada no PC (2026-11-29):** a pausa de jogo de administrador funcionou (6 de 6 vezes, pela tarefa) e o "Fechar janela" fechou o Mario pela tarefa. Fica um problema **específico do Super Mario Odyssey Recomp**: ao sair do overlay, o cursor do menu do jogo vai para "Opções", **com e sem administrador**. Não se repete no "wonder". Causa provável, achada pelo autor no mesmo dia: o B que fecha o overlay ainda está apertado quando o jogo é solto (o overlay age quando o botão desce; a pausa direta solta o jogo em ~5 ms), então o jogo lê um B próprio; vale também para jogos sem administrador e para o A de um atalho. Corrigido no #125: o jogo fica pausado e sem o foco até todos os botões serem soltos (no máximo 3 s); testado na `preview.10`, o autor não viu mais o problema. No mesmo PR: a tarefa agendada não começa uma execução no mesmo segundo da anterior (o Agendador guarda a hora em segundos e a resposta da soltura se perdia, com espera de 12 s; visto às 15:43:41), e uma soltura sem resposta guarda o `paused.json` para tentar de novo.
- Pausa do jogo (I1, I2) e LT/RT (I3): roteiros "PR I1", "PR I2" e "PR I3 do ADR 0019" em `docs/testes-manuais.md`, ainda sem
  teste no PC (precisa de uma `preview.8`). O foco firme (#104) também ainda não foi testado.
- Faixa de barra de tarefas: depois de fechar o God of War com Alt + Tab pelo teclado do PC, a barra ficou visível sobre o
  Playnite. Sem causa confirmada; ver o `app.log` se repetir.
  **Pista do `preview.12` (2026-11-29):** a linha `launcher layout:` mostrou que `Process.MainWindowHandle` do Playnite aponta
  para uma janela **minimizada** (`-32000,-32000 160x28`) em todos os casos, com e sem troca de resolução. Ou seja, o app
  trazia "para a frente" uma janela minimizada, que não mostra nada. Correção em teste: escolher a janela visível e não
  minimizada do processo (e restaurar se só houver a minimizada); o log agora lista todas as janelas do processo.
  **`preview.13` testada (2026-11-29):** a barra continuou. Agora o app pega a janela certa, e ela aparece como
  `-8,-8 2576x1440` com o monitor `0,0 2560x1440` ("covers monitor: no"): tamanho de tela cheia, mas deslocada como uma
  janela maximizada, então a borda de baixo não chega ao fim da tela e o Windows não a trata como tela cheia. Só acontece
  quando a resolução muda com o jogo na frente; trocando com o Playnite na frente, ele se ajusta sozinho. Sem a ferramenta
  externa à mão, o autor pediu a terceira correção: ao voltar ao launcher, se a janela for pelo menos do tamanho do
  monitor mas não o cobrir, o app a encaixa no monitor (`SetWindowPos`), medindo em pixels reais. Janela menor que o
  monitor (maximizada comum, que para na barra) fica como está.
  **Repetiu em 2026-11-29 17:50 com o Resonance (Game Pass):** o autor mudou a resolução pelo overlay (2560x1440 para
  3840x2160, 17:50:14), o overlay fechou com "Windows did not give the focus back to the window that had it" (17:50:17),
  o combo fechou o jogo e o app trouxe o Playnite para a frente (17:50:42); a barra continuava visível às 17:50:59.
  Suspeitas, nenhuma confirmada: (1) a mudança de resolução no meio da transmissão, com o Playnite ficando no tamanho
  antigo; (2) o Windows não refazer a checagem de "tela cheia" quando o jogo fecha e o Playnite já está na frente. Testes
  para separar: A) fechar o Resonance com Select + Y **sem** mudar a resolução; B) mudar a resolução e fechar **outro**
  jogo. Se duas correções falharem, pedir o relatório de diagnóstico (regra do projeto).

## Backlog (sem PR marcado)

- **Dependências travadas de propósito** (`.github/dependabot.yml`): `Microsoft.Windows.CsWin32` em 0.3.106 (a 0.3.371 muda as assinaturas geradas, com handles `void*` e parâmetros `Span`, e quebra a compilação em cerca de 10 pontos; migrar à mão em PR próprio) e `xunit.v3` em 3.x (a 4.x só roda pelo executor Microsoft.Testing.Platform do SDK do .NET 10 e exige refazer os passos de teste e cobertura do CI). As ações `github/codeql-action/*` andam juntas num grupo, porque `init`, `autobuild` e `analyze` precisam da mesma versão.

- Instalador (PR próprio, ainda não existe): tarefa agendada para o auxiliar iniciar o SunshineHelper quando ele não
  estiver aberto (ADR 0002 e 0003; hoje o auxiliar desiste em 2 s e a transmissão começa sem perfil, então o app
  precisa estar aberto antes), concessão da permissão do RTSS (ADR 0012) e, a decidir, abrir o RTSS sozinho se ele
  estiver fechado.
- Segunda cópia do app: hoje ela sai em silêncio; melhor seria trazer a janela da primeira para a frente.
- Tela Log: quebrar as linhas longas (ou opção) e deixar Copiar e Abrir a pasta sempre visíveis, sem rolar a página.
- Overlay: mostrar na tela que o combo de fechar foi reconhecido (pedido do autor no teste do PR D; vem com a janela do
  overlay, PR F).
- Overlay: ler controles no estilo PlayStation (DualShock 4 virtual do Sunshine), que o XInput não vê (ADR 0015).
- `LEIA-ME.md` do pacote também em inglês (hoje só em português; as notas da release já são nas duas línguas).
- Depois do instalador: release oficial com `release-please` e atestado de procedência (o `SHA256SUMS.txt` e o zip já saem
  do workflow do pré-lançamento); assinatura de código (SignPath) a cargo do autor.
- Ícone no instalador (o `.exe`, a janela e a bandeja já têm o ícone; o instalador ainda não existe). Fontes embutidas e
  opção manual de tema (claro/escuro) seguem no pacote de design.
- **Aviso do SmartScreen:** some com assinatura de código (a Fundação SignPath assina projetos de código aberto de
  graça; o pedido é do autor e leva dias ou semanas) e, depois, com a reputação do programa; em certificado pago
  (validação estendida) a reputação vem mais rápido. Até lá o `LEIA-ME.md` do pré-lançamento explica como seguir.
- **Atualização automática do app** (pedido do autor em 2026-11-23, deixada para uma etapa mais consolidada). Plano em dois
  PRs: (1) só avisar que há versão nova, consultando as releases do GitHub, com opção de desligar a consulta; (2) baixar,
  conferir o SHA256 e trocar os dois `.exe`, que pede ADR, Opus · esforço alto e revisão de segurança. Sem assinatura de
  código e sem instalador, o SHA256 só garante que o arquivo não veio corrompido, não quem o publicou.
- **Longo prazo (só depois de todo o escopo pronto):** telemetria própria do app, no estilo do OSD do RivaTuner
  (monitoramento de desempenho na tela; a decidir, sempre local, nada enviado pela internet), e um **limitador de FPS
  próprio**, para o app não depender do RTSS. Para o limitador, a direção a investigar é o driver da placa de vídeo
  (cada fabricante tem uma interface própria, a do autor é AMD), que não injeta código no jogo como o RTSS faz.
  Pede ADR e Opus · esforço alto.
- Reler o nível de log do Sunshine quando o arquivo for recriado (hoje só depois de reiniciar o app).
- Modelo de pedido para abrir cada sessão (Etapa, Ler, Fora do escopo), a cargo do autor.

## Mapa dos documentos

- Decisões: `docs/adr/README.md` (índice).
- Plano e portão: `docs/fase1-plano.md`, `docs/fase1-portao.md`.
- Testes no PC: `docs/testes-manuais.md`. Diagnóstico: `docs/diagnostico.md`.
- Origem dos fatos do Sunshine: `docs/fase0-resultados.md`, `docs/fase0-analise-de-logs.md`.
