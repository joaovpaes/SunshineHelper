# R1a — Estudo da queda de energia (ADR 0045)

Data: 2026-12-05 · Ciclo C1 · Sem mudança no app (só estudo). Alimenta o R1 (C3).

## Pergunta

Depois de uma queda de energia, o que o Windows mantém das mudanças de uma sessão? (caso real: o PC voltou com a
resolução da transmissão.)

## Fontes

- Código: `PrimaryDisplayModule.cs`, `HdrModule.cs` e `SurvivesReboot` de cada módulo.
- Log do Windows: eventos 41 (Kernel-Power) e 6008 do log System, quedas em 2026-10-27, 11-19, 11-21, 11-28 e 12-02.
- `app.log` do PC do autor (cobre de 2026-11-23 a 2026-12-05: só as quedas de 11-28 e 12-02).
- Registro, só leitura: `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MonitorDataStore`.
- `sunshine.conf`: nenhuma opção `dd_*` (a configuração de tela do próprio Sunshine está desligada; o log dele diz
  "Display device configuration is disabled"). O Sunshine não é a causa.

## Achados

| # | Achado | Evidência | Consequência |
|---|---|---|---|
| 1 | **O Windows grava o HDR de cada monitor** (`HDREnabled` em `MonitorDataStore`). O HDR sobrevive ao reinício e à queda de energia | Registro: o valor existe por monitor (o monitor real tem 0 hoje; outro, 1) | O HDR **precisa** ser devolvido depois de um reinício |
| 2 | **Defeito:** `HdrModule.SurvivesReboot` é `false` ("o Windows restaura sozinho"). Depois de um reinício, a recuperação pula o HDR | Queda de 12-02 06:19 no meio da sessão "XBOX" (HDR ligado às 21:49 de 12-01). No boot: `restore start: 1 module(s) to revert, reboot detected: True` → só `fps` | Contraria o P2: o monitor pode voltar com HDR ligado e o app não desfaz. Correção pequena no R1 (`true` + teste) |
| 3 | A resolução é temporária no código (`ChangeDisplaySettingsEx` com `dwFlags` 0) | Código; nas duas quedas do log, nada indica resolução gravada (11-28: sem sessão; 12-02: o modo já tinha voltado a 2560x1440, ver achado 4) | Não se confirmou que a resolução fica gravada. O caso real é anterior ao log (antes de 11-23) |
| 4 | **Defeito intermitente:** ao ligar o HDR e trocar a resolução na mesma sessão, o modo volta à resolução nativa cerca de 3 s depois | 3 das 32 sessões conferidas com HDR **e** resolução trocados (`SOMETHING CHANGED IT`); 0 das 14 conferidas sem troca de HDR | A transmissão roda na resolução errada. Não é queda de energia; vai para a fila de problemas |
| 5 | **Defeito menor no log:** a linha de abertura de 2026-11-23 mostra `version <ip>` | Uma versão com quatro números (`a.b.c.d`) é mascarada como endereço IP | O diagnóstico perde a versão. **Já corrigido no #37** (11-23, depois dessas linhas; conferido em 12-05) |

## Hipótese para o caso real (não confirmada)

Quando o HDR é ligado, o Windows salva a configuração de tela atual. Se a resolução tivesse sido trocada **antes** do
HDR (ordem antiga, anterior ao ADR 0010), a resolução da transmissão iria junto para o banco. Hoje o HDR vem antes da
resolução, então isso não deveria se repetir. A chave `GraphicsDrivers\Configuration` só pode ser lida como SYSTEM;
confirmar exige um teste controlado no PC (roteiro do R1).

## Recomendação para o R1

1. `HdrModule.SurvivesReboot => true`, com teste que prova que o HDR é revertido depois de um reinício (P2).
2. Mantida a decisão do ADR 0045: a resolução não muda.
3. Roteiro no PC: sessão com HDR, desligar segurando o botão de energia (simula a queda) e conferir o HDR e a
   resolução no login, antes e depois de abrir o app.
4. Antecipar o item 1 para uma correção (F-N) no C1 é decisão do João (ver `docs/ESTADO.md`).
