# Registro de testes no PC (novembro de 2026)

Registro histórico tirado do antigo `docs/testes-manuais.md` (PR A4). Os roteiros estão em
[docs/testes/](../testes/INDICE.md). Nomes de jogos foram trocados por categorias.

## Rodada (atualizado em 2026-11-23, à tarde)

Rodada de 2026-11-23 no PC do autor (Sunshine 2026.914, RX 9070 XT, tela 2560x1440):

**Passou**
- Tela Perfis (PR 11b), sem transmitir: lista vazia, criar perfil, erro de resolução com `1920`, "Seguir o
  dispositivo" desliga a caixa, renomear mantém o `id`, troca de idioma.
- Launcher, campos da tela Geral (PR 10b): `abc` dá "Atraso inválido"; `Playnite.FullscreenApp.exe` é salvo
  sem `.exe`.
- Tempo de início da transmissão: imagem no celular em ~3 s (portão, item 4).
- App encerrado à força com transmissão ativa: ao abrir o app de novo a tela voltou, o HDR desligou e o
  Playnite foi fechado (portão, item 2).
- PC reiniciado com transmissão ativa: sem problemas no Painel (portão, item 3).
- Aviso de nível de log: aparece com o Sunshine em Info. Só aparece depois de reiniciar o **app**, não só o
  Sunshine (melhoria futura: reler o log quando ele for recriado). O log do Sunshine confirma o formato real:
  `config: 'min_log_level' = 1` é Debug.
- Restaurar ao encerrar a sessão: a tela voltou ao normal e o Playnite fechou depois do `/cancel`.
- **PR 34 (HDR antes da resolução), 2026-11-23 14:26:** perfil 1920x1080 fixo com HDR ligado. Durante a
  transmissão a tela ficou em 1920x1080 com HDR ativado. O `app.log` mostra `hdr` antes de `display` e a releitura
  aos 3 s com "unchanged since" (antes: "SOMETHING CHANGED IT"). Ao encerrar (Quit), `launcher`, `display` e
  `hdr` foram revertidos sem erro e a tela voltou a 2560x1440 sem HDR.
- Atraso do launcher `30001`: aparece "Atraso inválido" (0 a 30000).
- **PR 12d (relatório de diagnóstico), 15:19:** versão `1.0.0` (sem `<ip>`), IP da descrição virou `<ip>`,
  nome de usuário e IPs reais ausentes, `uniqueid` redigido.
- **PR 13a (falha de um módulo vira aviso), 15:49:** sem administrador, perfil 1920x1080 + HDR + FPS 60.
  `apply module 'fps': Failed` (sem permissão), `revert module 'fps': ok`, `with 1 warning(s)`; tela em
  1920x1080 com HDR; Painel com "Não foi aplicado nesta transmissão: Limite de FPS"; RTSS no limite original;
  ao encerrar, só `launcher`, `display` e `hdr` revertidos.
- **PR 13b (sessão anterior presa), 2026-11-23 16:23:** transmissão normal às 16:21; com a tela em 1920x1080 + HDR,
  `sunshinesvc.exe` foi finalizado pelo Gerenciador de Tarefas (sem Undo) e o SunshineHelper ficou aberto. Ao
  iniciar o Sunshine e transmitir de novo, o `app.log` mostra `session-start found a previous session on disk;
  restoring it first`, os 3 `revert module ... ok`, os `apply module` e a resposta `applied` com o aviso "Uma
  sessão anterior que não foi encerrada foi restaurada antes desta.". O Quit seguinte voltou tudo ao normal.
  (Reabrir o app antes, como numa tentativa anterior, testa só a restauração da inicialização, não o 13b.)

- **PR 15a (RTSS só em memória), 18:01:** sem administrador, opção 6 com limite 60 num jogo comum. O RTSS
  aceitou e a releitura confirmou, mas o jogo seguiu em ~170 FPS e o arquivo `Profiles\Global` não mudou (mesmo
  hash). Conclusão: o caminho só em memória não serve; segue para o 15b (ADR 0012). A ferramenta compilou e rodou.

- **PR 15b-1 (permissão só no perfil global do RTSS, ADR 0012), 18:21:** sem administrador, opção 7 pediu o UAC
  (aceito) e terminou com "seu usuário já pode gravar"; opção 3 com 60: o jogo travou em 60 FPS; opção 5 devolveu
  o limite (estava em 171). A suposição do ADR 0012 (o RTSS regrava o arquivo no mesmo lugar) está confirmada.

