# Pacote de diagnóstico v2: aceite nos três cenários

- ID ou PR: T9d
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: TA4b: `scripts/ci-smoke-published.ps1` (seção 4) e `DiagnosticPackageScenarioTests` (os três cenários com os dados falsos, o erro no Resumo e o limite de 200 KB)

**Antes:** pacote de prévia instalado. Depois de cada transmissão, gere o pacote na tela **Log** com "Última sessão".

1. [x] **Dado** uma transmissão com um jogo comum (JR1 a JR4), com o overlay aberto uma vez, **quando** gerar o pacote, **então** a seção "1 · Summary" lista `app`, `sunshine` e `playnite`, e a "3 · Timeline" mostra a sessão e o overlay. _Automatizado (TA4b): Resumo com app, sunshine e playnite; linha do tempo._
2. [ ] **Dado** uma transmissão com o jogo aberto como administrador, **quando** pausar pelo overlay e gerar o pacote, **então** o resultado da pausa (ou o erro) aparece na linha do tempo.
3. [x] **Dado** uma transmissão só com o Playnite, sem abrir jogo, **quando** gerar o pacote, **então** ele sai completo e a seção "6 · Collection warnings" não acusa fonte instalada como ausente. _Automatizado (TA4b): só Playnite: pacote completo, sem fonte instalada acusada como ausente._
4. [x] **Dado** qualquer um dos três arquivos, **quando** procurar (Ctrl+F) seu nome de usuário, o nome do PC e o começo do endereço de rede (por exemplo `192.168`), **então** nada é encontrado e o arquivo tem menos de 200 KB. _Automatizado (TA4b): usuário, PC, IP e e-mail não aparecem; menos de 200 KB._
