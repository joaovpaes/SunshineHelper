# Marcar problema (bandeja e overlay)

- ID ou PR: T3b
- Versão: —
- Situação: a automatizar
- Destino: E48d: conferir cada passo contra o teste que já existe (--ui-test) e passar a "automatizado"

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Marcar problema (bandeja e overlay)" (`diagnostics.markProblem`). Aparelho de teste: o tablet (AP4). A pasta das marcas é `%LOCALAPPDATA%\SunshineHelper\diagnosticos\problemas\`.

1. [ ] **Dado** a chave desligada, **quando** abrir o menu do ícone da bandeja e o overlay pelo controle, **então** "Marcar problema" **não** aparece em nenhum dos dois.
2. [ ] **Dado** a chave ligada e um jogo aberto pelo Playnite na transmissão, **quando** clicar com o botão direito no ícone da bandeja › **Marcar problema**, **então** aparece o aviso "Problema marcado" e nasce a pasta `problema-AAAAMMDD-HHMMSS` com `log.txt` e `screen.png` (a foto mostra o jogo).
3. [ ] **Quando** abrir `problemas.log` (mesma pasta `problemas`), **então** a última linha diz `tray`, o nome do jogo, `screen yes` e o nome da pasta nova. Abra `log.txt`: só as linhas dos últimos 2 minutos, sem IP, MAC nem nome de usuário do Windows.
4. [ ] **Quando** abrir o overlay pelo controle, **então** "Marcar problema" aparece entre "Pacote de diagnóstico" e "Restaurar agora"; **A** nele mostra "Problema marcado…" no rodapé do overlay sem travar a navegação, e o `problemas.log` ganha uma linha `overlay` (a foto dessa marca mostra o overlay na frente: é esperado).
5. [ ] **Quando** desligar a chave e abrir o menu da bandeja de novo, **então** o item some sem reiniciar o app.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou. Se o aviso disser "Não consegui marcar", veja o espaço em disco e as linhas `problem` do `app.log`.
