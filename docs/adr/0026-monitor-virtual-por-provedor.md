# 0026. Monitor virtual como complemento opcional por provedor (Nenhum e Driver; sem hardware)

- Status: planejada (reescrita no PR A6; o texto final sai do spike S9)
- Data: —
- Marco: 0.4 (S9, E8 a E11)
- Relacionados: 0058 (driver existente, exceção ao 0041), 0045 (recuperação, R2), 0050 (vários monitores)

## Contexto

Sem tela física ligada, o PC precisa de um monitor para transmitir. A versão anterior deste ADR previa um provedor de
**hardware** (adaptador HDMI, fase V0, item E33). O autor não tem o adaptador (decisão de 2026-12-04): a fase V0 e o
E33 saem do plano e nenhum texto pode pedir adaptador, plugue falso ou outro hardware. O monitor virtual é **recurso
adicional, não prioridade**: não bloqueia nenhum marco e é o primeiro a sair se a cota apertar.

## Decisão (direção; o S9 completa)

- **Provedores:** `IVirtualDisplayProvider` com só dois provedores, **Nenhum** (padrão) e **Driver** (o driver
  existente aprovado no S9, ADR 0058). Sem provedor de hardware.
- **Módulo:** `VirtualDisplayModule` no snapshot (P2), o primeiro a aplicar e o último a desfazer, antes do `HdrModule`
  e do `PrimaryDisplayModule`; ao restaurar, confere que o monitor real voltou. Reaproveita o snapshot de topologia do
  E38 (ADR 0050).
- **Monitor, resolução e HDR são do SunshineHelper:** o assistente desliga as opções `dd_*` do Sunshine.

| Fase | ID | O quê | Critério de aceite |
|---|---|---|---|
| V1 | E8 | Spike S9 (zero código): estudo do driver no método do Vibepollo; testar 4K, 120 Hz e HDR | `docs/monitor-virtual-s9.md` com as 11 respostas e a recomendação; este ADR com "driver principal e reserva" ou "sem monitor virtual" |
| V2 e V3 | E9 | `IVirtualDisplayProvider` (Nenhum e Driver) e `VirtualDisplayModule` no snapshot | Queda do app, do Sunshine ou do PC: o monitor real volta sozinho em 20 de 20 |
| V4 | E10 | "Restaurar monitores" na bandeja, no overlay e no resgate | Funciona pelo Moonlight e pelo resgate |
| V5 | E11 | Instalação opcional do driver aprovado, no método do Vibepollo | Só com aceite; consentimento do certificado, se houver; tudo desfeito ao desinstalar |

- **Sem driver aprovado no S9:** o 0.4 fecha sem monitor virtual e o recurso volta para "planejado".
- **Rede de segurança primeiro:** nenhuma fase com monitor virtual é liberada sem o E35 (R2) aprovado (ADR 0045).

## Alternativas consideradas

- **Adaptador HDMI (V0, E33):** retirado; o autor não tem o acessório e o produto não pode exigir hardware a mais (P14).
- **Driver próprio:** fora do escopo (ADR 0058).
- **Vibepollo como host:** substituiria o Sunshine (ADR 0041).

## Consequências

- Os itens E8 a E11 do ROADMAP seguem esta ordem; o texto final deste ADR (driver principal e reserva) vem do S9.
- Riscos D14 e D18 do plano ficam sem adaptador.

## Adendo (2026-12-08, decisão do João): escolha do usuário, sem prioridade

Substitui a linguagem de "recurso adicional", "primeiro a sair se a cota apertar" e "volta para planejado" acima (o texto
original fica como histórico). Vale também para o título, que passa a ser lido como **monitor virtual, escolha do usuário**.

- O monitor virtual é uma **escolha do usuário**, implantada **sem prioridade**, **depois** da experiência sólida com
  monitor físico ligado + RTSS (ADR 0065, objetivo 1). O **S9 não será antecipado**.
- Não é "plano B" nem recurso que sai por causa da cota: simplesmente vem depois. Sem driver aprovado no S9, o recurso
  continua **planejado**, sem prazo.
- **Cenário que o motiva:** o monitor físico ligado no mesmo cômodo atrapalha quem joga deitado vendo o celular. Também
  atende quem tem monitor OLED (evitar desgaste e brilho) e quem tem monitor de 60 Hz.
- O ADR 0058 (condições C1 a C8) não muda.
