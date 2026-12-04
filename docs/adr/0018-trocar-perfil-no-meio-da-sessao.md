# 0018. Trocar de perfil e ajustar no meio da sessão sem perder a volta

- Status: aceita (2026-12-04, pelo autor)
- Data: 2026-11-28
- Complementa: 0002 (snapshot e orquestrador), 0010 (HDR antes da resolução), 0011 (falha parcial) e 0015 (PR G)

## Contexto

O overlay (ADR 0015) tem duas telas ainda apagadas: **Perfis** (trocar de perfil durante a
transmissão) e **Ajustes** (mudar resolução, HDR e limite de FPS na hora). Hoje o orquestrador só
sabe duas coisas: aplicar no começo da sessão e restaurar no fim. Ele recusa aplicar de novo
quando já existe um snapshot no disco, de propósito: capturar de novo gravaria como "do usuário"
o ambiente que o próprio app mudou, e a volta ficaria perdida (ADR 0002).

O que já existe e ajuda:

- O snapshot guarda o estado de **todos** os módulos no começo da sessão, inclusive os que o perfil
  mandou deixar como estão (`Skipped`). Então a foto de antes da sessão já está lá para qualquer
  módulo, mesmo um que só vai mudar no meio.
- Cada módulo de ambiente (HDR, vídeo, FPS) aplica um valor sem depender do que aplicou antes, e
  volta lendo só a própria foto.
- O estado de cada módulo (`Pending`, `Applying`, `Applied`, `Skipped`, `Failed`, `RolledBack`) é
  regravado a cada passo, e é ele que a recuperação após queda usa.
- Toda chamada ao orquestrador passa por uma única fila (`TriggerChannelHandler`, ADR 0003), então
  um fim de sessão que chega no meio de uma troca espera a vez.

Respostas do autor (2026-11-28), já refletidas abaixo:

- Trocar para um perfil que não mexe num valor **volta esse valor ao original** de antes da
  transmissão.
- Na tela Ajustes, esquerda e direita mudam os valores e **A aplica tudo junto**; Y volta aos
  valores do perfil; B sai sem aplicar.
- Na tela Perfis, **A aplica sem confirmação**.

## Decisão

### 1. A foto de antes da sessão nunca é refeita

Trocar de perfil ou ajustar um valor **não captura nada de novo**. A foto tirada no começo continua
sendo a única volta, e o fim da sessão (ou a recuperação após uma queda) sempre volta para o estado
de antes da transmissão, seja qual for o perfil ou ajuste em uso naquele momento.

### 2. Nova operação do orquestrador: "mudar o ambiente"

`SessionOrchestrator.ChangeAsync(novoAmbiente, módulosQueFicam)` recebe o ambiente desejado inteiro
(o mesmo `DesiredEnvironment` do começo) e roda os módulos na ordem de sempre (HDR, vídeo, FPS;
o launcher fica de fora, como no desconectar). Para cada módulo:

```
marca "aplicando" e regrava o snapshot        (se não gravar: recusa a troca, nada mudou)
Apply(novoAmbiente)
  mudou ("Changed")      → marca "aplicado"
  nada a fazer (o novo ambiente diz "deixar como está"):
      se o módulo estava mudado → Revert só dele, para a foto de antes da sessão
          voltou     → marca "sem mudança" (Skipped)
          não voltou → marca "falhou" (continua sendo revertido no fim) e avisa
      se não estava mudado → marca "sem mudança"
  falhou                 → Revert só dele, para a foto de antes da sessão
          voltou     → marca "desfeito" (RolledBack) e avisa, como no ADR 0011
          não voltou → marca "falhou" e avisa
regrava o snapshot depois de cada módulo
```

- **"Deixar como está" no meio da sessão quer dizer "como estava antes da transmissão".** Se o
  perfil A mudou a resolução e o perfil B não mexe nela, trocar para B põe a resolução original
  de volta. É o que o usuário espera ao escolher um perfil que "não mexe" na resolução, e é a
  mesma regra que a tela Ajustes usa com a opção **Original**.
