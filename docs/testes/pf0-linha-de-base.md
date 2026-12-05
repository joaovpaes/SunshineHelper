# Linha de base de performance durante uma sessão

- ID ou PR: PF0
- Versão: v0.1.0-preview.20
- Situação: testado no PC

**Antes:** o app aberto, uma transmissão pelo Moonlight disponível e o jogo de referência JR1. Quem roda a medição é o
Claude (`tools/medir_processo.ps1 -Minutos 15 -Rotulo sessao`), no PC, só observando.

1. [x] **Dado** a medição ligada, **quando** transmitir e jogar o JR1 por 10 minutos com o overlay fechado, **então** a transmissão não muda em nada.
2. [x] **Dado** a mesma sessão, **quando** abrir e fechar o overlay 10 vezes, com cerca de 10 s entre elas, **então** ele abre como sempre.
3. [x] **Dado** o passo 2, **quando** encerrar a transmissão, **então** o PC volta ao normal, e o resultado é anotado em `docs/desempenho/linha-de-base.md`.
