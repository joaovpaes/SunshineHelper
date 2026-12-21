# 0023. Salvar no perfil pelo overlay

- Status: aceita (2026-11-30, implementada no PR M1)
- Data: 2026-11-30
- Complementa: 0018 (trocar de perfil e ajustar no meio da sessão) e 0015 (overlay)

## Contexto

A tela **Ajustes** do overlay (ADR 0018) muda resolução, HDR e limite de FPS no meio da transmissão, mas a mudança vale
só até o fim da sessão. Para que valha nas próximas, hoje é preciso abrir a tela Perfis do app no PC. O autor pediu um
botão no overlay para gravar o ajuste no perfil.

O que já existe e ajuda:

- O snapshot guarda o ambiente em uso (`active`: o perfil em que se baseia e os valores) e o que o aparelho pediu no
  começo (`client`), ADR 0018 seção 3.
- `ActiveEnvironment.FromProfile(perfil, client)` diz o que o perfil pede para este aparelho. Comparando com o ambiente
  em uso, dá para saber quais itens foram mudados à mão, sem campo novo no snapshot.
- Na tela Ajustes, A aplica, Y volta ao perfil e B sai. O **X** está livre.
- O `settings.json` é gravado por um caminho só (`UpdateSettingsAsync`), com validação.

Respostas do autor (2026-11-30):

1. Grava **só no perfil em uso**. Criar perfil continua pela tela Perfis do app.
2. Vão para o perfil **só os itens mudados à mão**; o resto do perfil fica como está, inclusive "Seguir o dispositivo".
3. **Pede confirmação** no overlay (A Confirmar, B Cancelar), mostrando o que muda.

## Decisão

### 1. O botão

- **X Salvar no perfil** na tela Ajustes, com a dica no rodapé.
- Fica **apagado**, e a tela diz por quê se apertado, quando:
  - há mudança pendente não aplicada ("aplique antes com A": só se grava o que está valendo e foi testado na tela);
  - não há perfil em uso (sessão sem perfil) ou o perfil não existe mais no `settings.json`;
  - nada difere do perfil ("nada para salvar");
  - a única diferença é "Sem limite" de FPS (veja a seção 2).

### 2. O que é gravado

- Para cada item (resolução, HDR, FPS), o valor em uso é comparado com o que o perfil pede agora para este aparelho
  (`FromProfile` com o `client` do snapshot). **Só os itens diferentes** entram.
