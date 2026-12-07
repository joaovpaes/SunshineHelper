# Leitor do controle: limites e custo

- ID ou PR: PR B do ADR 0015
- Versão: —
- Situação: arquivado
- Destino: lógica do leitor coberta por teste; o controle físico vai ao uso do dia a dia

**Antes:** o mesmo de [adr0015-pr-b-controle-1](adr0015-pr-b-controle-1.md). No fim, desligue (`"enabled": false`) ou apague a seção `controller` se não quiser o combo.

1. [ ] **Dado** a transmissão, **quando** segurar Select + Y por 3 s e soltar, **então** não dispara.
2. [ ] **Dado** a transmissão encerrada, **quando** segurar o combo num controle ainda ligado ao PC, **então** nada no log.
3. [ ] **Dado** uma transmissão, **quando** olhar o Gerenciador de Tarefas, **então** o app usa menos de 1% de CPU.
4. [ ] **Dado** um controle virtual estilo PlayStation, **quando** transmitir, **então** **não** aparece a linha "connected" (limite conhecido, ADR 0015).
