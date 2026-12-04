# Estado do projeto

Uma página para retomar o trabalho sem reler tudo. O Claude atualiza este arquivo no fim de cada PR
(regra no `CLAUDE.md`); não há trava no CI. Última atualização: **2026-12-04**, PR A1 da adaptação.

## Agora: adaptação à nova visão (A1 a A10)

- **Congelado até o fim da adaptação:** nada em `src/` nem em `tests/`.
- **Feito:** A0 (plano aprovado) e A1 (novo `CLAUDE.md`, `docs/regras/`, 8 skills; o `CLAUDE.md` anterior está em
  `docs/historico/`). **Próximo:** A2 (`docs/a2-estado`). Ordem: A1 → A2 → A3 → A8 → A9 → A7 → A4 → A5 → A6 → A10.
- **Informado pelo autor (2026-12-04):** testou e usa até a `preview.20`; ADRs 0014 a 0019 devem passar a "aceita"; o
  PR #171 fica ignorado, porque o projeto vai ser reestruturado.
- **A resolver nos próximos PRs:** o modelo de PR e o `CONTRIBUTING.md` ainda citam as regras antigas (A5). O briefing
  diz que `SunshineHelper.exe --diagnose` já existe, mas não existe no código (rever no A5, bloco do `bug.yml`, e no T9).

O texto abaixo é o estado anterior à adaptação; o A2 o move para `docs/historico/`.

## Onde estamos

**Fase 1 (núcleo): feita.** Estão prontos (o que já foi testado no PC do autor está em `docs/testes-manuais.md`): snapshot atômico e recuperação,
orquestrador, módulos de resolução, HDR, FPS (RTSS) e launcher, canal do pipe com o auxiliar de gatilho,
leitor do log do Sunshine, bandeja e janela (Painel, Geral, Perfis), log de diagnóstico e relatório de
diagnóstico. As decisões D2 (falha de um módulo vira aviso) e D3 (sessão anterior presa é restaurada antes da
nova) estão no ADR 0011 e passaram no teste do PC. Situação do portão: `docs/fase1-portao.md`.

