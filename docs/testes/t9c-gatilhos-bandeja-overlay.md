# Pacote de diagnóstico v2: pela bandeja e pelo overlay

- ID ou PR: T9c
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: E48d: `--ui-test` (pacote pelo overlay) e `OverlayModelPackageTests` (o overlay continua respondendo e B fecha durante o pacote); sobra a bandeja e a tela Log depois do pacote do overlay (passos 1 e 4), em melhoria contínua; o corte do texto, em `uso-do-dia-a-dia.md` (Aparência do overlay)

**Antes:** pacote de prévia instalado e uma transmissão pelo Moonlight disponível.

1. [ ] **Dado** o app na bandeja com a janela fechada, **quando** clicar com o botão direito no ícone e em **Gerar pacote de diagnóstico**, **então** a janela abre na tela Log, mostra "Gerando o pacote…" e depois o arquivo salvo com a lista "Ocultado neste pacote".
2. [ ] **Dado** uma transmissão ativa, **quando** abrir o overlay, escolher **Pacote de diagnóstico** e apertar A, **então** aparece "Gerando o pacote…" e depois "Pacote salvo no PC"; as sete linhas e as dicas de botões cabem na tela, sem corte.
3. [ ] **Dado** o pacote sendo gerado pelo overlay, **quando** apertar B antes de terminar, **então** o overlay fecha na hora e o jogo volta normalmente.
4. [ ] **Dado** o passo 2 ou 3 concluído, **quando** abrir a janela do app na tela Log, **então** o arquivo e a lista do que foi ocultado estão lá.
