# Pacote de diagnóstico v2: botão na tela Log

- ID ou PR: T9c
- Versão: v0.1.0-preview.21
- Situação: automatizado
- Destino: E48d: FlaUI (`Log_filtra_so_problemas_e_o_pacote_aparece_com_o_que_foi_escondido`: gera, mostra onde salvou e a lista "Ocultado neste pacote"); sobra Abrir o arquivo, Abrir a pasta e os dois temas (passos 3 e 4), em melhoria contínua

**Antes:** pacote de prévia instalado. Abra a janela do app e vá em **Log**.

1. [ ] **Dado** a tela Log, **quando** clicar em **Gerar pacote de diagnóstico** (com "Última sessão"), **então** aparece "Gerando o pacote…", a janela não trava e em seguida mostra onde o arquivo foi salvo.
2. [ ] **Dado** o pacote pronto, **quando** olhar abaixo do botão, **então** há a lista "Ocultado neste pacote" com a quantidade por tipo e o aviso para ler antes de compartilhar.
3. [ ] **Dado** o pacote pronto, **quando** clicar em **Abrir o arquivo** e em **Abrir a pasta**, **então** o Bloco de Notas abre o arquivo e o Explorador abre a pasta `diagnosticos`.
4. [ ] **Dado** o Windows no tema claro e depois no escuro, **quando** olhar a tela Log, **então** os textos, a lista de janela de tempo e os botões ficam legíveis e alinhados nos dois.
