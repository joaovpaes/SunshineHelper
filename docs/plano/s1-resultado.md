# S1 · cortina × jogos de referência (2026-12-09)

Spike descartável, feito **pelo teste automatizado no AP4** (Sunshine + Moonlight, controle virtual, Playnite em tela
cheia, v0.1.0), sem ajuda manual do João. Scripts: `tools/spike_s1_cortina.ps1` (a sonda: uma janela preta
sem ativação e sem clique, sempre à frente, mais um registro a cada 500 ms) e `tools/spike_s1_jogos.ps1` (abre cada JR
pelo controle como no uso real, liga a sonda, tira prints do PC, encerra por "Sair do Jogo", fecha o que sobrou e
dá `cleanup`). O mapa JR → posição na lista do Playnite fica fora do repositório (nomes de jogos não entram aqui).

## Resultado por jogo (cortina ligada do clique em Jogar até 50 s depois)
| ID | Origem | API gráfica carregada (processo em primeiro plano) | Tela cheia | O que passou à frente entre o Playnite e o jogo |
|---|---|---|---|---|
| JR1 | Sem launcher | Vulkan e DirectX 12 | sem borda, cobre o monitor | ~0,6 s de outra janela do Windows (o editor), depois o jogo |
| JR2 | Sem launcher, administrador | **não identificada**: nenhum módulo gráfico no processo da janela (o jogo pode renderizar em outro processo) | sem borda, cobre o monitor | só o jogo, ~0,5 s sem cobrir o monitor |
| JR3 | Loja da Microsoft | DirectX 12 (antes, o `gamingservicesui` com DirectX 11) | sem borda, cobre o monitor | janela do serviço de jogos da Xbox por ~9 s |
| JR4 | Steam | DirectX 12 (e DirectX 11) | sem borda, cobre o monitor | janela da Steam (`steamwebhelper`), o Playnite de volta à frente e outra janela por ~2 s, depois o jogo |

## Respostas às perguntas do plano
- **Tela cheia exclusiva?** Nenhum dos 4. O estado de tela cheia do Windows (`SHQueryUserNotificationState`) ficou em 2
  (tela cheia sem borda) em todas as amostras; o valor 3 (Direct3D exclusivo) nunca apareceu. A cortina não colide com
  "tela cheia exclusiva" nesses 4 jogos.
- **Foco.** A cortina (`WS_EX_NOACTIVATE`, `WS_EX_TRANSPARENT`, `WS_EX_TOPMOST`) **nunca ficou com o foco** em 755
  amostras, e o jogo recebeu o foco normalmente depois de ela abrir. O jogo abriu e chegou à frente sem clique.
- **Por que a cortina vale.** Nos 3 jogos de origem diferente aparecem janelas alheias à frente por 0,5 a 9 s (Steam,
  serviço Xbox, o próprio Windows): é isso que a cortina deve esconder, e no JR3 e no JR4 ela terá de aguentar vários
  segundos e **minimizar** (não fechar) a janela do launcher (ADR 0034).
- **API gráfica do JR3 e do JR4** estava "a confirmar": confirmada DirectX 12.

## Limites (não provado)
- **Captura pelo Sunshine:** a cortina foi vista no PC (print do PC), mas o que o Moonlight recebe não foi conferido: o print
  do tablet sai preto na transmissão (S-ADB). A cortina aparecer ou não no vídeo fica para o E23, com a medida possível
  pelo log do Sunshine ou pela gravação do PC.
- **Jogo de administrador:** a sonda de um processo elevado não lista os módulos; a API do JR2 segue sem ser conferida.
- Uma execução por jogo; nenhum anticheat nem jogo online (ADR 0057).
- O "Sair do Jogo" fechou os 4 jogos (nenhum ficou aberto), diferente do D-SAIR-JOGO-ABERTO visto antes na Steam.
