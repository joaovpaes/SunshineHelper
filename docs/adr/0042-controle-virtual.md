# 0042. Controle virtual: ViGEmBus Xbox 360 como padrão; DualShock 4 só depois do E14 (E34); driver pago excluído; escolha única para o PC

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1 (S4) e 0.5 (E14, E34)
- Relacionados: 0015 (overlay lê XInput), 0031 (leitura HID), 0041 (exceção), pilar P5

## Contexto

O Sunshine cria um controle virtual no PC para cada controle do cliente. O overlay lê esse controle por XInput. O
ViGEmBus, que cria o controle, foi encerrado pelo autor.

## Decisão

- **Padrão:** ViGEmBus como **Xbox 360** (`gamepad = x360`, `gamepad_driver` com ViGEmBus). É o que o overlay lê.
  Exceção ao ADR 0041 (projeto encerrado).
- **O que o usuário perde:** Xbox Series e Elite 2 aparecem como 360; ficam sem vibração nos gatilhos; os botões
  traseiros do Elite 2 funcionam se mapeados no próprio controle; o botão Share fica para o S4.
- **S4 (0.1 · C1, só teste):** todos os botões, traseiros, Share, vibração e resposta com os controles do usuário; o
  resultado vai para a matriz.
- **E14 (0.5):** ler o controle sem depender do tipo (ADR 0031); é a saída do ViGEmBus.
- **E34 (0.5, depois do E14):** opção "Xbox 360 / DualShock 4" no assistente, com giroscópio e touchpad do cliente.
  **Escolha única para o PC**, porque trocar por perfil seria mexer no Sunshine a cada sessão (P5).
- **Fora:** o driver pago do Sunshine e programas de remapeamento para controle físico (DS4Windows e similares).

## Riscos aceitos

ViGEmBus encerrado: sem correções futuras. Saída planejada: E14 (ADR 0031).

## Alternativas consideradas

- **DualShock 4 já no 0.1:** o overlay não lê DS4 por XInput.
- **Driver pago do Sunshine:** fechado e pago (ADR 0041).

## Consequências

O assistente (0.3) instala o ViGEmBus como obrigatório (ADR 0027) e configura `gamepad` e `gamepad_driver` pelos meios
oficiais, com backup.
