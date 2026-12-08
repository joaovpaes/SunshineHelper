# Diagnóstico antes de correção (ADR 0055)

Abra este arquivo ao tratar defeito, log, falha repetida (2 vezes) ou pedido de diagnóstico externo. Texto movido do `CLAUDE.md` sem mudar o sentido; ver também a skill `sh-diagnostico`.

## Diagnóstico antes de correção
- Comportamento do Windows se corrige com evidência do `app.log`; se o log não explica, o primeiro PR adiciona o log.
- Falhou 2 vezes ou o log não explica: **parar** (é a economia padrão), dizer em uma frase o que tentou e recomendar ao
  usuário que gere o pacote de diagnóstico e o envie à **ferramenta de diagnóstico externo**: o Microsoft 365 Copilot
  que ele usa no chat (`docs/diagnostico.md`). Lembrar o usuário de conferir o arquivo antes de compartilhar.
- **Exceção, só a pedido do usuário** ("continue tentando"; ele pode não ter outra LLM à mão): siga **sem pedir de
  novo**. Cada tentativa **muda de abordagem** (nunca repita a anterior), vira uma linha (`fechar_pr.py problema ID
  aberto N ...`) e, a cada 2 tentativas, escreva **uma linha** de situação, sem parar. Vale só para aquele problema.
  Pare se resolver, se o usuário mandar parar, se o fechamento do ciclo começar (~92%) ou se a janela de 5 h acabar. O
  aviso de troca de modelo (2 falhas → nível acima) continua valendo.
- Ao pedir o diagnóstico externo, diga exatamente o que enviar: o pacote (`diagnostico-*.md`, botão "Gerar pacote de
  diagnóstico", tela Log), uma frase do problema e, se útil, o `relatorio-progresso.log`. Nunca peça prints.

