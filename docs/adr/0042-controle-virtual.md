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

## Adendo (2026-12-21, decisão do autor de 2026-12-15): ViGEmBus 1.22.0 é o contorno até existir caminho oficial gratuito

**O que mudou no Sunshine** (notas de versão e documentação oficiais, conferidas em 2026-12-21):
- Desde a v2026.516, o Sunshine não instala mais o ViGEmBus sozinho; desde a v2026.906, também não o traz no pacote.
- Desde a v2026.906, o caminho principal no Windows é o Virtual HID Driver, instalado à parte e com **licença paga**. O
  ViGEmBus ficou como alternativa limitada (Xbox 360 e DualShock 4). No automático, o Sunshine pode criar um controle
  Xbox Series no lugar do Xbox 360.
- A v2026.914 criou a opção `gamepad_driver` (todos, só Virtual HID ou só ViGEmBus). Sem valor, o Sunshine pede uma
  escolha à pessoa; com uma licença ativa, ele grava `all` sozinho.
- O repositório do ViGEmBus está arquivado; a última versão é a 1.22.0, de 2023-11-02.

**Decisão:**
- O **ViGEmBus 1.22.0** continua sendo o padrão. Ele funciona bem na prática; o risco é só de manutenção. A configuração
  passa a ser exata: `gamepad_driver = vigembus` **e** `gamepad = x360`.
- **CT1 (PV11, 0.2):** o app avisa em linguagem simples quando o Sunshine não está assim ou o ViGEmBus não está
  instalado; a mesma informação entra na autoverificação e no pacote de diagnóstico. Só detecta, não altera (P8).
- **CT2 (0.3, com E5 e E22):** o assistente baixa o instalador oficial, confere o SHA-256 fixado no projeto e grava as
  duas opções, com cópia de segurança e Desfazer. Havendo versão antiga, instala, confere e repete no máximo uma vez.
  Depois confere o serviço, o dispositivo e o controle na primeira transmissão. Remover o app **nunca** remove o
  ViGEmBus, porque outros programas podem usá-lo.
- **CT3 (0.3, com E5):** detectar ViGEmBus anterior à 1.22 e o atualizador com endereço antigo, e orientar a pessoa.
- **U1-CT (a cada marco):** conferir se o Sunshine ainda aceita o ViGEmBus.
- **Saída:** um caminho oficial e gratuito no Sunshine, ou o E14 pronto. **CT4**, só com o E14: comparar o que o overlay
  e três jogos veem com o ViGEmBus e com o Virtual HID.
- **Continuam fora:** o Virtual HID como padrão (pago) e qualquer controle virtual criado pelo próprio app.

CT1 a CT4 aqui são itens do ROADMAP, não os controles CT1 a CT3 da matriz de dispositivos.

**Em aberto:** trazer o E14 do 0.5 para o 0.3 (o João decide na revisão do 0.3); e se os perfis Xbox do Virtual HID
aparecem por XInput, que é o que o overlay lê (as fontes divergem; o CT4 mede).

**Risco:** o Sunshine pode retirar o ViGEmBus numa versão futura e deixar o overlay sem controle. O U1-CT existe para
perceber isso antes de aprovar uma versão nova do Sunshine.

## Riscos aceitos

ViGEmBus encerrado: sem correções futuras. Saída planejada: E14 (ADR 0031).

## Alternativas consideradas

- **DualShock 4 já no 0.1:** o overlay não lê DS4 por XInput.
- **Driver pago do Sunshine:** fechado e pago (ADR 0041).

## Consequências

O assistente (0.3) instala o ViGEmBus como obrigatório (ADR 0027) e configura `gamepad` e `gamepad_driver` pelos meios
oficiais, com backup.
