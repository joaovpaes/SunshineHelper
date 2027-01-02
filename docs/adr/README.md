# Índice das decisões (ADR)

Formato e modelo: `0000-template.md`. Um ADR por arquivo; quando um deles for trocado por outro, o antigo recebe
"substituída por NNNN" no campo Status (e o novo diz o que substitui).

| ADR | Decisão | Status | Data |
| --- | --- | --- | --- |
| 0001 | Stack e gatilho de sessão | aceita | 2026-11-22 |
| 0002 | Arquitetura do núcleo (Fase 1) | aceita; elevação substituída por 0012 | 2026-11-22 |
| 0003 | Canal (named pipe) e auxiliar de gatilho | aceita | 2026-11-22 |
| 0004 | Leitor do log do Sunshine | aceita | 2026-11-23 |
| 0005 | Casca da interface (PR 9a) | aceita | 2026-11-23 |
| 0006 | Hospedagem do app, bandeja e Painel (PR 9b) | aceita | 2026-11-23 |
| 0007 | Tela Geral: idioma e caminho do log (PR 9c) | aceita | 2026-11-23 |
| 0008 | Módulo do launcher (PR 10) | aceita | 2026-11-23 |
| 0009 | Tela de perfis (PR 11) | aceita | 2026-11-23 |
| 0010 | HDR é aplicado antes da resolução; adendo: a resolução da transmissão é pedida de novo quando um jogo em tela cheia exclusiva fecha | aceita | 2026-11-23 |
| 0011 | Falha de um módulo vira aviso e sessão anterior presa é restaurada (complementa o 0002) | aceita | 2026-11-23 |
| 0012 | Permissão de escrita só no perfil global do RTSS; o app não é elevado | aceita | 2026-11-23 |
| 0013 | Restaurar sozinho quando o Sunshine encerra no meio da sessão (PR 16) | aceita | 2026-11-23 |
| 0014 | Registro dos aparelhos que conectaram (`devices.json`); adendo E26: guarda a resposta à proposta de perfil | aceita | 2026-11-23 |
| 0015 | Overlay pelo controle: leitura do controle (XInput), máquina de estados do combo e janela (Fase 2); adendo I33: aviso "Aguardando conexão com o Controle…" e ícone de controle desconectado; adendo I32: telemetria do RTSS na aba Atalhos | aceita | 2026-11-23 |
| 0016 | Fechar o jogo pelo controle sem atingir outro programa (Select + Y, proteções, confirmação, pausa); adendo 8: a retomada do mesmo cliente mantém o início da transmissão (F-8); adendo 9: pedir para o jogo fechar no "Sair do Jogo" (M35); adendo 10: "Fechar o jogo" pelo overlay, com pergunta (E19c-2); adendo 12: cartões do canto opacos e maiores (PV9); adendo 13: o jogo volta a rodar só depois que o overlay sai (FL4); adendo 14: encerra sozinho só o jogo mandado fechar e sem janela há 45 s, no resto pergunta (CE1); adendo 15: a aba Janelas pode encerrar o que já estava aberto, o resto não (CE4); adendo 16: com jogo e loja abertos, vale o jogo; adendo 17: com a cortina, só ela diz que o jogo fechou | aceita | 2026-11-27 |
| 0017 | Fechar jogos de administrador: modo elevado do auxiliar, chamado por tarefa agendada (seção 1 substituída por 0061); adendo 9: um Playnite que se reabriu sozinho continua valendo como aberto pelo Sunshine (D-PAUSA-ADMIN-PLAYNITE-BACKUP); adendo 10: nome novo do auxiliar e retirada da permissão antiga; adendo 11: instalar Sunshine, ViGEmBus e RTSS da lista aprovada, só pelo aviso do Windows; adendo 12: mudar a configuração do Sunshine e desfazer, só pelo aviso do Windows; adendo 13: instalar e configurar com um aviso só | aceita | 2026-11-27 |
| 0018 | Trocar de perfil e ajustar no meio da sessão sem refazer a foto de antes (PR G do 0015) | aceita | 2026-11-28 |
| 0019 | Pausar o jogo com o overlay aberto (também os de administrador) e combos que incomodam menos (LT e RT) | aceita | 2026-11-29 |
| 0020 | Combos por perfil (com o global como padrão) e gravação dos combos pelo overlay, com confirmação para não ficar trancado fora | aceita | 2026-11-29 |
| 0021 | Tela Janelas do overlay: lista como o Alt+Tab, trazer à frente, fechar (quase todas) e finalizar (regras do fechar o jogo), com confirmação; adendo 8: "Voltar ao Playnite" mantém o jogo congelado; adendo 9: o Y também encerra programa aberto antes da transmissão, com pergunta própria (CE4); adendo 10: fechar o próprio jogo tira o overlay da tela | aceita | 2026-11-29 |
| 0022 | Nome do jogo nos avisos, contado por uma extensão do Playnite (o banco do Playnite fica trancado com ele aberto); adendo 6: a música que volta é da opção "Silenciar quando em segundo plano" | aceita | 2026-11-29 |
| 0023 | Salvar no perfil pelo overlay: só o perfil em uso, só os itens mudados à mão, com confirmação; adendo I42: criar o perfil do aparelho que usa o padrão; adendo E26: propor o perfil ao aparelho novo, com cartão discreto e a pergunta no overlay | aceita | 2026-11-30 |
| 0024 | RTSS como único limitador de FPS (exceção consciente ao código aberto) | aceita | 2026-12-01 |
| 0025 | Escopo exclusivo Playnite; adendo: jogos como itens no Moonlight ficam fora (MK5) | aceita | — |
| 0026 | Monitor virtual como complemento opcional por provedor (Nenhum e Driver; sem hardware) | planejada | — |
| 0027 | Instalação completa e smart wizard (dependências, apps do Sunshine, Playnite, modo resgate); E21: lista aprovada no código, sem winget, só Playnite, Sunshine, ViGEmBus e RTSS; E52: mudar o mínimo no Sunshine, valor por valor, com desfazer que preserva o que a pessoa mudou; vídeo por marca: só AMD recebe recomendação (`amd_max_au_size`, sem AV1); E5: assistente em 5 passos, tela Saúde, um aviso do Windows só; E22: o app cria no Sunshine o aplicativo que abre o Playnite pelo porteiro; E13: resgate é o app com `--rescue`, em processo próprio, que assume o lugar do app travado | planejada; E21, E52, S-VALOR-AMD, E5, E22 e E13 decididos | 2026-12-29 (E21, E52, S-VALOR-AMD, E5, E22), 2026-12-30 (E13) |
| 0028 | Instalador e atualização com Velopack: app, dados e programas do Sunshine em pastas separadas; o app avisa só de versão estável e o usuário autoriza baixar e clica para instalar, sem transmissão; Trigger e porteiro numa pasta fixa do usuário, sem administrador | aceita | 2026-12-28 |
| 0029 | Overlay congela antes de aparecer; pausa obrigatória; alvo pela extensão; adendo 5: programa de loja nunca é pausado; adendo 6: janela antes de congelar, testada e retirada (entrada lenta em jogo a 60 é limitação conhecida); adendo 7: jogo aberto por um intermediário de outra pasta | aceita | 2026-12-06 |
| 0030 | Congelar o Playnite com o overlay aberto | aceita | 2026-12-06 |
| 0031 | Leitura de controles HID / Windows.Gaming.Input | planejada | — |
| 0032 | Memória do projeto em camadas, protocolo de sessão e relatório de progresso | aceita | — |
| 0033 | Sunrise DS v2 (linguagem Xbox Series) como padrão visual | aceita | — |
| 0034 | Transições sem Windows: cortina do app; Playnite e launchers configurados pelo app só durante a sessão, com reversão | aceita (cortina, E23); Playnite feito no E12; adendo E23-CORTINA-DIALOGO: pergunta na frente tira a cortina; adendo D-CORTINA-SAIDA-PELO-JOGO: sair pelo menu do jogo mostra a cortina; adendo PV14: barra, fundo preto e mouse só na transmissão pelo porteiro; adendo D-CORTINA-JANELA-NA-FRENTE: janela que o jogo fechado deixa fica atrás do Playnite; adendo CE2: aos 15 s toda cortina mostra a saída no B; ajuste D-CORTINA-SAI-ANTES-AO-ENCERRAR: saiu o jogo, 15 s inteiros para o Playnite; ajuste D-CORTINA-AVISO-CEDO-NA-CONEXAO: ao conectar, a saída aparece aos 25 s; adendo D-CORTINA-COM-OVERLAY-ABERTO: jogo congelado pelo overlay não abre a cortina | 2026-12-28 |
| 0035 | Extensão do Playnite em C# (plugin do Playnite 10, SDK 6.20; lógica separada da casca); canal pelo arquivo `playnite-game.json`; divisão E12a a E12d | aceita | 2026-12-11 |
| 0036 | Esteira automatizada: CI em dois níveis, auto-merge, Dependabot, hooks e scripts de bastão (release-please retirado, adendo de 2026-12-09; quarentena de teste instável, adendo de 2026-12-21; wiki gerada, adendo de 2026-12-31) | aceita | — |
| 0037 | Testes manuais medidos pelo app: autoverificação, simulador, marcar problema, teste da semana como issue | aceita | — |
| 0038 | Pacote de diagnóstico v2: coleta de logs das dependências, linha do tempo e resumo, com dados sensíveis ocultos | aceita | 2026-12-05 |
| 0039 | Processo de código: receitas e exemplos de referência, teste antes do código, interruptor de recurso (três grupos na tela Geral, adendo PV0b), PR pequeno, auto-revisão e métricas por PR | aceita | — |
| 0040 | Regra de lançamento: degraus preview, candidata e estável; critérios, gravidade, volta atrás e correção urgente | aceita | — |
| 0041 | Dependências só originais e estáveis; host = Sunshine oficial; clientes Moonlight oficiais (o do Xbox, da comunidade, é testado sem promessa de suporte: 0053); critério de "fork que virou a linha principal"; exceções RTSS, ViGEmBus e monitor virtual | aceita | — |
| 0042 | Controle virtual: ViGEmBus Xbox 360 como padrão; DualShock 4 só depois do E14 (E34); driver pago excluído; escolha única para o PC; adendo: ViGEmBus 1.22.0 é o contorno até existir caminho oficial gratuito (CT1 a CT4, U1-CT) | aceita | — |
| 0043 | Performance como requisito: orçamento de custo, medição automática, teste de fumaça na CI e relatório | aceita | — |
| 0044 | Persistência de dados e regras de log (adendo 2026-12-09: código de evento e resumo da sessão, M19) | aceita | — |
| 0045 | Recuperação após desligamento e queda de energia, antes do login (R1 a R3) | aceita | — |
| 0046 | Faixa de correção no meio do ciclo | aceita | — |
| 0047 | Assinatura gratuita (SignPath Foundation) contra o SmartScreen; WDSI por versão estável; adendo 2026-12-20: alerta do Defender no auxiliar encerrado, envio e aviso só se alertar; adendo 2026-12-29: assinatura no fim do projeto, com testadores e estrelas | aceita | — |
| 0048 | Testes automatizados de UI/UX sem tokens (L1 a L4; aprovação visual pelo autor) | aceita | — |
| 0049 | Plugins e MCP no Claude: dotnet, dotnet-diag, dotnet-advanced e Microsoft Learn; conferência automática; regra de permanência; adendo: analisador de C# em pré-versão no plugin `dotnet` | aceita | 2026-12-05 |
| 0050 | Vários monitores: monitor de transmissão por ID estável; perfis Exclusivo, Principal e Preservar, sempre escolhidos pelo usuário; topologia temporária no snapshot | proposta | — |
| 0051 | Pré-requisitos e plataforma (P14): hardware do Sunshine; Windows 11 x64 atual, sem legado; nada a mais; pré-requisitos no README e nas notas | aceita | — |
| 0052 | Limite declarado: o ajuste por jogo e por aparelho é do usuário; o app não configura jogos | aceita | 2026-12-03 |
| 0053 | Aparelhos de referência (AP1 a AP6) e política de clientes (esclarece o 0041); adendo: testes rápidos só no celular, demais no teste prático; adendo 2: um só aparelho de teste, o AP4 (tablet), os demais no dia a dia | aceita | 2026-12-03 |
| 0054 | Aviso de sessão: o Claude diz quando abrir sessão nova, compactar ou continuar, por eventos | aceita | 2026-12-03 |
| 0055 | Ciclo guiado pela cota (construção, fechamento, teste), janela de 5 horas e limite de falhas flexível | aceita | 2026-12-03 |
| 0056 | Registro e triagem de ideias (`ideias.log`, issue "Ideia", triagem na abertura do ciclo) | aceita | 2026-12-03 |
| 0057 | Cobertura de teste: launchers testados (Steam, app Xbox) e previstos por modelo; anticheat e multiplayer online adiados | aceita; adendo E24d: mais seis lojas previstas (Riot, CD Projekt RED, Rockstar, Amazon, itch.io, HoYoPlay); loja que espera o "Jogar" pergunta na hora | 2026-12-22 |
| 0058 | Monitor virtual por driver existente no método do Vibepollo; exceção ao 0041 só para este item, com condições C1 a C8; sem adaptador HDMI; adendo: candidatos do S9 revistos, critérios C9 a C12 e U1-VD | aceita (direção; o driver sai do S9) | 2026-12-04 |
| 0059 | Cartão de pedido: um por mensagem, no fim, quatro tipos com resposta fixa; palavras exatas para mesclar, publicar e apagar; "Aguardando o João" | aceita | 2026-12-04 |
| 0060 | Identidade visual: ícone do app (desenho óptico por tamanho e 4 estados de bandeja; adendo de 2026-12-27: marca nova, controle com ondas) e cartões da cortina (4 fontes de capa, sem baixar imagens; cartão do aparelho no perfil) | aceita | — |
| 0061 | Auxiliar elevado separado do Trigger (`SunshineHelper.Elevated.exe`): a quarentena do recurso de administrador não derruba a transmissão; sem burlar o antivírus (adendo 2026-12-14: sem janela de console) | aceita | 2026-12-05 |
| 0062 | Porteiro da transmissão (`SunshineHelper.LaunchWait.exe`): abre o Playnite e espera ele fechar, mesmo se já estava aberto; fechar o Playnite encerra a transmissão; adendo 8: reabre o Playnite em tela cheia já aberto, sem jogo rodando, pelo `--shutdown` (F-7); adendo 9: apaga a marca `safestart.flag` que sobrou do Playnite antes de abri-lo fechado (D-PLAYNITE-SAFEMODE); adendo 10: reabre o modo janela já aberto; adendo 11: trocar para o modo janela encerra a transmissão pelo `--shutdown` (D-MODO-JANELA-NAO-ENCERRA); adendo 12: o app avisa que fechou o Playnite e o porteiro sai na hora (I43b); adendo 13: o porteiro diz quem ainda segura a transmissão e sai por último, também quando o Playnite fecha sozinho (CE3); adendo 14: mantém aberto todo Playnite que abriu ou viu, para o jogo de administrador não perder a ligação com o Sunshine; adendo 15: no fim, o app espera a tela cheia fechar (até 60 s) e apaga o `safestart.flag` antes de reabrir o modo janela; adendo 16: com `--playnite`, o porteiro acha o Playnite sozinho (E22a) | aceita | 2026-12-05 |
| 0063 | Silenciar o Playnite pelo mixer do Windows só enquanto um jogo roda na transmissão (Q4, M9): nota antes do mudo, desfaz só o próprio mudo, módulo do snapshot, interruptor desligado | aceita | 2026-12-06 |
| 0064 | Fila por bloco com autorização única de merge ("pode mesclar a fila"): 3 a 5 itens do ROADMAP, um PR por vez a partir da `main` atualizada; perde a validade em escopo, 2 falhas, Elevated/Trigger, UI, dependência, interruptor, publicar, apagar, regra/ADR (ajusta a regra de não empilhar) | aceita | 2026-12-08 |
| 0065 | Visão e objetivos até a primeira versão estável: camada de console para quem fica no Sunshine e no Moonlight oficiais, no Windows; 4 objetivos com critérios; como o escopo evolui com evidência de uso | aceita | 2026-12-08 |
| 0066 | Ocultar o mouse na transmissão (I41): ponteiros do Windows transparentes durante a sessão e recarregados no fim, módulo `session-cursor` do snapshot, interruptor desligado; chave na aba "Ajustes e recursos" do overlay no PR seguinte | aceita | 2026-12-21 |
| 0067 | Tema do Playnite: base no Solaris, em repositório próprio (recomendação) e adiado até haver usuários; só a conversa com o autor (TM0) pode seguir | aceita (adiamento) | 2026-12-21 |
| 0068 | Encerrar a sessão pelo overlay (I43a): pede para o jogo fechar, depois o Playnite pelo `--shutdown`, e o porteiro encerra a transmissão; nada é forçado; só com o porteiro; interruptor `overlay.endSession` desligado; adendo I43b: uma cortina só, do A ao fim da transmissão; adendo I43c: até 45 s para jogo que já escondeu a janela, sem mouse nem avisos por cima, e cortina ao sair pelo Playnite; adendo CE1: jogo sem janela há 45 s é encerrado e a sessão segue; com janela aos 15 s, a cortina pergunta; adendo CE3: o que nasceu na transmissão e a segura também é fechado, também ao sair pelo Playnite, menos com jogo aberto | aceita | 2026-12-21 |
| 0069 | Um só dono do estado da sessão (REF9): um registro na memória com os fatos (sessão, jogo, loja, encerramento, tela do app), trocado por uma peça só; quem age continua conferindo o processo; quatro fatias sem mudar comportamento; o que a pessoa pode fazer em cada momento vira uma tabela só, com o CE1 | aceita | 2026-12-23 |
| 0070 | Modo desktop, só para corrigir erros (CE5): linha na aba Problema do overlay; mostra o Windows (barra, mouse, sem fundo preto nem cortina) com o Playnite minimizado e o jogo pausado; cartão clicável para voltar, porque o modo mouse do Moonlight tira o controle do PC; jogo de administrador não abre; interruptor `overlay.desktopMode` desligado | aceita | 2026-12-25 |
| 0071 | O app passa a se chamar Game Streaming Helper (GSH), antes da `v0.2.0`: programas, pasta de dados, tarefa, extensão, código e repositório; os dados são copiados na primeira abertura, a pasta antiga fica; logo e favicon novos; o passado não se reescreve; itens NM1 a NM7 | aceita | 2026-12-27 |
| 0072 | Página do projeto em `site/`, no GitHub Pages: HTML e CSS puros em português e inglês, sem script nem cookie, com o Sunrise DS; conferida na CI e publicada só à mão, com "pode publicar"; domínio gamestreaminghelper.com.br, verificado no GitHub (adendo, `docs/dominio-do-site.md`); doações só pelo GitHub Sponsors, nunca obrigatórias nem durante a transmissão (SITE1 a SITE4) | aceita | 2027-01-02 |

Os ADRs 0024 a 0060 vêm do plano da adaptação e foram escritos no PR A6. Data "—": ainda sem data de decisão
registrada. Status "planejada": só o registro, com o contexto; a decisão é tomada no marco do item.

**Cabeçalho padrão** de todo ADR: `# NNNN. Título`, `- Status: ...` e `- Data: ...` (o resto é opcional). A CI
confere, com `python tools/gerar_indices.py --check`, que cada arquivo tem esse cabeçalho e uma linha nesta tabela (e
vice-versa) e que a primeira palavra do status é a mesma nos dois lugares.

Estado geral do projeto: `docs/ESTADO.md`.
