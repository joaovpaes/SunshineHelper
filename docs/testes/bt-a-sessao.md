# BT-A · Sessão (cerca de 15 min por aparelho)

- ID ou PR: BT-A (ADR 0053)
- Versão: —
- Situação: pendente

**Antes:** um aparelho (AP1 a AP6) e um jogo (JR1 a JR4). Na construção do ciclo: **só o AP2** (celular). No teste prático, depois que a cota acaba (adendo do ADR 0053): AP1 e o aparelho rotativo: C1 AP3 · C3 AP4 · C4 AP2 em DeX · C5 AP5 (com diagnóstico) · C6 todos. No AP1: JR1 a JR4; no aparelho rotativo: C1 JR1 · C3 JR3 · C4 JR4 · C5 JR1.

| # | Passo | Linha de log ou resultado esperado |
|---|---|---|
| 1 | Conectar com o aparelho e conferir o perfil aplicado (resolução, HDR, limite de FPS) | `session-start` e `applied`; o perfil do aparelho aparece |
| 2 | Iniciar o jogo da bateria (JR1 a JR4, tabela acima) e anotar o que aparece entre o Playnite e o jogo | cortina (quando existir) ou o desktop; foco no jogo |
| 3 | Abrir o overlay com o combo e fechar de novo; anotar **qual controle** (CT1 a CT3) e responder: **o jogo pausou?** **o Playnite reagiu aos comandos?** | `overlay opened` e `overlay closed`; jogo congelado enquanto aberto; Playnite sem reagir |
| 4 | Fechar o jogo pelo overlay e voltar ao Playnite; **a música do Playnite voltou?** | `game closed`; Playnite à frente; música de volta |
| 5 | **Encerrar** a transmissão pelo aparelho (sair do app no Moonlight) | `CancelRequested` e `session-end`; resolução, HDR e FPS do PC de volta ao que eram |
| 6 | Em outra rodada, derrubar o Wi-Fi do aparelho no meio, reconectar e então encerrar pelo aparelho | Na queda: `ClientDisconnected` sem `session-end`, o Sunshine avisa que a transmissão pausou e o PC **mantém** o perfil (ADR 0004), salvo se o perfil tiver "Restaurar a tela ao desconectar". Na volta: o jogo continua; no encerramento, tudo de volta |

**Portão da candidata (`0.1.0-rc.1`):** AP1, AP2, AP3 e AP4 passam nos roteiros BT-A e BT-B **sem problema `bloqueante`**. AP5 e AP6 **rodam a bateria e têm os resultados registrados**; só bloqueiam se a comparação "com e sem o app" mostrar que o app piora o resultado. Candidata (C6): AP1 × JR1 a JR4; AP2, AP3 e AP4 × JR1 e JR2; AP5 e AP6 × JR1.
