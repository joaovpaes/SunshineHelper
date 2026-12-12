# Restaurar o PC pelo menu do Playnite

- ID ou PR: E12d
- Versão: —
- Situação: a automatizar
- Destino: Playnite (uso-do-dia-a-dia.md)

**Antes:** extensão 1.3.0 instalada (tela do Playnite no app › Atualizar) e Playnite reaberto. Na tela **Geral**, grupo
**Recursos em teste**, ligar "Restaurar o PC pelo menu do Playnite" (`playnite.rescueMenu`). O log do Playnite fica em
`%APPDATA%\Playnite\playnite.log`.

Passos 1 a 3 sem jogo e sem aparelho (o Claude roda no PC; o passo 1 só confere o item no menu):

1. [ ] **Dado** o interruptor ligado, **quando** abrir o menu principal do Playnite (modo desktop), **então** existe o item
   "SunshineHelper › Restaurar o PC". Com o interruptor desligado, o item não aparece.
2. [ ] **Dado** o app aberto e a chave `playnite.rescueMenu` ligada, **quando** gravar à mão `playnite-rescue.json` (com
   `at` de agora) em `%LOCALAPPDATA%\SunshineHelper`, **então** o arquivo some em segundos e o `app.log` tem o evento
   `playnite-rescue-requested`.
3. [ ] **Dado** o app **fechado**, **quando** deixar o arquivo e abrir o app dois minutos depois, **então** o arquivo some e o
   `app.log` tem `playnite-rescue-ignored` (nada é restaurado).

No teste livre de 15 min (AP4):

4. [ ] **Dado** uma transmissão com perfil aplicado, **quando** escolher "Restaurar o PC" no menu do Playnite, **então** a tela
   volta ao que era antes e a bandeja mostra "O PC voltou ao que era antes da transmissão".

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e junte as linhas `SunshineHelper bridge` do `playnite.log`.
Para desfazer à mão: o "Restaurar agora" do overlay ou reabrir o app faz o mesmo.