- **Uma falha no meio da sessão não derruba a sessão.** No começo, um módulo que não volta faz o
  orquestrador desfazer tudo (ADR 0011). No meio da transmissão isso tiraria do usuário a
  configuração que já estava funcionando, por causa de um ajuste. Então o módulo fica marcado
  "falhou" (o fim da sessão tenta revertê-lo de novo, como sempre), a sessão continua e o overlay
  mostra o aviso. A volta não se perde, porque a foto é a de antes.
- **Recuperação após queda continua igual.** Uma queda no meio da troca deixa o módulo em
  "aplicando", e a recuperação já reverte "aplicando" para a foto. Nenhuma regra nova no
  `RecoveryDecider`.
- **HDR antes da resolução (ADR 0010) vale também na troca.** Ligar ou desligar o HDR faz a tela
  reconectar e o Windows reaplicar o modo salvo. Como a troca roda todos os módulos na ordem, o de
  vídeo vem logo depois do HDR e reaplica a resolução pedida.
- **Para trocar só o limite de FPS não piscar a tela,** os módulos de HDR e de vídeo passam a não
  chamar o Windows quando a tela já está no valor pedido: respondem "aplicado" sem mexer (como o
  Revert do RTSS já faz, ADR 0011). Isso vale também no começo e no fim da sessão, e só evita uma
  troca que não mudaria nada.

### 3. O snapshot ganha dois campos opcionais (sem subir a versão)

- `client`: o que o aparelho pediu no começo (largura, altura, FPS, HDR; o nome já estava lá). Sem
  ele, um perfil em "Seguir o dispositivo" não teria o que seguir no meio da sessão.
- `active`: o ambiente em uso agora (perfil em que se baseia, se foi ajustado à mão, e os valores).
  Serve para a tela Ajustes mostrar o que está valendo e para o Painel e o `app.log`.

Os dois são opcionais: um snapshot sem eles (gravado pela `preview.6` ou anterior) continua
abrindo, e um app mais antigo que leia um snapshot novo só os ignora. A volta usa só as fotos dos
módulos, que não mudaram de formato. Por isso o `schemaVersion` do snapshot continua 1. Sem
`client`, a troca de perfil funciona e o que for "Seguir o dispositivo" fica como estava antes da
transmissão.

### 4. Caminho dentro do app

- `TriggerChannelHandler.ChangeEnvironmentIfCurrentAsync(idDaSessão, ...)` entra na mesma fila do
  `session-start` e do `session-end` e só muda o ambiente se o snapshot no disco ainda for daquela
  sessão (o mesmo cuidado do `EndSessionIfCurrentAsync`, ADR 0013). Não há operação nova no pipe:
  o auxiliar do Sunshine não troca perfil.
- Sem snapshot (a sessão já terminou ou foi restaurada) ou com outra sessão no disco, a troca é
  recusada sem mexer em nada.
- O "atraso do launcher" do perfil não vale na troca (o launcher não roda de novo).

### 5. As telas do overlay

**Perfis.** Lista os perfis do `settings.json` na ordem da tela Perfis, com um resumo
("1920x1080 · HDR · 60 FPS"). O perfil em uso aparece marcado; o que o app escolheu no começo
para este aparelho tem a marca "deste aparelho". **A** aplica o perfil escolhido na hora, sem
pedir confirmação (não destrói nada e dá para voltar), mostra "Aplicando…" e depois o resultado
ou o aviso. **B** volta para o Início.

**Ajustes.** Três itens: Resolução, HDR e Limite de FPS, com o valor em uso.

- Esquerda e direita trocam o valor do item em foco, sem aplicar ainda; o item mudado aparece
  marcado como pendente.
- **A** aplica todas as mudanças pendentes de uma vez (uma só troca, para o HDR e a resolução
  irem juntos na ordem certa).
