# S-ADB · resultado do spike do tablet (2026-12-08)

Pergunta: o PC consegue dirigir o tablet de teste (AP4, Redmi Pad, Android 14, HyperOS) pelo cabo USB para que uma
sessão local do Claude rode sozinha o teste de ponta a ponta? **Resposta: sim.** Ferramenta: `tools/tablet_adb.ps1`.

## O que foi provado no aparelho
| Passo | Resultado | Como |
|---|---|---|
| Conectar | ok | `adb` (Android platform-tools, `winget install Google.PlatformTools`), depuração USB ligada uma vez |
| Desbloquear com senha | ok | acorda, arrasta, digita a senha do Gerenciador de Credenciais (`SunshineHelper/AP4`), Enter; nunca em log (P11) |
| Abrir a transmissão | ok | `am start` no `ShortcutTrampoline` do Moonlight com o `uniqueid` do Sunshine (lido na hora, nunca impresso) e o nome do app (`Playnite`) |
| Print | ok | `screencap`; o Claude lê a imagem. O primeiro segundo da transmissão sai preto |
| Botão do controle | ok | toque no botão da tela do Moonlight vira botão do controle no PC (XInput viu A = `0x1000`) |
| **Combo de dois botões** | ok | controle USB virtual criado no tablet com a ferramenta `hid` do Android (`/dev/uhid`, sem root): XInput viu L3+R3 (`0x00C0`) e View+Y (`0x8020`) juntos |
| Encerrar | parcial | fechar o Moonlight **desconecta** (Sunshine: "CLIENT DISCONNECTED"); o app continua aberto no PC, como uma retomada (serve ao F-8). Encerrar de vez ainda falta |
| Bloquear de novo | ok | `KEYCODE_SLEEP` |

## O que não serve (e por quê)
- `input gamepad keyevent`: o Moonlight não trata tecla sem aparelho como controle (no máximo vira tecla de teclado).
- Toque com dois dedos por `sendevent`: o SELinux bloqueia escrever em `/dev/input` mesmo com o grupo `input`.
- Toque simples na transmissão não move o cursor: o Moonlight do AP4 está em "Usar a tela como um trackpad".

## Achados
- O **primeiro** botão de uma sessão se perde enquanto o controle virtual nasce no PC; o `press` espera 3 s e
  manda um estado neutro antes.
- A chave da Xiaomi "Depuração USB (Config. de segurança)" **não** foi necessária.
- A autorização do adb expira após 7 dias sem uso (opção "Desativar o tempo limite da autorização adb" desligada).
- Se o Sunshine estiver fechado, o Moonlight fica parado em "Conectando ao PC…": o `run` precisa de limite de tempo.
- A `preview.24` instalada não lê o `settings.json` no formato 2 (migrado por versão de desenvolvimento em 06/12):
  sobe com 0 perfil e recusa a sessão. Os perfis estão no arquivo e há `backups\settings-v1-antes-da-migracao.json`;
  a `preview.25` resolve. O teste de ponta a ponta com o app precisa de versão da `main`.

## Próximo (proposta para o E47, não feito aqui)
1. Comando "encerrar de vez" (lista de apps do Moonlight › Encerrar, achado pelo `uiautomator`, que já funciona).
2. Limite de tempo e conferência pelo `app.log` (`session-start`) no `run`.
3. Roteiros com destino S-ADB (ex.: `f8-retomada-fechar-jogo.md`) viram passos do script, com a versão da `main`.

## S-ADB2 · correção da ferramenta (2026-12-08)
Achados do João no primeiro teste com ela, todos corrigidos em `tools/tablet_adb.ps1`:
- **Encerrar de vez:** `stop` agora faz o caminho de uma pessoa (Moonlight › o PC › segurar o app que roda ›
  **Sair do Jogo** › **SIM**): o Sunshine encerra, o porteiro fecha o Playnite e o app volta o PC. O antigo (só fechar o
  Moonlight, a sessão fica para retomar, F-8) virou `disconnect`.
- **`cleanup`** no fim de todo teste (e no `finally` do `run`): desbloqueia se preciso, encerra, fecha o Moonlight e
  bloqueia; nunca para com erro, só avisa.
- **Controle recusado:** com "Mostrar controles na tela" **desligado** no Moonlight, o Sunshine cria o controle virtual
  e o desliga no mesmo instante (`Connecting`/`Disconnecting from ViGEmBus`). Ligado, o Moonlight mantém o controle 0
  vivo. Precondição do `press`; o S-ADB funcionou porque estava ligado.
- **`press` confere no PC:** lê o XInput enquanto aperta e repete até 3 vezes (o primeiro controle da sessão só cria o
  controle no PC e perde o botão); sem chegar, diz se foi recusa (dica acima) ou se a transmissão não está aberta.
  O log do Sunshine é gravado com atraso e não serve para isso.
