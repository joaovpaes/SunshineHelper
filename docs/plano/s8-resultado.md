# S8 · topologia de monitores, parte com um monitor (2026-12-12)

Spike descartável, só leitura, no PC do autor (um monitor físico, Sunshine 2026.914). Script:
`tools/spike_s8_id_monitor.ps1`. **Decisão do João (2026-12-12):** o S8 roda agora só no que dá para provar com um
monitor; os testes com vários monitores (desligar monitor, trocar o principal, volta sozinha após reinício e corte de
energia em 20 de 20) ficam para o **S8b**, quando o monitor virtual existir (0.4), e o E38 vai junto (adendo no ADR 0050).

## ID estável do monitor (`output_name` do Sunshine)
- **O que o Sunshine aceita:** no Windows, `output_name` recebe o `device_id` que ele lista no log ao iniciar, no
  formato `{xxxxxxxx-xxxx-5xxx-yxxx-xxxxxxxxxxxx}` (documentação de configuração do Sunshine, seção `output_name`).
  Vazio = monitor principal. O `\\.\DISPLAYn` (`display_name`) aparece ao lado, mas não é o que a opção pede.
- **O app consegue calcular o mesmo ID sozinho**, sem ler o log do Sunshine. Regra (libdisplaydevice,
  `src/windows/win_api_layer.cpp`, `getDeviceId`): UUID versão 5 (SHA-1) com espaço de nomes nulo sobre
  **EDID + ID de instância do monitor em UTF-16LE sem o contador** (o trecho entre o 2º e o 3º `&`), **com o NUL
  final**. Sem EDID, o Sunshine usa o caminho do monitor (caso raro; o app deve tratar como "monitor sem ID estável").
- **Prova:** o script recalculou exatamente o ID do log (`igual ao Sunshine=True`); sem o NUL final o valor não bate.
- **Estabilidade:** o mesmo ID nos 6 logs guardados pelo Sunshine (11 e 12/12, várias partidas), enquanto o
  `\\.\DISPLAYn` é só a numeração do momento.
- **Limite:** o mesmo monitor físico tem um registro antigo do Windows (outra conexão) com **outro** ID. O ID muda se
  o cabo for para outra porta ou placa. O E38 deve tratar "ID salvo não encontrado" como "conjunto de monitores mudou":
  perguntar de novo (ADR 0050) e nunca mirar outro monitor por conta própria.

## Leitura da topologia
- `QueryDisplayConfig` já é usado no app (`HdrModule`, `WindowsSystemFactsReader`) e o Sunshine expõe, para cada
  monitor, os mesmos campos que o snapshot do ADR 0050 pede: principal, posição, resolução, taxa, escala e HDR. Nada
  disso exige permissão de administrador.
- O ID de instância usado no ID estável vem do caminho do monitor (`DisplayConfigGetDeviceInfo`, nome do alvo), então o
  app liga cada caminho do `QueryDisplayConfig` ao ID do Sunshine sem consulta periódica (P13).

## Fica para o S8b (com o monitor virtual, 0.4)
- Desligar um monitor e trocar o principal com `SetDisplayConfig` **sem** `SDC_SAVE_TO_DATABASE`.
- Volta sozinha depois de reiniciar e de corte de energia, em 20 de 20.
- O ID do monitor virtual: confere se ele tem EDID (senão, o Sunshine usa o caminho, que é menos estável).
- Risco: se o S9 não aprovar nenhum driver, o S8b precisa de uma segunda tela física (decisão do João nessa hora).
