# 0020. Combos por perfil e gravação pelo overlay

- Status: aceita (feito nos PRs #145 a #148, `preview.15`)
- Data: 2026-11-29
- Complementa: 0015 (overlay e combos), 0016 (fechar o jogo), 0018 (trocar de perfil no meio da sessão) e 0019
  (LT e RT nos combos)

## Contexto

Dois pedidos do autor, do mesmo dia, mexem no mesmo lugar: onde os combos moram e como são gravados.

1. **Combos por perfil.** Os combos de abrir o overlay (L3 + R3, 3 s) e de fechar o jogo (Select + Y, 5 s) são
   **globais** (`controller.overlay.combo` e `controller.closeGame.combo` no `settings.json`). O controle do
   celular tem um comando próprio com **Select + Y para parear**, que chega ao PC como botões do controle: no perfil
   do celular, o combo de fechar o jogo disputa os mesmos botões. Outros aparelhos vão ter outros conflitos; um combo
   que serve a um controle pode ser ruim em outro.
2. **Gravar os combos pelo overlay.** No PC, fora da transmissão, quase nunca há controle ligado, então a tela
   Controle do app (PR E do ADR 0015) pouco serve: o controle está do outro lado, no aparelho que transmite. O
   lugar natural para gravar é o próprio overlay, com o controle que já está navegando.

O que já existe e não muda:

- As regras de um combo (`SettingsValidator.ValidateCombo`): 2 a 4 botões diferentes e aceitos (com LT e RT, ADR
  0019), nunca Start + Select juntos, tempo de segurar de 0,5 s a 10 s; os dois combos não podem ter os mesmos
  botões.
- O detector (`ComboDetector`): só a combinação exata conta, dispara uma vez, um a mais ou um a menos recomeça.
- O `ControllerWatcher` lê o `settings.json` a cada passada e troca os combos sem reiniciar nada; olha a sessão
  uma vez por segundo.
- O snapshot da sessão guarda o perfil em uso: `ProfileId` no começo e `Active.ProfileId` depois de uma troca pela
  tela Ajustes (ADR 0018).
- O gravador (`ComboRecorder`): junta todos os botões vistos enquanto algum está apertado e termina quando tudo é
  solto.

## Decisão

### 1. Onde os combos moram: global, com troca opcional por perfil

Cada perfil ganha uma seção **opcional** `controller` com os dois combos, cada um também opcional:

```json
"profiles": [
  {
    "id": "celular",
    "controller": {
      "closeGameCombo": { "buttons": ["leftShoulder", "rightShoulder", "y"], "holdMs": 5000 }
    }
  }
]
```

- **Combo ausente no perfil = usa o global.** Perfil sem a seção é exatamente o comportamento de hoje.
- Só os **botões e o tempo de segurar** mudam por perfil. Ligar ou desligar cada combo, o tempo de espera do
  fechar, o "voltar ao launcher" e a pausa continuam **globais**: são escolhas sobre o que o app faz, não sobre o
  controle. (Se aparecer um caso real de "desligar o fechar só neste perfil", entra depois, no mesmo lugar.)
- **Sem subir o `schemaVersion`:** o campo é opcional, um `settings.json` antigo abre igual e um app antigo ignora o
  campo ao ler. Limite aceito: se um app antigo **salvar** o arquivo, ele perde os combos dos perfis (o mesmo vale
  para qualquer campo novo); está nas notas da versão.
- **Validação** (mesma mensagem na tela do app, no overlay e ao abrir o arquivo): cada combo do perfil segue as
  regras de sempre, e os combos **em vigor** no perfil (o do perfil ou, na falta, o global) não podem ter os
  mesmos botões entre si. Um combo global novo que bata com o combo de um perfil é recusado com o nome do perfil.
- Uma função pura no Domain decide os combos em vigor: `ControllerSettings.ActiveCombos(ClientProfile? profile)`.
  Com `null` (nenhum perfil, ou perfil que não existe mais), devolve os globais.

### 2. Qual perfil vale: o que está em uso na sessão

- O `ControllerWatcher` passa a perguntar **qual perfil está em uso** na mesma checagem de 1 s em que já olha se há
  sessão, por uma interface nova na Application (por exemplo `IActiveProfileSource`). A implementação lê o snapshot:
  `Active.ProfileId` se existir, senão `ProfileId`.
- Antes de o perfil ser conhecido (o começo da sessão, enquanto o perfil é aplicado), e sem perfil identificado,
  valem os **globais**.
- **Trocar de perfil pela tela Ajustes** (ADR 0018) regrava o snapshot; em até 1 s o watcher adota os combos do
  perfil novo. Ao adotar, as seguradas em andamento são canceladas (como já acontece hoje ao mudar o
  `settings.json`), então um combo meio segurado nunca dispara com as regras do outro perfil.
- O log diz de onde veio cada combo: `watching the controllers for 2 combo(s): closeGame (profile 'celular'),
  overlay (global)`.

### 3. Gravar pelo overlay: tela "Controle"

Uma tela nova no overlay, **Controle**, ao lado de Perfis, Ajustes e Atalhos. Para cada combo (abrir o overlay e
fechar o jogo) mostra os botões e o tempo em vigor e **de onde vêm** ("deste perfil: Celular" ou "global"), e
oferece:

- **Gravar para este perfil** e **Gravar para todos** (o global). Sem perfil em uso, só "para todos".
- **Tempo de segurar:** menos e mais, de 0,5 em 0,5 s, dentro de 0,5 s a 10 s; salva no mesmo lugar do combo que
  está em vigor.
- **Usar o global** (apaga o combo do perfil) e **Voltar ao padrão** (o global volta ao de fábrica).
- **Ligar ou desligar o fechar o jogo** (global, como na tela do app). O combo do overlay **não pode ser desligado
  pelo overlay**: desligá-lo de dentro do overlay tranca a pessoa fora; isso fica só na tela do app.

### 4. A gravação (máquina de estados pura, na Application)

Gravar com o mesmo controle que navega tem um problema óbvio: o botão que escolheu "Gravar" ainda está apertado, e
os botões do combo novo seriam lidos como navegação. Por isso a gravação é um modo à parte, com estados:

| Estado | O que acontece | Sai para |
|---|---|---|
| **Soltando** | Espera **todos** os botões soltos (o A de "Gravar" não entra no combo) | Esperando, ou Cancelado em 10 s |
| **Esperando** | "Aperte e segure os botões do combo novo" | Apertando no primeiro botão, ou Cancelado em 10 s sem nada |
| **Apertando** | Junta todos os botões vistos (o gravador de hoje) | Pronto quando tudo é solto |
| **Pronto** | Valida o combo com as regras de sempre e contra o outro combo em vigor | Proposto, ou Recusado (com o motivo, por exemplo "Start e Select juntos não") |

- Enquanto grava, o overlay **não navega** e o watcher **não dispara combos** (um "suspender os combos" no
  watcher, que também cancela as seguradas). Assim gravar L3 + R3 não fecha o overlay e gravar Select + Y não fecha
  o jogo.
- Só o controle que navega o overlay é lido.
- Controle desconectado, overlay fechado ou fim da sessão no meio: **cancela sem salvar** e solta a suspensão.
- Em **Proposto**, a tela mostra o combo novo e volta a navegar: **Salvar**, **Gravar de novo** ou **Cancelar**.
- Com a pausa ligada (ADR 0019), o jogo continua pausado durante tudo isso, porque o overlay está aberto.

### 5. Não ficar trancado fora (só para o combo do overlay)

Trocar o combo que **abre o overlay** pode trancar a pessoa fora (um combo que o controle dela não consegue fazer,
ou que o aparelho intercepta). Então salvar esse combo passa por uma confirmação:

1. Ao **Salvar**, o combo novo entra em vigor já, mas como **provisório**, e a tela pede: "Segure o combo novo para
   confirmar" com a barra do tempo de segurar (o medidor de hoje, `ComboHoldMeter`).
2. Segurou até o fim em **15 s**: fica salvo.
3. Não segurou em 15 s, cancelou, o overlay fechou, o controle caiu ou a sessão acabou: **volta ao combo anterior**,
   e o log diz por quê.

O provisório só vive na memória: o `settings.json` só é gravado depois da confirmação. Se o app cair no meio, o
combo antigo continua no arquivo. O combo de **fechar o jogo** não precisa de confirmação: com o overlay
funcionando, dá para voltar e corrigir.

### 6. Tela do app

- A tela **Perfis** ganha, em cada perfil, a parte **Controle**: para cada combo, "Usar o global" (padrão) ou "Combo
  próprio", com os botões e o tempo; gravar pelo app continua possível com um controle ligado ao PC.
- A tela **Controle** continua sendo a dos combos **globais**, com uma linha avisando quais perfis têm combo próprio.
- O que o overlay salva aparece no app na hora (o app já recarrega o `settings.json` quando ele muda).

### 7. PRs

Um PR por linha, cada um com testes e roteiro em `docs/testes-manuais.md`; nenhum depende de outro ainda não
mesclado (o CI só roda em PR contra `main`).

| PR | O que entra | Nível |
|---|---|---|
| J1 | Domain e Application: `controller` opcional no perfil, validação dos combos em vigor, `ActiveCombos(profile)`, `IActiveProfileSource` pelo snapshot, o watcher adota os combos do perfil em uso e o log diz a origem; "suspender os combos" no watcher. Sem tela | Opus · alto |
| J2 | Application: máquina de estados da gravação pelo overlay e da confirmação do combo do overlay (pura, com `TimeProvider`), com os casos de cancelar, recusar, confirmar e voltar ao anterior | Opus · alto |
| J3 | Tela Controle no overlay: ligar a J2 ao navegador e à janela, textos em pt-BR e en, salvar no `settings.json` | Sonnet · médio |
| J4 | Tela Perfis do app (parte Controle), aviso na tela Controle, README e `docs/preview-como-usar.md` | Sonnet · médio |

## Alternativas consideradas

- **Combos só por perfil, sem global:** obriga a gravar em todos os perfis e não resolve o "nenhum perfil
  identificado". O global com troca opcional mantém o arquivo de hoje funcionando sem mudar nada.
- **Desligar o fechar o jogo no perfil do celular**, em vez de trocar o combo: resolve só este caso e tira a função
  do celular; trocar o combo resolve este e os próximos.
- **Combo por aparelho (no registro de aparelhos, ADR 0014)** em vez de por perfil: o perfil já é o que liga um
  aparelho às suas preferências e é o que a tela Ajustes troca no meio da sessão; um terceiro lugar só confundiria.
- **Gravação que termina com os botões parados por 2 s** (o que o roadmap sugeria): pede para segurar uma
  combinação de vários botões sem soltar e esperar; terminar ao soltar é o que o gravador do app já faz e é mais
  natural no controle. A espera de 10 s sem nada continua.
- **Pedir confirmação também para o combo de fechar o jogo:** não tranca ninguém fora, só acrescenta um passo.
- **Subir o `schemaVersion` com migração:** nada no arquivo antigo precisa mudar de forma; a migração só gastaria
  um ciclo de código e de teste.

## Consequências

- O perfil do celular pode usar, por exemplo, LB + RB + Y para fechar o jogo, sem disputar o Select + Y do pareamento.
- O watcher passa a ler o snapshot uma vez por segundo durante a sessão (hoje só olha se o arquivo existe). É um
  arquivo pequeno; fora da sessão nada muda no custo do app ocioso.
- Um combo que funciona no perfil do celular pode ser recusado no global, ou o contrário, se bater com o outro combo
  em vigor; a mensagem diz qual perfil.
- A tela Controle do overlay passa a ser o jeito principal de gravar; a tela do app fica para quem tem controle no PC.
- Nenhum combo continua invisível para o jogo (ADR 0019): gravar pelo overlay com a pausa ligada evita que o jogo
  reaja enquanto se grava, mas fora do overlay os botões do combo seguem chegando ao jogo.

## Adendo I31 (2026-12-14): a tela Controle do overlay em três passos

A tela da seção 3 mostrava tudo numa lista (até 11 linhas), com "Gravar para este perfil" e "Gravar para todos"
repetidos sem dizer de qual combo, e o liga/desliga do fechar o jogo no fim. Um leigo não entendia. O protótipo não
desenha esta aba; o desenho foi escolhido pelo João (opção A).

1. **Cartões:** um por combo ("Abrir o overlay" primeiro), com botões, tempo e, quando é o caso, "só deste perfil" e
   "Desligado".
2. **Opções do combo** (A no cartão): liga/desliga (só no fechar o jogo; desligado, o resto fica apagado e não recebe
   o foco), tempo segurando, mudar os botões, usar os mesmos de todos e voltar ao original.
3. **Onde vale** (só com perfil em uso): "Só neste perfil" ou "Em todos os perfis".

B volta um passo; trocar de aba volta aos cartões. As regras da seção 3 (onde o tempo é salvo, o combo do overlay não
se desliga por ele) e a gravação da seção 4 não mudam. Sem interruptor: muda o desenho, não o que o app faz no PC.

## Adendo E18 (2026-12-22, aceito pelo autor): a aba Controle do editor só vale depois de Salvar

O editor de perfil diz "mudanças só valem depois de salvar", mas a aba Controle gravava na hora: **Cancelar** não desfazia
um combo gravado por engano. O protótipo não tem os botões − e + do tempo. Decisão do João (opção A):

- **Combos no rascunho:** gravar e "Usar o global" mudam só o formulário, como os outros campos ("Alterações não salvas",
  **Salvar**, **Cancelar**). A confirmação de segurar o combo novo do overlay uma vez (seção 5) continua.
- **Sem − e + no editor:** o tempo só de um perfil muda na aba Controle do overlay, durante a transmissão. O combo gravado
  no editor fica com o tempo do combo que substitui.

Detalhes técnicos, decididos no PR:

- **Perfil novo:** pode ter combos antes do primeiro **Salvar**; a cópia feita com **Duplicar** leva os combos do original.
- **"Usar o global" é recusado** quando o outro combo do perfil já tem os botões do global, com o motivo na hora.
- **Risco aceito:** com edições abertas no editor, um combo gravado pelo overlay no mesmo perfil é coberto por **Salvar**,
  como já acontece com resolução, HDR e FPS; a tela avisa antes.

Regra em `ProfileComboDraft` (Domain). Troca a seção 6 no que diz respeito ao tempo na tela Perfis.

**Desenho (E18v), igual à tela 14 do protótipo:** botões desenhados, tempo e "padrão" quando o perfil usa o global.
Nesta aba, "Usar o global" aparece como **Usar o padrão** e a gravação como **Gravar outro combo**. O rodapé difere do
protótipo porque o liga/desliga de fechar o jogo fica na tela Geral, não na Controle.
