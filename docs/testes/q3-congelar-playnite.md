# Congelar o Playnite junto com o jogo

- ID ou PR: Q3b
- Versão: —
- Situação: automatizado
- Destino: E48f: passos 1 e 2 por `GamePauseServiceTargetTests` (`Q3b_chave_ligada_congela_tambem_o_playnite_e_registra_os_dois`, `Q3b_retomar_descongela_o_jogo_e_o_playnite_e_apaga_o_registro` e as recusas) e `WindowsProcessPauserTests` (congelar de verdade no Windows); passo 3 por `scripts/ci-smoke-restore.ps1` (cenários 1 e 3: app derrubado e Sair da bandeja, o jogo volta) e o registro com o Playnite (`Q3b_se_o_playnite_nao_volta_o_registro_fica_e_a_proxima_tentativa_tenta_de_novo`); passo 4 por `Q3b_chave_desligada_nunca_congela_o_playnite`. O Playnite de verdade fica no uso do dia a dia (Extensão do Playnite)

**Antes:** no aplicativo, tela **Geral**, grupo **Recursos em teste**, ligar "Congelar o jogo antes do overlay e achá-lo pelo Playnite". Na tela **Geral**, a caixa dos processos do launcher precisa ter `Playnite.FullscreenApp`. Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`).

1. [ ] **Dado** a chave ligada, o Playnite em tela cheia aberto e um jogo rodando, **quando** abrir o overlay pelo controle, **então** o `app.log` diz `paused '<jogo>'` e depois `paused the launcher 'Playnite.FullscreenApp' too`, e o Playnite não reage aos botões enquanto o overlay está aberto.
2. [ ] **Quando** fechar o overlay, **então** o `app.log` diz `resumed the launcher 'Playnite.FullscreenApp'` e `resumed '<jogo>'`, e o Playnite volta a responder ao controle.
3. [ ] **Dado** o overlay aberto (jogo e Playnite congelados), **quando** encerrar o aplicativo pela bandeja e abri-lo de novo, **então** o `app.log` diz que os dois voltaram (`found paused when the app started`) e o Playnite responde.
4. [ ] **Dado** a chave **desligada**, **quando** abrir o overlay, **então** o Playnite nunca congela (só o jogo, como antes).

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou. Se o Playnite ficar travado, feche-o pelo Gerenciador de Tarefas e anote.
