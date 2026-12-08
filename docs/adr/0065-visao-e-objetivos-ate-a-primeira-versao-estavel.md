# 0065. Visão e objetivos até a primeira versão estável

- Status: aceita
- Data: 2026-12-08
- Relacionados: 0041 (host oficial; adendo de escopo de 2026-12-08), 0026 e 0058 (monitor virtual), 0027 (assistente), 0024 (RTSS), 0043 (performance), 0045 (recuperação), 0047 (assinatura), 0052 (ajuste por jogo); E48, S-ADB

## Contexto

O projeto nasceu como "perfis de tela por aparelho". Com o overlay, o fechar jogo e o Playnite, ele virou algo maior. Faltava
registrar, em um lugar só, **para quem ele é, o que priorizar e como o escopo muda com o tempo**. Decisões do João em
2026-12-08. O ADR 0041 já define o host oficial e as responsabilidades separadas; este ADR o **complementa**.

## Decisão

### Visão

O SunshineHelper é uma **camada de console para quem quer continuar no Sunshine e no Moonlight oficiais, no Windows**.
Ele **complementa** o Sunshine; não o substitui.

### Objetivo 1 (prioridade): configuração fácil e estável, com transmissão consistente

- **Critérios:**
  - PC sem configuração pronto em **menos de 15 minutos**, sem editar arquivos (ADR 0027);
  - monitor real volta sozinho em **20 de 20 quedas** (ADR 0026, ADR 0045);
  - monitor físico ligado, com o RTSS como limitador e **sem mudar a frequência**, com frame pacing regular em **60, 90 e
    120 fps** (ADR 0024).

### Objetivo 2 (diferencial): controlar o PC inteiro pelo controle

- Fechar jogo (inclusive de administrador), pausar e restaurar.
- **Critério:** os três problemas atuais do overlay resolvidos: jogo que não pausa, Playnite recebendo comandos com o
  overlay aberto, música que volta ao trocar o HDR.
- Resolução, HDR e limite de FPS **não** são o diferencial: os forks do Sunshine já têm.

### Objetivo 3: chegar aos usuários

- Versão pública, README reposicionado, 2 ou 3 testadores de fora.
- **Critério:** relatos de teste de pessoas reais.

### Objetivo 4: confiança e colaboração

- Caminho de assinatura de código, SBOM e atestado de procedência, entrada para colaboradores.
- **Critério:** SmartScreen sem aviso e o primeiro colaborador externo.

### Premissa ainda não validada

A **demanda por controlar o PC pelo controle** não foi validada. Ela será validada com os testadores
(`docs/validacao/hipotese-e-criterios.md`).

## Como as decisões de produto evoluem

O escopo evolui **com evidência de uso, não por impulso**.

- **Evidência é:** relato de teste ou de uso (issue ou discussão); resultado de testador; mudança de dependência externa
  (Sunshine, Playnite, Windows); ou colaborador que se ofereça para ser dono de uma área.
- **Registro:** adendo datado ao ADR, com o relato que motivou a mudança.
- **Caminho:** S-ADB → E48 → versão pública com README reposicionado → 2 ou 3 testadores de fora → revisão do escopo com
  os relatos. A revisão acontece **por evento, não por data**.
- Implementação dentro do escopo, correção de bugs, testes e documentação técnica seguem normalmente.

## Alternativas consideradas

- **Competir com os forks (Apollo, Vibepollo) em tela, resolução e HDR:** eles já têm; não é onde o projeto agrega.
- **Seguir sem registrar a direção:** cada decisão nova reabriria a pergunta "isto cabe?".

## Consequências

- Adendo ao ADR 0041 (escopo e upstream-first), aos ADRs 0024, 0026 e 0027; tabela "Objetivos (ADR 0065)" no ROADMAP.
- README (EN e PT) e CONTRIBUTING passam a trazer o escopo; `docs/validacao/` guarda a hipótese, o roteiro e os modelos de issue.