- **Só manda comandos com o controle reconhecido** (pedido do João: o controle demora a ser reconhecido depois que a
  transmissão começa): o `stream` só termina com a tela da transmissão aberta no tablet (`com.limelight/.Game`) **e**
  um controle novo no PC (XInput). O Moonlight só anuncia o controle depois de algum movimento: o script dá um toque
  mínimo no analógico direito (11%, dentro da zona morta de 24%; nada se mexe), nunca um botão. No AP4: reconhecido
  11 s depois da tela; `press` e `tap` esperam o mesmo antes de agir. Botões chegaram na 1ª tentativa.
- Mensagens ao João durante o teste saem também como notificação do Windows (o Playnite fica em tela cheia).

## S-ADB3 · o teste imita o uso real (2026-12-08)
Pedido do João depois do Q4: o teste no AP4 tem de fazer o que ele faz, não atalhos no PC. Feito em
`tools/tablet_adb.ps1` e provado no AP4 com o JR4:
| Uso real | Comando | Resultado |
|---|---|---|
| Abrir: Moonlight › o PC › o app | `stream` | ok; a capa do app não tem texto: o script acha a capa pela ordem alfabética do `apps.json` (a do Moonlight). Não usa mais o atalho nem o `uniqueid` |
| Controle ligado a sessão toda | (automático) | ok; `hid -` lê comandos de um `tail -f` no tablet; um processo `adb` oculto no PC o mantém; `stop` e `cleanup` desligam |
| Abrir o jogo navegando no Playnite | `press -Buttons right` / `a` | ok; direcional novo (`up`, `down`, `left`, `right`) conferido no XInput; sem `playnite://` |
| Pausar: Voltar do tablet | `pause` | ok; lista do Moonlight; jogo e Playnite seguem abertos |
| Retomar pela lista | `resume` | ok; tocar no app que roda abre um menu: **Retornar ao Jogo** |
| Encerrar: Voltar › segurar › Sair do Jogo › Sim | `stop` | ok, sem `force-stop`; sai do Moonlight pelo Voltar |
| Print do PC | `pcshot` | ok, todos os monitores; mostra o Playnite e o jogo (o print do tablet sai preto na transmissão) |

Achados:
- Na pausa o Sunshine **mantém** o controle do PC (a sessão continua). O sinal de "controle pronto" agora é o PC ver o
  toque mínimo no analógico direito, não um controle novo.
- **Defeito D-SAIR-JOGO-ABERTO:** "Sair do Jogo" encerra a transmissão e fecha o Playnite, mas o jogo da Steam fica
  aberto (o Sunshine só encerra os processos do app; o jogo nasce fora deles). O João fechou o jogo à mão. Mesmo
  resultado do Q4. Decisão do João: se e quando corrigir.

## S-ADB4 · log do Moonlight do tablet (2026-12-08)
Comando `logcat` no `tools/tablet_adb.ps1` (decisão do João, ideia I11). Provado no AP4 (Android 14):
- Pega só o log do Moonlight: filtro pelo usuário Android do app (`--uid`, todos os processos dele), desde o início do
  último `stream` (o `stream` guarda a hora do tablet em `%TEMP%\sunshinehelper-tablet\session-start.txt`). Sem marca,
  o buffer inteiro do Moonlight.
- Corta o ruído da tag `gralloc4` (buffers do vídeo): no AP4, de 14.484 para 3.316 linhas.
- Oculta IPv4, IPv6, MAC, `uniqueid`, `rikey`, e-mail, Steam ID, o nome do PC (e o `sunshine_name`) e o usuário do
  Windows: as regras do `LogRedactor` copiadas no script (o PowerShell do Windows não carrega a biblioteca .NET 10 do
  app), mais o IPv6. Mudou o `LogRedactor`? Mude o script junto. O log cru nunca vai ao disco.
- No AP4: 210 endereços e 220 nomes do PC ocultos; nenhum IP, MAC, `uniqueid`, `rikey` ou nome restante.
- A CI confere as regras com dados falsos (`tests/fixtures/tablet`, passo "Tablet log redaction" no job `rapido`).
- Uso: depois do `cleanup` (o "Sair do Jogo" fica no log), `tablet_adb.ps1 logcat`; o `run` já grava no fim.

## E47 · teste automático da transmissão (2026-12-12)
`tools\tablet_adb.ps1 run` abre a transmissão, encerra e responde **PASS**, **FAIL** ou **SKIP** por etapa (saída 1 se
alguma falhar): tela da transmissão com o controle visto pelo PC; o app respondeu `session-start` no `app.log`; a
transmissão continuou por `-WaitSeconds`; o app respondeu `session-end` (se o começo mudou o PC, o fim tem de ser
`reverted`); log do Moonlight guardado. O `cleanup` roda mesmo com falha.
- Provado no AP4 com a `v0.1.0` instalada: 5 de 5.
- `pclog -Since` faz só a parte do PC; a CI confere com um `app.log` falso (`tests/fixtures/tablet/app-log.txt`).
- O Sunshine pode encerrar a sessão duas vezes: o `nothing-to-do` depois do `reverted` não conta.
- `-Serial` (e o `-CredentialTarget` do aparelho) escolhe quando há mais de um. **Celular não foi provado**: os testes
  são só no AP4 (ADR 0053, adendo 2).
- Requisito só deste teste, opcional: adb e depuração USB (P14). Nada no app.
