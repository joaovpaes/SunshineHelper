# Pacote de diagnóstico v2: aceite nos três cenários

- ID ou PR: T9d
- Versão: v0.1.0-preview.21
- Situação: a automatizar
- Destino: TA4b

**Antes:** pacote de prévia instalado. Depois de cada transmissão, gere o pacote na tela **Log** com "Última sessão".

1. [ ] **Dado** uma transmissão com um jogo comum (JR1 a JR4), com o overlay aberto uma vez, **quando** gerar o pacote, **então** a seção "1 · Summary" lista `app`, `sunshine` e `playnite`, e a "3 · Timeline" mostra a sessão e o overlay.
2. [ ] **Dado** uma transmissão com o jogo aberto como administrador, **quando** pausar pelo overlay e gerar o pacote, **então** o resultado da pausa (ou o erro) aparece na linha do tempo.
3. [ ] **Dado** uma transmissão só com o Playnite, sem abrir jogo, **quando** gerar o pacote, **então** ele sai completo e a seção "6 · Collection warnings" não acusa fonte instalada como ausente.
4. [ ] **Dado** qualquer um dos três arquivos, **quando** procurar (Ctrl+F) seu nome de usuário, o nome do PC e o começo do endereço de rede (por exemplo `192.168`), **então** nada é encontrado e o arquivo tem menos de 200 KB.
