# Tela Controle: tempo, padrão e idiomas

- ID ou PR: PR E do ADR 0015
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [adr0015-pr-e-tela-controle-1](adr0015-pr-e-tela-controle-1.md).

1. [ ] **Dado** um combo, **quando** usar − e +, **então** o tempo muda de 0,5 em 0,5 s (0,5 a 10 s) e fica salvo.
2. [ ] **Dado** um combo alterado, **quando** **Voltar ao padrão**, **então** voltam os botões e o tempo de fábrica.
3. [ ] **Dado** "Gravar", **quando** clicar em Cancelar, **então** nada muda; sem controle, Gravar diz "Nenhum controle visto. Conecte um…".
4. [ ] **Dado** outro idioma em Geral, **quando** abrir a tela, **então** ela acompanha, nomes dos botões incluídos.
