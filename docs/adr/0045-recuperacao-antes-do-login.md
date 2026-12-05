# 0045. Recuperação após desligamento e queda de energia, antes do login (R1 a R3)

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1 (C1 R1a, C3 R1) e 0.4 (S7, E35)
- Relacionados: 0011 (sessão presa), 0026 e 0058 (monitor virtual), 0044 (`boot-recovery.json`), pilares P2 e P4

## Contexto

Caso real: depois de uma queda de energia, o PC voltou com a resolução da transmissão. Com monitor virtual ativo e o
monitor real desligado, o Windows pode pedir o login num monitor que não existe. Como o Windows quase sempre exige
login, a recuperação não pode depender do app.

## Decisão

| Camada | Como | Quando |
|---|---|---|
| R1 | A **resolução já é temporária** (conferido no código). O R1 devolve o que o Windows mantém, provavelmente o **HDR** (`DisplayConfigSetDeviceInfo`), e o que mais o estudo R1a encontrar, já no início do Windows ou no login | 0.1 · C1 (R1a) e C3 (R1) |
| R2 | Tarefa agendada do sistema, no boot e **antes do login**, instalada pelo setup elevado: se houver sessão pendente de outro boot, desliga o dispositivo de monitor virtual e devolve a saída física; registra no log | 0.4 · S7 e E35 (porta do marco) |
| R3 | Depois do login, o app reverte o resto pelo snapshot (já existe) | Reforçado no 0.1 |

- A tarefa do R2 é fixa e estreita (P4): só lê `%ProgramData%\SunshineHelper\boot-recovery.json` e só desfaz o monitor
  virtual.
- Nenhuma fase com monitor virtual é liberada sem o R2 aprovado (ADR 0058, C7).

## Alternativas consideradas

- **Só o R3:** não cobre o login num monitor que não existe.
- **Gravar mudanças de tela no banco do Windows:** tornaria a mudança permanente (contraria P2).

## Consequências

Itens R1a, R1 e E35 no ROADMAP; o pilar P2 cita "recuperação até antes do login".