- **Y Voltar ao perfil** põe nos três itens os valores do perfil em uso (pendentes, até o A).
- **B** volta para o Início; mudanças pendentes não aplicadas são descartadas.
- Valores possíveis:
  - Resolução: **Original** (como antes da transmissão) e as resoluções que a tela aceita na taxa
    de atualização atual, da maior para a menor, mais a do aparelho e a do perfil se faltarem;
  - HDR: **Original**, Ligado, Desligado;
  - Limite de FPS: **Original**, Sem limite, 30, 40, 45, 60, 90, 120, 144, mais o FPS do aparelho
    e o do perfil se faltarem.

Enquanto uma troca roda (até uns 5 s com HDR), o overlay mostra "Aplicando…" e ignora os botões.

### 6. O que entra em cada PR

| PR | O quê | Modelo |
| --- | --- | --- |
| G1 | Núcleo: `client` e `active` no snapshot; `ChangeAsync` no orquestrador; `ChangeEnvironmentIfCurrentAsync` na fila; HDR e vídeo sem chamar o Windows quando já estão no valor pedido; `SessionStatus` com o ambiente em uso. Testes: troca aplica; "deixar como está" volta à foto; falha vira aviso e a sessão segue; Revert que falha fica para o fim; snapshot que não grava recusa a troca sem mexer; queda no meio da troca volta à foto; fim da sessão depois de trocas volta ao estado de antes; troca recusada sem sessão ou com outra sessão; launcher fora; snapshot antigo sem os campos novos | Opus · alto |
| G2 | Application: telas Perfis e Ajustes no modelo do overlay (pura, testada), lista de valores possíveis | Sonnet · médio |
| G3 | Janela: desenhar as duas telas, lista de resoluções da tela (Infrastructure), textos pt-BR e en, roteiro em `docs/testes-manuais.md` | Sonnet · médio |

## Alternativas consideradas

- **Restaurar tudo e aplicar o novo perfil do zero** (com captura nova): simples, mas a tela
  voltaria ao original e mudaria de novo (piscando duas vezes), e uma falha no meio deixaria a
  sessão sem snapshot. Também perderia a volta se a captura nova pegasse algo que o app mudou.
- **Uma pilha de fotos (uma por troca):** permitiria "desfazer o último ajuste", mas a volta do
  fim da sessão é sempre para antes da transmissão, então a pilha só traz risco (mais estados para
  a recuperação após queda) sem ganho para o usuário. O "Voltar ao perfil" e o "Original" cobrem o
  desfazer.
- **"Deixar como está" mantendo o valor atual:** trocar do perfil A para o B deixaria a resolução
  do A valendo sem que nenhum perfil em uso a peça. Confuso, e a tela Ajustes não teria como
  mostrar de onde veio o valor.
- **Desfazer tudo se um módulo não voltar, como no começo:** coerente com o ADR 0011, mas no meio
  da transmissão tira do usuário o que já funcionava por causa de um ajuste. A foto continua lá,
  então manter a sessão não põe a volta em risco.
- **Operação nova no pipe:** não há quem a chame fora do app; aumentaria a superfície do canal à
  toa.

## Consequências

- O fim da sessão, o "Restaurar agora" e a recuperação após queda não mudam: todos voltam para a
  foto de antes da transmissão.
- Com "Restaurar ao desconectar" ligado, um `/resume` aplica de novo o perfil escolhido no começo
  (os ajustes do meio se perdem, porque a sessão foi restaurada). Com ele desligado, o snapshot
  fica e os ajustes continuam valendo na volta. É o comportamento de hoje, só registrado.
- Trocar o HDR com a transmissão rolando faz a tela reconectar; o Sunshine pode levar alguns
  segundos para voltar a mandar imagem ou pode mudar a imagem para SDR/HDR de um jeito que o
  aparelho não espera. Só o teste no PC diz como fica; se for ruim, a tela Ajustes pode avisar ou
  esconder o HDR.
- Uma resolução que a tela não aceita falha e volta sozinha, com aviso, sem derrubar a sessão.
- Os testes do núcleo rodam no CI com módulos falsos; o efeito na tela e no Sunshine só se vê no
  PC do autor (roteiro do G3).
