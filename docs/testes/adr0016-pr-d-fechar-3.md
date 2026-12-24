# Fechar o jogo pelo controle: opções e administrador

- ID ou PR: PR D do ADR 0016
- Versão: —
- Situação: automatizado
- Destino: E48d: `CloseGameSecondHoldTests`, `CloseGameAdministratorTests` e `CloseGameReturnTests` (encerrar sem confirmar; administrador sem permissão aponta a tela Geral; sem launcher configurado) e FlaUI (`Fechar_jogo_liga_pela_caixa_e_fica_no_settings_json`: a caixa grava e a tela avisa)

**Antes:** o mesmo de [adr0016-pr-d-fechar-1](adr0016-pr-d-fechar-1.md). Anote o que for diferente: o Windows pode recusar trazer o Playnite (`could not bring ... to the front (it may already be in front)`), o que não é erro se ele já estava na frente.

1. [ ] **Dado** "Encerrar sem pedir confirmação" marcado (só para testar), **quando** segurar o combo num jogo que ignora o pedido, **então** ele é encerrado sozinho depois de 5 s. Desmarque depois.
2. [ ] **Dado** um jogo que roda como administrador (Playnite elevado no Sunshine), **quando** segurar o combo, **então** o app não fecha e o log avisa `... runs as administrator ... untick 'Run as administrator'`. No Sunshine, desmarque "Run as elevated" no app do Playnite e repita o caso normal.
3. [ ] **Dado** a lista de programas do launcher vazia, **quando** marcar a caixa de novo, **então** a tela avisa que, sem o nome do launcher, o combo pode fechá-lo.