- **PR 15b-2 (avisos e botão "Reparar"), ponta a ponta, 2026-11-23 18:40-18:53:** sem administrador, com o app novo.
  Permissão retirada com `icacls ... /remove:g`; em Perfis (FPS "Valor fixo" 60) apareceu o aviso com o botão
  "Reparar"; o UAC pediu uma vez e saiu "Pronto: o app já pode gravar o limite de FPS do RTSS.". Transmissão com o
  RTSS fechado: o Painel avisou que o RTSS não está aberto; com ele aberto o aviso sumiu e o jogo ficou em 60 FPS.
  Ao encerrar (Quit), voltou ao limite anterior (163 FPS no OSD) e à resolução 2560x1440. Observação: a janela do
  RTSS seguiu mostrando 171 no campo "Framerate limit" mesmo com o limite valendo (a janela não relê o perfil);
  não clicar nela durante a transmissão.

- **PR 16 (restaurar sozinho quando o Sunshine encerra, ADR 0013), 19:14-19:15:** transmissão com o perfil "Sala TV 4k"
  (1920x1080, HDR, FPS 60); `sunshine.exe` finalizado pelo Gerenciador de Tarefas com o SunshineHelper aberto. O
  `app.log` mostra `watching 1 Sunshine process(es)` 1 s depois do início, `the Sunshine process of this session is
  gone` e, em seguida, os 4 `revert module ... ok` e `in-process end answered: reason 'sunshine-exited', ok True,
  state 'reverted'`. Tudo voltou em cerca de 4 s, sem reabrir nada, e o Painel mostrou "Nenhuma transmissão ativa". O
  serviço reabriu o Sunshine sozinho com outro PID (27216 para 2088), o caso que a comparação por PID cobre.
  Depois de o Sunshine reabrir, uma transmissão nova com Quit funcionou normalmente.

**Falhou e foi corrigido**
- A resolução do perfil nunca era aplicada. O `app.log` (PR 12c) mostrou que a troca para 1920x1080 funcionava
  e era desfeita logo depois de o HDR ligar. Confirmado com `tools/manual-tests`: ligar o HDR depois de trocar a
  resolução devolve a tela a 2560x1440. Corrigido no PR 34 (HDR antes da resolução, ADR 0010).

**Ícone e iniciar com o Windows (PRs 56 e 57), 2026-11-23, build local no PC do autor:** o ícone novo aparece na
janela, na barra de tarefas e na bandeja; a opção "Iniciar com o Windows, minimizado na bandeja" aparece na tela
Geral e, depois de marcar e reiniciar o PC, o app abriu **só na bandeja**, sem janela. Passou. (Uma cópia antiga já
aberta na bandeja faz a cópia nova sair em silêncio; foi o que confundiu o primeiro teste.)

**Dispositivos e botão "Criar perfil" (PRs 60 e 62), 2026-11-23, `v0.1.0-preview.3` e `.4`:** a tela Dispositivos mostrou
o aparelho com nome, conexões, última vez e perfil. Na preview.4, "Criar perfil para este aparelho" abriu a tela Perfis
com o nome já preenchido, o perfil foi salvo (1920x1080, FPS 120) e a transmissão seguinte usou o perfil novo (`app.log`:
`apply start: profile 'celular'`). Passou.

**Tela Log (PR 64), 2026-11-23, `v0.1.0-preview.5`:** a tela mostrou o fim do `app.log`; com "Mostrar só avisos e erros"
ficaram só as 6 linhas `[WARNING]`/`[ERROR]`, na ordem; Copiar trouxe o mesmo texto. Passou. Ajustes de forma
anotados no backlog (linhas longas sem quebra; botões abaixo da área de texto exigem rolar a página).

**Ainda pendente (na época):** virou o roteiro [pendencias-2026-11-23](../testes/pendencias-2026-11-23.md).

## PR 8 — Leitor do log do Sunshine

Sem passo manual. Diferente dos módulos acima, ler o log do Sunshine é I/O comum
(abrir arquivo, ler linhas) — não precisa de monitor, driver nem Win32, então a
cobertura inteira é automática: `tests/SunshineHelper.Domain.Tests/Monitoring/`
(reconhecimento das linhas, incluindo as fixtures reais de
`tests/fixtures/sunshine/`), `tests/SunshineHelper.Application.Tests/Monitoring/`
(o que fazer com cada evento) e `tests/SunshineHelper.Infrastructure.Tests/Monitoring/`
(acompanhar um arquivo de verdade crescendo, sendo truncado, ainda não existindo). Ver
`docs/adr/0004-leitor-do-log.md`.

## Automatizar isto (pendência, sem PR ainda)

Pedido do autor: transformar estes itens em testes automáticos de verdade, em
vez de checklist manual. Para isso precisa de um jeito de rodar código contra
um Windows real no CI — hoje o `windows-latest` do GitHub Actions roda os
testes de Domain/Application, mas um teste que troque a resolução da tela
precisaria de um runner com monitor (self-hosted, ou aceitar que só valida a
leitura/API sem mudar o modo de verdade). Decidir a abordagem (e se vale a
pena antes da Fase 2, que é quando o `fase1-plano.md` já previa isso) fica
para quando este item for puxado.
