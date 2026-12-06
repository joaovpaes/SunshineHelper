# 0062. Porteiro da transmissão: fechar o Playnite encerra a transmissão mesmo com ele já aberto

- Status: aceita (2026-12-05, pelo autor: opção A)
- Data: 2026-12-05
- Pilares: P1 (experiência de transmissão), P3 (nunca segurar a transmissão), P5 (orquestrador), P13 (custo invisível)
- Defeito: D-STREAM-NAO-PARA (`docs/progresso/problemas.log`)

## Contexto

O app "Playnite" do Sunshine abre `Playnite.FullscreenApp.exe`, e o Sunshine encerra a transmissão quando esse
processo termina. Isso só funciona se o Playnite **não** estava aberto antes.

Evidência (PC do autor, 2026-12-05, `sunshine.log` e `app.log`):
- 20:23:02: o Playnite já estava aberto. O processo que o Sunshine abriu passou o pedido à instância existente e saiu
  (`playnite.log`: `Application already running`). O Sunshine registrou `App exited gracefully within 5 seconds of
  launch. Treating the app as a detached command` e deixou de vigiar o app. O Playnite fechou às 20:25:23 e a
  transmissão só acabou às 20:25:38, quando o cliente desconectou.
- 22:41, 23:02 e 23:15: o Playnite estava fechado antes; nas três, `App exited with code [0]` logo depois de fechá-lo
  e a sessão acabou na hora.

O mesmo sintoma aparece desde as primeiras previews (`docs/fase0-resultados.md`, "O fechamento do Playnite", sessão
das 10:55). É comum o Playnite estar aberto antes: o usuário o usa no PC, ou uma sessão anterior acabou por
desconexão e o módulo do launcher não fecha o que já existia (ADR 0008).

## Decisão

1. **Um programa novo e pequeno, o porteiro** (`SunshineHelper.LaunchWait.exe`), passa a ser o comando do app no
   Sunshine, no lugar do Playnite:
   `SunshineHelper.LaunchWait.exe "<pasta>\Playnite.FullscreenApp.exe" [argumentos do Playnite]`.
2. **O que ele faz:** abre o programa indicado (sem elevação, como o usuário, com os mesmos argumentos e a mesma pasta
   de trabalho) e espera **enquanto existir um processo com esse nome na sessão do usuário**, seja o que ele abriu, seja
   uma instância que já estava aberta. Quando não houver mais nenhum (duas leituras seguidas), ele sai com código 0 e o
   Sunshine encerra a transmissão como faz hoje.
3. **Tempos:** espera até **30 s** o programa aparecer; se não aparecer, sai (o mesmo que acontece hoje quando o
   Playnite não abre). Depois, uma leitura por segundo da lista de processos pelo nome (custo desprezível; P13). Sem
   teto de duração enquanto o Playnite estiver aberto: a duração da transmissão é justamente a do app.
4. **Programa separado, sem janela** (`WinExe`, NativeAOT), e não um modo do Trigger:
   - o Trigger é um comando de preparação, com orçamento curto (P3, ADR 0002); o porteiro dura a transmissão inteira, é
     outro papel;
   - o Trigger é um programa de console: se ele fosse o comando do app, uma janela de console poderia aparecer sobre o
     Playnite durante a transmissão;
   - o ADR 0061 já separou o auxiliar elevado para não mexer na reputação do Trigger com o antivírus; o porteiro segue
     a mesma linha: o Trigger não muda.
5. **Nunca segura a transmissão além do Playnite:** se o porteiro falhar ao abrir o programa (caminho errado, arquivo
   ausente), ele sai na hora com código 0 e registra o motivo. Quando o usuário encerra pelo Moonlight, o Sunshine fecha
   o porteiro e os processos dele como hoje; uma instância do Playnite aberta antes da transmissão não é filha do
   porteiro e fica aberta (mesmo comportamento de hoje).
6. **Registro:** o porteiro grava no `app.log` (o mesmo arquivo do app, sem dados pessoais; P11) uma linha ao abrir
   (`launchWait: started '<nome>'; an instance was already open: yes|no`) e uma ao sair, com o motivo (`closed`,
   `never appeared`, `failed to start`).
7. **Opcional e reversível:** nada muda sozinho. O app não edita o `apps.json` do Sunshine até o E22 (ADR 0027); até lá,
   o guia explica como trocar o comando do app na página do Sunshine, e voltar é recolocar o caminho do Playnite. No
   E22 o assistente passa a configurar o porteiro.

## Alternativas consideradas

- **B. O Trigger fecha o Playnite já aberto antes da transmissão.** Descartada: fecha algo que o usuário tinha aberto,
  alonga a abertura da transmissão (P3) e não cobre o Playnite no modo comum (`Playnite.DesktopApp`).
- **C. O app encerra a transmissão pela API web do Sunshine.** Descartada: exige guardar a senha da página do Sunshine
  (P11).
- **D. `auto-detach: false` no app do Sunshine.** Descartada: com o Playnite já aberto, a transmissão acabaria 5 s
  depois de começar.
- **Porteiro como modo do Trigger** (a forma proposta primeiro). Descartada pelos motivos do item 4.
- **Porteiro dentro do `SunshineHelper.exe`.** Descartada: o app é de instância única e com WPF; uma segunda cópia
  viva durante toda a transmissão complica o canal e custa mais memória.

## Consequências

- Fechar o Playnite encerra a transmissão nos dois casos (Playnite fechado ou já aberto antes).
- Um programa a mais no pacote (pequeno, sem administrador, sem rede). Entra na lista de publicação e no envio de falso
  positivo, se o antivírus acusar.
- Risco a testar no PC: Playnite aberto no modo comum (`Playnite.DesktopApp`). Se abrir a tela cheia com o modo comum
  aberto não criar um `Playnite.FullscreenApp`, o porteiro sai depois de 30 s e a transmissão acaba (pior que hoje).
  O teste da preview cobre esse caso; se falhar, um adendo decide (por exemplo, esperar também pelo modo comum).
- Escopo: vale para qualquer comando do app, mas só o Playnite é testado e documentado (P7, ADR 0025).
- PRs: este ADR (só documentação); depois, o código do porteiro com testes e o guia; teste na `preview.24`.