**Último PR mesclado:** #169 (adendo do ADR 0022: a extensão do Playnite 0.2.0 silencia a música do modo tela cheia enquanto o jogo roda; roteiro "Adendo do ADR 0022", ainda sem teste no PC; vai na `preview.20`). Antes, #168 (notas da `preview.19`, publicada em 2026-11-30 e testada no PC no mesmo dia) e #167 (adendo do ADR 0017, P2: o overlay pega a frente sobre jogos de administrador pela tarefa e pede a frente de novo depois de uma troca de HDR; roteiro "PR P2 do adendo do ADR 0017", ainda sem teste no PC; vai na `preview.19`). Antes, #166 (adendo do ADR 0017, P1: a tarefa de administrador ganha a operação `focus`, que traz o overlay do app para a frente; revisão de segurança feita; roteiro "PR P1 do adendo do ADR 0017", ainda sem teste no PC). Antes, #165 (ideias para depois da versão estável) e #164 (adendo do ADR 0017). Antes, #163 (diagnóstico: o log passa a mostrar a cadeia de processos quando o jogo de administrador é recusado por "não foi aberto pelo Sunshine", e o programa que fica na frente depois de trocar HDR ou resolução; roteiro "Diagnóstico do jogo de administrador e do foco", ainda sem teste no PC). Antes, #162 (ADR 0023, M1: salvar no perfil pelo overlay; roteiro "PR M1 do ADR 0023", ainda sem teste no PC). Antes, #161 (ADR 0023). Antes, #160 (notas da `preview.18`) e #159 (ADR 0022, L2: botão da extensão do Playnite na tela Geral). Antes, #158 (L1: extensão, leitor e nome nos avisos), #157 (ADR 0022) e #156 (notas da `preview.17`; a `preview.17` foi testada no PC em 2026-11-29 e tudo funcionou). Antes, #155 (adendo do ADR 0021: pausa mantida atrás de outra janela e foco pedido com o overlay aberto). Antes, #154 (notas da `preview.16`), #153 (ADR 0021, PR K2: tela Janelas do overlay). Antes, #152 (K1, núcleo) e #151 (ADR 0021). Antes, #149 (notas da `preview.15` e checklist de testes manuais). Antes, #145 a #148 (ADR 0020, PRs J1 a J4: combos por perfil e gravação dos combos pelo overlay; publicados e testados no PC na `preview.15`). Antes, #139 (encaixa a janela do launcher deslocada no monitor; `preview.14`, barra de tarefas resolvida) e #137 (traz a janela visível do launcher, não a minimizada). Antes, #135 (log da geometria do launcher; `preview.12`), #133 (aviso do fechar jogo aparece durante a segurada). Antes, #132 (notas da `preview.11`, versão publicada) e o PR do aviso (#131; correção do temporizador logo depois). Antes, #130 (o detector de combos passa a avisar quando a segurada começa e quando é cancelada; ADR 0015). Antes, #129 (roadmap: uso de memória), #128 (roadmap: gravar combos pelo overlay) e #127 (roadmap: aviso ao segurar o combo de fechar o jogo). Antes, #126 (notas da `preview.10`). Antes, #125 (o botão que fecha o overlay não chega mais ao jogo; tarefa agendada fora do mesmo segundo; soltura sem resposta tenta de novo), #124 (ESTADO), #123 (sondagem de janela de administrador com mensagem registrada, achado da revisão no Opus; notas da `preview.9`) e #122 (pausa e "Fechar janela" de jogos de administrador pela tarefa). Antes, #108 (PR I3: LT e RT valem no combo, dica na tela Controle). Antes, #107 (PR I2: jogos de administrador também pausam, pela tarefa agendada) e #106 (PR I1: pausar o jogo com o overlay aberto, desligado de fábrica). Antes, #105 (ADR 0019). Antes, #104 (foco do overlay mais firme), #93 (Atalhos nas notas da `preview.7`), #92 (PR H2: tela Atalhos no app), #91 (PR H1: tela Atalhos no overlay, envia as teclas por SendInput), #90 (notas da `preview.7`). Antes, #89 (PR G3: telas Perfis e Ajustes na janela do overlay), #88 (ADR 0018, PR G2: lógica das telas Perfis e Ajustes), #87 (PR G1: núcleo da troca de perfil no meio da sessão, sem tela; o ADR 0018 veio no #86), #85 (texto do log), #84 (ADR 0015, PR F: janela do overlay com L3 + R3, tela Início e "Restaurar agora") e #83 (PR E: tela Controle para gravar os combos e testar o tempo de segurar), #82 (ESTADO) e #81 (notas da `preview.6`). Antes, #80 (README e guia atualizados com o combo, revisão do analisador) e #79 (resultados do teste do D2c). Antes, #78 (ADR 0017, D2c: o combo fecha jogos de administrador pela tarefa agendada; testado no PC com o Mario Recomp elevado, com o Playnite com e sem administrador). Antes, #77 (ADR 0017, D2b: permitir e remover pela tela Geral, com cópia em Program Files e tarefa agendada; testado no PC: a tarefa roda sem aviso do Windows). Antes, #76 (ADR 0017, D2a: modo `elevated-close` no auxiliar; testado à mão no PC com o MKW Recomp elevado: fechou), #75 (ADR 0017) e #74 (fechar o jogo pelo controle no Windows, desligado de fábrica; testado no PC com um jogo comum: fecha e o Playnite volta). Antes, #73 regras do "fechar o jogo", #72 regra A/B do overlay, #71 leitor XInput, #70 detector de combo e seção `controller`, #69 ADRs 0015 e 0016.
**Versão de testes atual:** `v0.1.0-preview.18` (nome do jogo pela extensão do Playnite; **testada no PC em 2026-11-30: funcionou**). Antes, a `preview.17` (correções da tela Janelas; **testada no PC em 2026-11-29: tudo funcionou**). Antes, a `preview.16` (tela Janelas, testada no PC em 2026-11-29: funcionou, menos a pausa e o Odyssey). Antes, a `preview.15` (combos por perfil, testada no PC). Histórico mais antigo: `v0.1.0-preview.10` (o B que fecha o overlay não chega mais ao jogo), publicada e **testada no PC** em 2026-11-29: pausa e volta de jogos de administrador (Mario Recomp e "wonder" elevados) sem a espera de 12 s, e "Fechar janela" fechando o Mario pela tarefa. Nessa rodada o Windows não deu o foco ao overlay nenhuma vez (com a pausa ligada não atrapalha). Antes, a `preview.9` (pausa e Alt + F4 de jogos de administrador) e a `v0.1.0-preview.8` (foco do overlay mais firme, pausa opcional do jogo, inclusive de administrador, e LT/RT nos combos), as duas de 2026-11-29. Antes delas, a `v0.1.0-preview.7` (overlay com Perfis, Ajustes, Atalhos e Restaurar agora; telas Controle e Atalhos), publicada em 2026-11-28. A `preview.7` foi testada no PC do autor em 2026-11-29: overlay, troca de perfil, ajustes, troca de HDR no meio da transmissão (0,5 a 0,9 s por troca), atalhos, telas Controle e Atalhos e a volta no fim da sessão funcionaram. Problema achado: com o overlay aberto o jogo continua recebendo o controle (risco R8), mesmo quando o overlay pega o foco (o Super Mario Odyssey Recomp lê o controle em segundo plano); em 2 de 6 aberturas o Windows nem deu o foco. O Windows mostra o aviso do SmartScreen porque não há assinatura de código.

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
| **Feito:** ADR 0023 (#161) e M1 (#162), 2026-11-30; falta testar no PC (roteiro "PR M1 do ADR 0023") | **Salvar no perfil pelo overlay:** botão "Salvar no perfil" na tela Ajustes, para gravar o ajuste feito no meio da transmissão (resolução, HDR, FPS) no perfil ativo e valer nas próximas. Hoje a troca vale só até o fim da sessão (ADR 0018) e o perfil só muda pela tela Perfis do app. A decidir antes: salvar só no perfil ativo ou também criar perfil novo; pedir confirmação no overlay para um toque sem querer não mudar o perfil de vez. Precisa de ADR curto | Opus · alto no ADR, Sonnet · médio na tela |
| feito (aguarda teste no PC) | **Aviso na tela ao segurar o combo de fechar o jogo** (pedido do autor, 2026-11-29): janela no canto superior direito, no visual do overlay, sem foco e sem clique, com o nome do jogo, a barra até o tempo de segurar, "Cancelado" ao soltar e o resultado por ~4 s. Detector no #130; janela neste PR. **Fica para depois:** usar o mesmo aviso para o combo do overlay e o resultado "segure de novo" com contagem regressiva. | Sonnet · médio |
| **Feito (2026-11-29):** J1 a J4 mesclados e publicados na `preview.15`; o autor testou no PC o checklist da `preview.15` e tudo funcionou. Fica de fora, por decisão do ADR: "Salvar no perfil pelo overlay" (roadmap abaixo) | **Gravar os combos pelo overlay** (pedido do autor, 2026-11-29): no PC, fora da transmissão, quase nunca há controle ligado, então a tela Controle do app pouco serve. Uma tela "Controle" no overlay com, para cada combo (abrir o overlay e fechar o jogo): gravar, tempo de segurar, ligar/desligar e voltar ao padrão. **Gravar com o mesmo controle que navega:** em modo de gravação o overlay para de navegar; a pessoa aperta e segura os botões novos e a gravação termina quando ficam parados por uns 2 s; sem nada em 10 s, cancela. Mesmas regras da tela do app (reaproveitar o gravador de combo); combo que não passa é recusado com o motivo. **Não ficar trancado fora:** ao trocar o combo que abre o overlay, pedir para apertar o novo uma vez; sem confirmação em 15 s, volta ao anterior. O jogo fica pausado durante a gravação (com a pausa ligada). Salva no mesmo `settings.json`, e a tela do app mostra a mudança. | Opus · alto na gravação e confirmação (máquina de estados do combo), Sonnet · médio na tela |
| depois (quando o app estiver mais maduro) | **Analisar o uso de memória do app** (preocupação do autor, 2026-11-29): com o app ocioso, o Gerenciador de Tarefas mostra cerca de **190 MB** para o `SunshineHelper.exe` (o Sunshine usa cerca de 15 MB ocioso). Considerado alto para um app de bandeja. Ponto bom: **durante a transmissão o uso não sobe** (continua em ~190 MB). Só anotar por ora; analisar depois das funcionalidades principais. Por onde começar: medir o que ocupa (WPF e .NET já pesam; ver se há janela ou tela carregada à toa, se o `Server GC` está ligado, se a configuração `TieredPGO`/`ReadyToRun` ou o corte de assemblies ajudam, se o overlay mantém imagens em memória) e comparar com o app minimizado na bandeja. | Sonnet · médio (medição), Opus só se mexer na arquitetura |
| ADR 0022 aceito (#157); L1 feito (extensão do Playnite no repositório e no zip, leitor do arquivo, nome no aviso de fechar o jogo e na confirmação da tela Janelas; aguarda teste no PC, roteiro "PR L1 do ADR 0022"); L2 feito (seção Extensão do Playnite na tela Geral: pasta, instalar/atualizar, remover; aguarda teste no PC, roteiro "PR L2 do ADR 0022"); falta publicar numa versão. ADR 0022 (2026-11-29): o banco do Playnite fica trancado com ele aberto, então o nome vem de uma **extensão do Playnite** instalada por um botão na tela Geral; PRs L1 e L2 | **Nome do jogo (como está no Playnite) nos avisos** (pedido do autor, 2026-11-29): o alerta de fechar o jogo mostra o nome do processo (`SuperOdysseyRecomp`, `wonder`); o ideal é o nome que o Playnite mostra. **Decisão do autor:** ler a biblioteca do Playnite (o banco local com a pasta de instalação e o executável de cada jogo) e achar o jogo pelo caminho do processo. A **pasta de dados do Playnite fica configurável no app** (versão portátil, outra pasta); **sem pasta configurada, tudo funciona como hoje** (nome do processo). Cuidados: o formato do banco é interno do Playnite e pode mudar entre versões (ler só para leitura, tolerar falha e cair no nome do processo, sem travar nem escrever nada); ADR curto antes, confirmando no manual e no código aberto do Playnite onde ficam os dados e o formato; o mesmo nome serve ao aviso de pausa e ao log. | Opus · médio (formato e leitura) ou Sonnet · médio (tela e uso do nome) |
| **Feito (2026-11-29):** J1 a J4 na `preview.15`, testado no PC (checklist da `preview.15`) | **Combos por perfil** (pedido do autor, 2026-11-29): os combos de abrir o overlay (L3 + R3) e de fechar o jogo (Select + Y) hoje são **globais** (`controller` no `settings.json`). Cada perfil poderia ter os seus, ou herdar os globais. Motivo real: o controle do celular tem um comando próprio com Select + Y para parear, então o combo de fechar o jogo dispara junto com o do aparelho; com um combo diferente só no perfil do celular o conflito some. Pontos a decidir no ADR: mudança no esquema do `settings.json` (`schemaVersion` sobe, com migração; perfil sem combo próprio usa o global), o `ControllerWatcher` trocar os combos quando o perfil é aplicado e ao trocar de perfil pela tela Ajustes, o que mostrar na tela Controle (global e por perfil), e perfil que ainda não foi identificado (usa o global). Junta bem com "Gravar os combos pelo overlay". | Opus · alto (esquema e máquina de estados do combo) |
| ADR 0021 aprovado (#151); K1 feito (#152, núcleo); K2 feito (#153) e publicado na `preview.16` (#154); testado no PC em 2026-11-29: funcionou, menos a pausa (perdida ao trazer outra janela à frente) e o Odyssey (a janela não vinha); corrigido pelo adendo do ADR 0021 (roteiro "Adendo do ADR 0021"), aguarda teste | **Tela Janelas do overlay** (pedido do autor, 2026-11-29): lista como o Alt+Tab; A traz à frente, X fecha (todas menos Windows, Sunshine, este app e o launcher), Y finaliza (regras do combo de fechar o jogo), X e Y com confirmação. Decisões no [ADR 0021](adr/0021-tela-janelas-do-overlay.md). Combo de fábrica do overlay fica L3 + R3 (decisão do autor, 2026-11-29: com combo por perfil, não incomoda). | Opus · alto no K1, Sonnet · médio no K2 |

## Decisões em aberto

- **D1, FPS sem administrador:** decidida no ADR 0012 (permissão só no arquivo `Profiles\Global`, concedida
  uma vez pelo UAC). Confirmada no PC (teste do 15b-1).

- **Bugs achados no PC em 2026-11-30 (em investigação):**
  1. Um jogo de administrador (`wonder`) passou a ser recusado pela tarefa ("not started by Sunshine"): não fechava nem pausava. Provável causa: a família do processo quebrou (um processo do meio fechou), ou cópias extras abertas pelo Playnite. O Playnite não acompanhava o jogo aberto por atalho como administrador; o autor mudou os atalhos para o modo de rastreamento "Nome do processo".
  2. Depois de trocar o HDR, o Playnite toca a música e o app perde o jogo da frente. Com um jogo de administrador na frente, o Windows não deixa o app (sem administrador) pegar a frente.
  - Plano combinado: PR de diagnóstico (#163, mesclado), adendo ao ADR 0017, seção 7 (#164, mesclado), **P1** (#166, mesclado: a operação `focus` no auxiliar, com revisão de segurança; precisa clicar em **Atualizar** na tela Geral; roteiro "PR P1 do adendo do ADR 0017") e **P2** (o app usa a operação ao abrir o overlay com um jogo de administrador na frente e pede a frente de novo depois de uma troca de HDR; roteiro "PR P2 do adendo do ADR 0017"). Opus · alto. A regra "aberto pelo Sunshine" só muda depois de ler as linhas `ancestry:` do log, em adendo próprio.
  - Teste da `preview.19` (2026-11-30): o overlay abriu sempre com foco (inclusive sobre o Mario de administrador), a frente não se perdeu depois das trocas de HDR (`focus:` mostra o SunshineHelper antes, 1 s e 3 s depois) e a troca de janelas ficou mais consistente. A música do Playnite continua voltando depois de trocar o HDR: não é foco, é o Playnite. Correção no adendo do ADR 0022 (seção 5): a extensão silencia a música do modo tela cheia enquanto o jogo roda (extensão 0.2.0).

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
- Faixa de barra de tarefas sobre o Playnite: **resolvida (2026-11-29), testada no PC com a `preview.14`.** Causa: quando a
  resolução muda pelo overlay com um jogo na frente, a janela do Playnite volta com o tamanho da tela mas deslocada como
  uma janela maximizada (`-8,-8 2576x1440` num monitor `0,0 2560x1440`); a borda de baixo não chega ao fim da tela, o
  Windows não a trata como tela cheia e a barra fica por cima. Caminho: a `preview.12` trouxe a linha de diagnóstico
  `launcher layout:`; ela mostrou que `Process.MainWindowHandle` apontava para uma janela minimizada (#137: o app passa a
  escolher a janela visível do processo, restaurando se só houver a minimizada, e a linha lista todas as janelas); a
  `preview.13` mostrou o `-8,-8`; o #139 (`preview.14`) encaixa a janela no monitor com `SetWindowPos`, medindo em pixels
  reais (a escala do Windows muda junto com a resolução). Teste da `preview.14`: nas duas trocas (2560x1440 para 3840x2160
  e de volta) o log mostrou `fitted 'Playnite.FullscreenApp' to its monitor` e depois `covers monitor: yes`, e a barra não
  apareceu. O app só mexe na janela do launcher configurado, logo depois de fechar um jogo, e só quando ela tem o tamanho do
  monitor mas está deslocada. Se voltar, ver o `app.log` (linha `fitted` ou o aviso `could not be fitted`).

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
- Reler o nível de log do Sunshine quando o arquivo for recriado (hoje só depois de reiniciar o app).
- Modelo de pedido para abrir cada sessão (Etapa, Ler, Fora do escopo), a cargo do autor.

## Depois da primeira versão estável (ideias do autor, avaliar só depois)

Pedido do autor em 2026-11-30. Nada daqui entra antes da **primeira versão estável** (sem "preview"): o app
funcionando por inteiro para o uso do autor, com o design system aplicado e tudo testado. Cada ideia é avaliada
nessa hora; as marcadas "viabilidade" começam por um estudo curto, antes de qualquer código. Tudo que mexe no
sistema, baixa programas ou toca no Sunshine pede ADR, Opus · esforço alto e revisão de segurança.

- **Só Playnite (decisão de escopo do autor):** como o app ficou muito ligado ao Playnite (inclusive a extensão do
  ADR 0022), ele fica dependente do Playnite e sai do escopo adaptá-lo a outros launchers. Vira ADR quando for
  avaliada; até lá o `README.md` ainda diz que outros launchers são objetivo futuro.
- **Assistente de configuração (Smart Wizard):** configura o app sozinho na primeira abertura.
- **Prep command automático:** deixar o Sunshine já configurado para o SunshineHelper (hoje a pessoa faz à mão).
  Atenção: vai contra a regra atual "não modifica Sunshine nem Moonlight" (`CLAUDE.md`), então pede um ADR que mude
  essa regra, com cópia de segurança do arquivo do Sunshine, pergunta antes e jeito de desfazer.
- **Atualização automática do app** (pedido do autor em 2026-11-23). Plano em dois PRs: (1) só avisar que há versão
  nova, consultando as releases do GitHub, com opção de desligar a consulta; (2) baixar, conferir o SHA256 e trocar os
  dois `.exe`. Sem assinatura de código e sem instalador, o SHA256 só garante que o arquivo não veio corrompido, não
  quem o publicou.
- **Verificador de versões das dependências** (Sunshine, Playnite, RTSS, .NET etc.), avisando quando há versão nova.
- **Instalador com as dependências:** confere o que falta e baixa o que precisar (junto do instalador do backlog).
- **Configuração automática das dependências:** procurar a melhor configuração para o hardware de cada pessoa.
- **Monitor virtual ou transmissão com o monitor desligado** (viabilidade).
- **Telemetria e limitador de FPS próprios** (viabilidade), para o app não depender do RTSS: telemetria no estilo do
  OSD do RivaTuner (sempre local, nada enviado pela internet) e trava de quadros com bom frame pacing. Para o
  limitador, a direção a investigar é o driver da placa de vídeo (cada fabricante tem uma interface própria, a do
  autor é AMD), que não injeta código no jogo como o RTSS faz.
- **Esconder a interface do Windows ao abrir a transmissão** (viabilidade): só aparecem o launcher e o jogo, mais
  perto de um videogame.
- **Wiki** do projeto no GitHub.
- **Doação** na página do GitHub (arquivo `.github/FUNDING.yml`).

## Mapa dos documentos

- Decisões: `docs/adr/README.md` (índice).
- Plano e portão: `docs/fase1-plano.md`, `docs/fase1-portao.md`.
- Testes no PC: `docs/testes-manuais.md`. Diagnóstico: `docs/diagnostico.md`.
- Origem dos fatos do Sunshine: `docs/fase0-resultados.md`, `docs/fase0-analise-de-logs.md`.
