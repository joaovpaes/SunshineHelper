# Testes automatizados primeiro (decisão do João, 2026-12-07; pilar P10)

Abra este arquivo antes de planejar qualquer código novo que exija teste.

## Regra
- **Todo caso de uso tem teste automatizado** (unidade, integração ou, quando preciso, passo da CI no Windows).
  Para o João só vai o que **realmente não dá para prever nem automatizar** (aparelho de verdade, tela, HDR, som,
  controle, sensação de latência).
- **Código novo que exija teste traz, no mesmo PR, um estudo curto de automação** (seção "Automação" do PR, 3 a 6 linhas):
  1. o que precisa ser provado;
  2. como automatizar (tomada/falso, `FakeTimeProvider`, passo da CI no runner Windows, teste de arquitetura);
  3. o que **não** dá para automatizar e por quê (vira roteiro em `docs/testes/<id>.md` para o AP4);
  4. o que foi automatizado agora e o que fica como dívida (com ID no ROADMAP).
- Roteiro manual sem esse estudo não vale: o PR volta. Roteiro que o estudo mostrar ser automatizável vira teste, e o
  roteiro encolhe.
- Ao mexer em área que hoje só tem roteiro manual, o primeiro passo é ver se dá para cobri-la por teste (skill
  `sh-roteiro-teste` descreve o que sobra para o PC).

## Como aplicar
- O estudo entra na auto-revisão do PR (skill `sh-padroes-codigo`) e na lista "O que o usuário precisa fazer": se a
  lista tiver item que o estudo diria ser automatizável, está errado.
- Comportamento do Windows que só roda no PC continua exigindo prova no PC (P10), mas com o mínimo de passos para o João.
