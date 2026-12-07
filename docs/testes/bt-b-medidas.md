# BT-B · Medidas e comparação (cerca de 10 min por aparelho)

- ID ou PR: BT-B (ADR 0053)
- Versão: —
- Situação: dia a dia
- Destino: latência e fluidez (uso-do-dia-a-dia.md)

**Antes:** **sempre JR1**, em todos os aparelhos. Estatísticas do Moonlight: no PC, `Ctrl+Alt+Shift+S`; no Android (celular, tablet, TV, Fire TV), a opção de estatísticas de desempenho nas configurações; no Xbox, o Menu rápido, aberto **segurando View ou Menu**. Os nomes mudam por versão: confirme na primeira bateria e anote na matriz.

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Ligar as estatísticas do Moonlight e jogar 2 minutos; anotar fps recebidos e mostrados, taxa de transmissão, **tempo de decodificação**, **latência de processamento do host** e **% de frames perdidos pela rede** | Números anotados em `docs/matriz-dispositivos.md` |
| 2 | Dar uma nota de 1 a 5 para a **resposta dos comandos** e para a **fluidez da imagem** | Duas notas |
| 3 | Repetir os passos 1 e 2 **sem o SunshineHelper** (Prep Command desligado) no **mesmo jogo e no mesmo lugar**, com a **mesma resolução, HDR e limite de FPS** que o perfil aplica, ajustados à mão antes (PF7) | Duas medidas lado a lado, justas |
| 4 | Comparar: igual com e sem o app = **limite do aparelho, cliente, rede ou jogo**; pior com o app = **problema do app** (gravidade pelo ADR 0040) | Linha de conclusão na matriz |

## Rodada sem o app (passo 3, PF7)

Valores do perfil do celular em 05/12/2026: PC em 3840x2160, HDR ligado, limite de 120 FPS; Moonlight em 2560x1440.
Não se mexe no aplicativo "Playnite" do Sunshine: cria-se um segundo, sem comando de preparação.

1. Na página do Sunshine (`https://localhost:47990`), aba **Applications**, **Add New**: nome `Sem Helper`, comando igual
   ao do aplicativo `Playnite`, sem comando de preparação; salvar.
2. No ícone do SunshineHelper na bandeja, **Sair**.
3. No Windows (Configurações › Sistema › Tela): 3840x2160 e HDR ligado. No RTSS, perfil **Global**: limite de 120 FPS.
4. No celular, abrir `Sem Helper`, abrir o JR1 e jogar 2 minutos no mesmo lugar; anotar as mesmas estatísticas e as duas
   notas; encerrar o aplicativo pelo celular.
5. Desfazer: voltar a resolução, o HDR e o limite do RTSS ao que eram (anote o valor antes de mudar); abrir o SunshineHelper de novo; apagar o
   aplicativo `Sem Helper` no Sunshine.
