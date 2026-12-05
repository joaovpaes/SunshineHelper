# BT-B · Medidas e comparação (cerca de 10 min por aparelho)

- ID ou PR: BT-B (ADR 0053)
- Versão: —
- Situação: pendente

**Antes:** **sempre JR1**, em todos os aparelhos. Estatísticas do Moonlight: no PC, `Ctrl+Alt+Shift+S`; no Android (celular, tablet, TV, Fire TV), a opção de estatísticas de desempenho nas configurações; no Xbox, o Menu rápido, aberto **segurando View ou Menu**. Os nomes mudam por versão: confirme na primeira bateria e anote na matriz.

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Ligar as estatísticas do Moonlight e jogar 2 minutos; anotar fps recebidos e mostrados, taxa de transmissão, **tempo de decodificação**, **latência de processamento do host** e **% de frames perdidos pela rede** | Números anotados em `docs/matriz-dispositivos.md` |
| 2 | Dar uma nota de 1 a 5 para a **resposta dos comandos** e para a **fluidez da imagem** | Duas notas |
| 3 | Repetir os passos 1 e 2 **sem o SunshineHelper** (Prep Command desligado) no **mesmo jogo e no mesmo lugar**, com a **mesma resolução, HDR e limite de FPS** que o perfil aplica, ajustados à mão antes (PF7) | Duas medidas lado a lado, justas |
| 4 | Comparar: igual com e sem o app = **limite do aparelho, cliente, rede ou jogo**; pior com o app = **problema do app** (gravidade pelo ADR 0040) | Linha de conclusão na matriz |

A `docs/matriz-dispositivos.md` é criada no PR A5.
