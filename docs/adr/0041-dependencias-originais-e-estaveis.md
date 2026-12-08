# 0041. Dependências só originais e estáveis; host = Sunshine oficial; clientes Moonlight oficiais; critério de "fork que virou a linha principal"; exceções RTSS, ViGEmBus e monitor virtual

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação
- Relacionados: 0024 (RTSS), 0042 (ViGEmBus), 0053 (clientes), 0058 (monitor virtual), 0028 (Velopack), P5, P6

## Contexto

Há vários forks do Sunshine e drivers de terceiros que prometem recursos a mais. Misturar forks e pré-versões aumenta o
risco de segurança e mistura responsabilidades.

## Decisão

- **Regra:** toda dependência é o **projeto original**, em **versão estável**, **gratuita e de código aberto**. Nada de
  fork, nightly, beta ou pré-versão. Exceção só com ADR, risco e saída planejada.
- **Responsabilidades separadas** (o SunshineHelper só orquestra):

| Responsabilidade | Quem faz |
|---|---|
| Transmissão | Sunshine oficial |
| Cliente | Moonlight (oficiais: PC, Android, iOS e Apple TV, ChromeOS, Embedded; também testado: Moonlight Xbox, da comunidade, sem promessa de suporte; ADR 0053). O app não instala nem depende do cliente |
| Biblioteca e interface de console | Playnite (tema Solaris opcional) |
| Limite de FPS | RTSS (exceção: código fechado, ADR 0024) |
| Controle virtual Xbox 360 | ViGEmBus (exceção: encerrado, ADR 0042) |
| Monitor sem tela física | Driver de monitor virtual existente, exceção controlada (ADR 0058; escolhido no S9, 0.4) |
| Perfis, snapshot, overlay, congelamento, cortina, resgate, diagnóstico; monitor, resolução e HDR | SunshineHelper |

- **Por que o host é o Sunshine oficial:**
  - o **Apollo** é fork do Sunshine e está parado (última versão v0.4.8, set/2025), sem as correções de segurança do
    original;
  - o **Vibepollo** é fork do Apollo (GPL-3.0); mais maduro como host, mas substituiria o Sunshine e misturaria
    responsabilidades. Como **método** de implantação do monitor virtual ele é a referência (ADR 0058);
  - o **Sunshine** é o original, ativo, com versões frequentes e correções de segurança.
- **Critério de "fork que virou a linha principal"** (todos): (1) o projeto de origem está parado ou foi substituído;
  (2) é a linha recomendada pela documentação oficial do host; (3) tem versão estável assinada; (4) tem licença aberta.
  Aplicado ao Velopack, que passa. O monitor virtual **não** passa: é a exceção do ADR 0058.
- **Excluídos:** o Virtual HID Driver do Sunshine (pago e fechado); o Parsec VDD (driver fechado); Artemis, Apollo e
  Vibepollo (forks).
- **Nota (ADR 0053):** a regra vale para o que o app **instala no PC**; o cliente roda em outro aparelho.

## Alternativas consideradas

- **Adotar Apollo ou Vibepollo como host:** recursos a mais, mas fork parado ou substituição do host.
- **Aceitar pré-versões quando trazem correção:** instabilidade entra no teste da semana sem controle.

## Consequências

- `docs/regras/dependencias-e-plataforma.md` traz a regra e as exceções.
- Toda dependência nova ou exceção pede ADR com risco e saída.

## Adendo (2026-12-08, decisão do João): escopo da visão (complementa o ADR 0065)

Este adendo **não altera** a decisão acima (host = Sunshine oficial; clientes Moonlight oficiais). Ele registra o que está
dentro do escopo e como tratar o que está fora.

**Dentro:**
- Windows como PC host.
- Sunshine e Moonlight oficiais (clientes em qualquer sistema, como já é).
- Playnite como interface (as lojas continuam por trás dele).
- Monitor físico + RTSS como base.
- Monitor virtual como **escolha do usuário**, sem prioridade (ADR 0026, adendo de 2026-12-08). A condição C1 do ADR 0058
  (opcional e desligado de fábrica; só o usuário liga, pelo assistente) continua como está.

**Fora por capacidade, não por princípio:** Linux como PC host, outros launchers como interface e forks (Apollo,
Vibepollo) como servidor. Cada um é **revisável** se surgir colaborador disposto a ser dono da área (código, testes e
manutenção).

**Upstream-first:**
- Se o Sunshine passar a resolver algo que o SunshineHelper contorna, o recurso é desativado (pelo interruptor) e depois removido.
- Cada recurso que contorna uma limitação do Sunshine registra o **critério de desativação** (o que o Sunshine precisa passar a fazer).
- A cada versão do Sunshine, conferir as notas de versão no fechamento do ciclo.
