# BT-A · Sessão (cerca de 15 min por aparelho)

- ID ou PR: BT-A (ADR 0053)
- Versão: —
- Situação: dia a dia
- Destino: latência e fluidez (uso-do-dia-a-dia.md)

**Antes:** **só o AP4** (tablet Redmi) e um jogo (JR1 a JR4; adendo 2 do ADR 0053). Jogo por ciclo: C1 JR1 · C3 JR3 · C4 JR4 · C5 JR1 · candidata JR1 a JR4. Os outros aparelhos são uso do dia a dia: o que o autor notar vai na matriz.

| # | Passo | Linha de log ou resultado esperado |
|---|---|---|
| 1 | Conectar com o aparelho e conferir o perfil aplicado (resolução, HDR, limite de FPS) | `session-start` e `applied`; o perfil do aparelho aparece |
| 2 | Iniciar o jogo da bateria (JR1 a JR4, tabela acima) e anotar o que aparece entre o Playnite e o jogo | cortina (quando existir) ou o desktop; foco no jogo |
| 3 | Abrir o overlay com o combo e fechar de novo; anotar **qual controle** (CT1 a CT3) e responder: **o jogo pausou?** **o Playnite reagiu aos comandos?** | `overlay opened` e `overlay closed`; jogo congelado enquanto aberto; Playnite sem reagir |
| 4 | Fechar o jogo pelo overlay e voltar ao Playnite; **a música do Playnite voltou?** | `game closed`; Playnite à frente; música de volta |
| 5 | **Encerrar** a transmissão pelo aparelho (sair do app no Moonlight). Em outra rodada, derrubar o Wi-Fi do aparelho no meio, reconectar e então encerrar | Ao encerrar: `CancelRequested` e `session-end`; resolução, HDR e FPS de volta. Na queda: `ClientDisconnected` sem `session-end`, o Sunshine avisa que a transmissão pausou e o PC **mantém** o perfil (ADR 0004), salvo se o perfil tiver "Restaurar a tela ao desconectar"; na volta o jogo continua |

**Portão da candidata (`0.1.0-rc.1`):** o AP4 passa nos roteiros BT-A e BT-B **sem problema `bloqueante`**, com JR1 a JR4. Os outros aparelhos não são portão (adendo 2 do ADR 0053); problema visto neles no dia a dia entra pela regra do ADR 0046.