- Cada item que entra vira, no perfil:
  - um valor (`1920x1080`, Ligado, `60`, Sem limite) → **Fixo** com esse valor;
  - **Original** (como antes da transmissão) → **Deixar como está**.
  - **Sem limite** de FPS não entra: o perfil não guarda esse valor (um limite fixo vale de 1 em diante, e "deixar como
    está" não é a mesma coisa). A pergunta avisa que ele ficou de fora. Se for a única diferença, o botão fica apagado
    e diz isso. Achado ao implementar o M1.
- Os outros campos do perfil (nome, regras de aparelho, atraso do launcher, combos, desconexão) não mudam.
- Sem o `client` no snapshot (sessão de versão antiga), um item em "Seguir o dispositivo" é comparado como "deixar como
  está"; na prática, a sessão já não podia segui-lo.

### 3. A confirmação

- Ao apertar X, aparece a pergunta com o nome do perfil e cada mudança, do valor do perfil para o novo
  ("Salvar em 'Celular'? Resolução: Seguir o dispositivo → 2560x1440 · HDR: Ligado → Desligado").
- **A Confirmar** grava; **B Cancelar** volta à tela Ajustes sem gravar.
- O perfil é **relido na hora de gravar**: se ele sumiu ou mudou no meio tempo (alguém salvou pela tela Perfis), a
  gravação é refeita contra o perfil novo só se ainda houver diferença, senão diz "nada para salvar". Nunca grava por
  cima de campos que não estão na pergunta.
- Gravado, a tela diz "Salvo no perfil 'Celular'" e o botão apaga (agora nada difere). A sessão continua como estava;
  a volta do fim da sessão não muda (a foto de antes é a mesma, ADR 0018 seção 1).
- Erro ao gravar (disco, validação) aparece na tela e no log; nada muda no perfil.

### 4. A tela Perfis do app

Se a tela Perfis do app estiver aberta com o perfil carregado, ela passa a recarregar quando o `settings.json` mudar
por outro caminho, para não gravar depois os valores velhos por cima do que o overlay salvou. Se houver edição não
salva no formulário, ela avisa em vez de recarregar.

### 5. Log

Uma linha: `adjust: saved to profile 'Celular': resolution 2560x1440, hdr off`.

### 6. PR

| PR | O que entra | Nível |
|---|---|---|
| M1 | Application: a regra que compara e monta o perfil novo (pura, testada), o estado de confirmação no modelo da tela Ajustes, a gravação pelo caminho de sempre; a tela no overlay, a recarga da tela Perfis, textos em pt-BR e en, README, guia e roteiro de teste | Sonnet · médio |

## Adendo (2026-12-21, aceito pelo autor): criar o perfil do aparelho pelo overlay (I42)

**Problema.** Um aparelho sem perfil próprio usa o perfil padrão. No overlay não há como criar o perfil dele, e o X da
aba Ajustes e recursos grava **no perfil padrão**, o que muda também os outros aparelhos que o usam. O pedido é do
autor (2026-12-21, com um notebook e um Fire TV) e muda a resposta 1 do Contexto ("criar perfil continua pela tela
Perfis do app").

**Decisão.**

1. **Quando aparece:** há sessão, o aparelho informou o nome e nenhum perfil tem esse nome
   (`ClientProfileSelector.FindByClientName`). Sem nome, a criação continua só no PC.
2. **Onde:** última linha da aba Perfis, "Criar perfil para este aparelho", com o nome do aparelho embaixo. A abre a
   pergunta. A lista e o foco são os de hoje; nenhuma tela nova. Enquanto a linha
   aparece, nenhum perfil leva a etiqueta "Deste aparelho".
3. **Ajustes e recursos:** nesse aparelho, com o perfil padrão em uso, o X passa a ser "Criar perfil" e abre a mesma
   pergunta. Com mudança pendente, continua apagado ("aplique antes com A"). Com outro perfil em uso, escolhido à mão,
   o X continua salvando nele.
4. **O perfil novo:** cópia do perfil em uso, com id novo, o nome do aparelho e só esse aparelho na regra. Os itens
   mudados à mão entram pela regra da seção 2 (`ProfileSaveRule`), então "Seguir o aparelho" se mantém no que não foi
   mudado. Sem perfil em uso, parte de `ProfileForm.NewForDevice`. As faixas de IP não são copiadas. "Sem limite" de
   FPS fica de fora, com o aviso de hoje.
5. **A pergunta:** nome, valores que ficam, "O perfil <padrão> não muda", A Criar e B Cancelar. Sem digitar nada:
   nome, ícone e o resto se editam no PC.
6. **Ao gravar:** as condições são conferidas de novo; se o perfil do aparelho já existe, nada é gravado e a tela diz.
   O perfil padrão e o `defaultProfileId` não mudam. O perfil novo passa a ser o "Atual" da sessão, com os mesmos
   valores na tela; a foto de antes da sessão não é refeita (ADR 0018). Erro ao gravar: nada muda, e a tela diz.
7. **Interruptor:** `overlay.createProfile`, desligado na primeira preview. Desligado, tudo fica como antes, inclusive
   o X.

**Alternativa considerada:** só a linha na aba Perfis, com o X gravando no perfil padrão. Mais simples, mas mantém o
risco de mudar os outros aparelhos sem querer.

**Fora daqui:** a proposta automática na primeira conexão (E26, 0.3).

## Alternativas consideradas

- **Criar perfil novo pelo overlay:** mais perguntas com o controle (nome, regras de aparelho). O autor preferiu só o
  perfil em uso.
- **Gravar os três valores em uso:** apagaria "Seguir o dispositivo" do perfil sem a pessoa ter mexido nisso.
- **Gravar sem confirmação:** um toque sem querer mudaria o perfil de vez, e desfazer só pelo app no PC.
- **Gravar também o pendente (sem aplicar):** gravaria um valor que a pessoa ainda não viu funcionar na tela.

## Consequências

- O perfil pode mudar pelo overlay; a tela Perfis do app mostra a mudança.
- Nenhum campo novo no `settings.json` nem no snapshot; os `schemaVersion` continuam 1.
- A volta do fim da sessão não muda.
