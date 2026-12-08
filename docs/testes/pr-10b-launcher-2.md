# Launcher: transmissão e calibração do atraso

- ID ou PR: PR 10b
- Versão: —
- Situação: melhoria contínua
- Destino: fora do 0.1 (E48c): ganha teste quando a área for mexida

**Antes:** o mesmo de [pr-10b-launcher-1](pr-10b-launcher-1.md), com o launcher fechado.

1. [ ] **Dado** o launcher fechado, **quando** iniciar pelo Moonlight e encerrar (/cancel), **então** ele fecha sozinho. Anote se foi educado ou à força.
2. [ ] **Dado** "reverter ao desconectar", **quando** desconectar sem encerrar, **então** a tela volta, o launcher continua e, ao retomar, o app dele está lá.
3. [ ] **Dado** os atrasos 0, 3000 e 5000 ms, **quando** repetir 3 vezes cada, **então** preencha a tabela abaixo (o padrão do atraso só muda com esses números).

| Atraso | Abriu certo? | Fechou no fim? | Observação |
|-------:|:------------:|:--------------:|------------|
| 0      |              |                |            |
| 3000   |              |                |            |
| 5000   |              |                |            |
