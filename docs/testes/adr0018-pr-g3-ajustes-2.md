# Perfis e Ajustes: falhas e restauração

- ID ou PR: PR G3 do ADR 0018
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0018-pr-g3-perfis-1](adr0018-pr-g3-perfis-1.md).

1. [ ] **Dado** um valor que falha (resolução recusada ou sem permissão do RTSS), **quando** aplicar, **então** "Aplicado, com avisos…", o valor que falhou volta e a transmissão continua com o resto.
2. [ ] **Dado** duas trocas ou ajustes, **quando** encerrar a transmissão, **então** resolução, HDR e FPS voltam **ao que eram antes de conectar**.
3. [ ] **Dado** trocas feitas, **quando** usar "Restaurar agora", **então** o mesmo.
4. [ ] **Dado** uma troca em andamento, **quando** encerrar o app pelo Gerenciador de Tarefas antes do "Pronto" e reabrir, **então** ele restaura o ambiente de antes da transmissão.
5. [ ] **Dado** um perfil trocado, **quando** olhar o Painel, **então** mostra o perfil que está valendo agora.
