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
