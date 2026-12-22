# Estado do projeto até 2026-12-21 (texto inteiro, antes da dieta do DOC6; não ler na rotina)
Última atualização: 2026-12-21 · estável `v0.1.0` · preview `v0.2.0-preview.7` (#517)

## Agora
- Marco: 0.2 · Transições. Plano: revisão 40 ajustada (ROADMAP): Fase 0 → Fase 1 → refino → `v0.2.0-rc.1` → `v0.2.0`
- PV2: PRs 1 a 3 mesclados (#519, #521, #522); causa da entrada lenta com jogo provada: FreeSync (detalhe no histórico)
- PV2, PR 4 (foto do jogo congelado sob o véu, `overlay.coverGame` desligado): mesclado (#523). AP4 (FreeSync ligado,
  0 falhas): entrada com jogo ~67 → ~130/s, menos nas 3 primeiras aberturas seguidas (~66 a 81, sem explicação);
  custo da foto 38 a 58 ms (abertura ~40 → ~80 a 134 ms; 1ª do app 155). Decidido (João, 2026-12-20, opção A): manter atrás do interruptor (padrão no PV0)
- PV2, prova real no celular (2026-12-20): as 3 primeiras lentas eram o vigia de tela do roteiro (sem ele ~150/s); no celular
  ainda há microtravadas que no monitor quase somem (suspeita: transmissão, a medir com as estatísticas do Moonlight)
- PV2, PR 5 (#524): Xbox 4K, 20 min: "fantástico", abertura imperceptível; Wonder com foto 128 a 168/s. Mario Kart isolado
  para depois do 0.2 (D-OVERLAY-JOGO-SEM-FOCO; vira grave se outro jogo repetir)
- PV2, PR 6 (#525): zoom resolvido no Xbox (foto 3840x2160; app vê 2560x1440). Custo da foto 4K 63 a 94 ms (abertura até 139); decisão pendente: foto reduzida em 4K ou seguir para a I40
- Mesclado (#526): cortina sai quando o jogo reinicia sozinho e volta (D-CORTINA-JOGO-REINICIA, Bloodborne); aprovado no teste do João (2026-12-21)
- I41 (ADR 0066, opção A do João, 2026-12-21): I41a mesclado (#527): ponteiros do Windows transparentes pelo snapshot (`session-cursor`, `transitions.hideCursor` desligado); o Sunshine não tem meio oficial (só o atalho no aparelho)
- I41b mesclado (#528): aba do overlay "Ajustes e recursos" (Tela + Recursos: "Telemetria do RTSS" saiu de Atalhos; linha "Mouse", só com `transitions.hideCursor`). **Falta o teste no aparelho**: mouse some, a linha mostra e esconde, volta no fim
- Revisão 40, decisões: adendos aos ADRs 0042, 0058 e 0025 e ADR 0067 (tema adiado), mesclado (#529). SudoVDA, a reserva do monitor virtual, hoje não cumpre C3 nem C12 (o S9 decide)
- E18, cartão do perfil: ícone "Monitor" virou "TV Stick" (id salvo continua `monitor`); mesclado (#530)
- I42 mesclado (#531): criar o perfil do aparelho pelo overlay (linha na aba Perfis e X em Ajustes e recursos; `overlay.createProfile` desligado; adendo ao ADR 0023). Teste do João no Fire TV: ok (2026-12-21); criou, reconectou e usou o perfil novo
- I43a mesclado (#532), "Encerrar sessão" no Início do overlay (ADR 0068; `overlay.endSession` desligado). Teste do João no celular: ok (2026-12-21), 5 encerramentos, 0 avisos no log; 6 s sem jogo, 9 a 16 s com jogo. Falta só ver a linha apagada no app Desktop
- I43b mesclado (#533), cortina de saída (adendos aos ADRs 0068 e 0062), atrás de `overlay.endSession`. Teste do João no celular (2026-12-21): Wonder e Beast encerraram cobertos, e o porteiro sai ~10 ms depois do aviso (antes 4,4 a 4,9 s). **Falhou:** Khazan (30 s para sair; o limite é 15 s) não encerrou; mouse e aviso da Steam apareceram no último segundo. Problemas D-ENCERRAR-JOGO-DEMORADO, D-CORTINA-SAIDA-MOUSE e D-CORTINA-SAIDA-AVISO-STEAM. Sair pelo menu do Playnite não tem cortina (entrou no I43c). Falta o caso sem jogo
- App de uso do João: build do #534 desde 2026-12-21; para voltar, pasta `volta-pr533` (app, porteiro e settings.json)
- I43c mesclado (#534; adendo ao ADR 0068): os 3 problemas acima resolvidos e cortina ao sair pelo menu do Playnite. Reteste do João no celular (2026-12-21): ok; no log, Khazan (28 s para sair), Wonder e saída pelo Playnite cobertos até o fim. Encerrar sessão **sem jogo** não rodou nesta versão (sem a cortina, funcionou na I43a, 12:49:20): conferir no uso. Beast: fora do teste, a pedido do João
- DOC3 mesclado (#535): depois de cada merge, `python tools/fechar_pr.py mesclado N` lê o campo `Fecha:` do PR e escreve plano, diário e problemas; provado no próprio #535
- **Próximo:** DOC6 (o ESTADO passa do limite de 3,5 KB que ele vai cobrar: enxugar no mesmo PR)
- PV0: `overlay.endSession` pede `launcher.clearPlayniteSafeStart` ligado: encerrar com a biblioteca atualizando deixou a marca de modo seguro 1 vez em 5 (o porteiro a apagou às 12:48:59)
- Problemas em aberto: `docs/progresso/ABERTOS.md` (gerado)
- PV2, relato do João: às vezes uma travada na entrada (1 vez); números no `problemas.log`
- Interruptores: 34, dos quais 22 vêm desligados; o estado de fábrica (PV0) se decide antes da `preview.8`
- Toda sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)
- Bloqueios: nenhum

## Último teste no PC
- 2026-12-20 · `main` (#523) no AP4, JR1, FreeSync ligado, `coverGame` desligado e ligado: 0 falhas nas duas rodadas;
  números no `problemas.log`
- 2026-12-20 · `main` (#522) no AP4, JR1, `smoothWindow` desligada e ligada: 0 falhas; com FreeSync desligado: 1 falha
  (2º A do "Fechar o jogo?"); números no `problemas.log`
- 2026-12-20 · `preview.7`, uso livre do João no celular: sem defeito aparente; a 1ª abertura do overlay com jogo ainda
  incomoda. Falta uso mais longo. Issues #508 e #516 fechadas

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- PV0, PV8, PV9, PV10 e E18-CONTROLE · decisões da Fase 1 · DECISÃO · PV0 bloqueia a `preview.8`
- RV1, RV2, RV3, RV5, NB1 e NB4 · recomendações da revisão 40, números de validação e uso do nome · DECISÃO · NB1 e NB4 antes da `v0.2.0` pública
- SS0, ADR 0050 e limpeza pós-0.1 (LIMP) · assinatura, proposta a revisar e restos da limpeza · DECISÃO · não bloqueia
- D-MUSICA-TELA e ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- `ESTADO.md`, `ROADMAP.md` e `diario.log`: fechamento do #535, na `main` local, sem commit; levar no próximo PR

## Histórico
`docs/historico/ESTADO-ate-2026-12-20.md` tem o texto inteiro até esta data (não ler na rotina)

## Linhas tiradas do ESTADO depois (2026-12-21, fechamento do #543)
- DOC6 mesclado (#536): `python tools/checar_docs.py` confere este arquivo, também na CI; testes de janela corrigidos (#537)
- DOC5 mesclado (#538): `CLAUDE.md` até 8 KB (conferido na CI) e regras por pasta em `.claude/rules/`

## Linhas tiradas do ESTADO depois (2026-12-21, PR do PV11)
- CI1 mesclado (#539): teste instável roda no job `quarentena`, que não trava PR; contagem em `python tools/quarentena.py contar`
- CI2 mesclado (#540): falha na CI deixa o artefato `evidencias`, e teste travado é encerrado e aparece pelo nome
- EV1 mesclado (#541): cada teste no tablet deixa `results.json` e uma pasta por caso (`docs/regras/testes-automatizados.md`)
- EV2 mesclado (#542): cada execução no tablet deixa `summary.md` (até 3 KB) com falhas novas, persistentes e consertadas
- EV6 mesclado (#543), fecha a Fase 0: `summary.md` e `results.json` com a abertura do overlay (1ª e seguintes, comum e administrador,
  mediana e p95) e os quadros > 100 ms por tela; o app escreve a linha `frames by screen` ao fechar o overlay
- PV3 mesclado (#544): os quadros lentos de Ajustes e Perfis (até ~1 s) são da troca de resolução ou HDR do Windows;
  a medição agora os separa
- PV11 mesclado (#545): o app confere ViGEmBus, `gamepad_driver = vigembus` e `gamepad = x360` a cada 30 s e avisa
  na bandeja e no Painel; a conferência entra no `relatorio-sessao.md` e no pacote. Só detecta (P8), sem interruptor
- PV12 mesclado (#546, só documentação): a "tela cheia que fecha e abre" é o modo janela fechando pelo porteiro
  (adendo 10 do ADR 0062); nada a corrigir

## Saiu do ESTADO em 2026-12-21 (PV13a)
- PV3, PV11 e PV12 mesclados (#544 a #546); detalhes em `docs/historico/ESTADO-ate-2026-12-21.md`
- PV6 mesclado (#547, só documentação): de 13 a 21/12 a extensão gravou 301 avisos de início e o app recebeu os 301;
  nenhum se perdeu. Problema do aviso de início fechado

## Saiu do ESTADO em 2026-12-22 (PV13b)
- PV8 mesclado (#549): corrigido o BOM do diagnóstico (#548); fechado o "Sair do Jogo" que fechou o JR4; adiados com
  motivo D-MUSICA-TELA (correção já decidida no ADR 0063) e A7 (até o E18)
- PV0 mesclado (#550): tudo ligado de fábrica menos `markProblem`; extensão 1.5.0 lê chave ausente como ligada
