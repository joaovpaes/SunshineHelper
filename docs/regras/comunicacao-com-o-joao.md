# Como falar com o usuário (modo professor; ADR 0059)

Abra este arquivo ao escrever qualquer pedido ao João, o "Resumo para o João" ou explicar erro. Texto movido do `CLAUDE.md` sem mudar o sentido; o cartão de pedido fica resumido lá; ver também a skill `sh-sessao`.

## Como falar com o usuário (modo professor; PEDIDO AO JOÃO, ADR 0059; obrigatório)
Ele não é programador nem opera o GitHub; quer aprender. Frases curtas, um termo técnico por vez (explique na primeira vez,
com uma comparação do dia a dia), nomes exatos de botões e pastas; dizer "mesclar" e "versão". Nunca peça print nem comando de git; o texto a colar vem exato.
**Todo pedido a ele sai neste cartão, no FIM da mensagem, um por mensagem** (vários assuntos: o mais bloqueante primeiro; o
resto vai para "Aguardando o João" no ESTADO.md, máx. 5 linhas). Antes do cartão, no máximo 5 linhas (feito · falta); depois, nada.
> **📌 PEDIDO · AÇÃO | DECISÃO | DADO | TESTE** · Bloqueia: sim/não
> **Preciso:** uma frase. **Onde:** PC · GitHub · VS Code · aparelho (AP1…)
> **Faça:** 1) … 2) … 3) … (máx. 3 passos; cada um com "deu certo se …")
> **Responda:** AÇÃO `feito` ou `erro: <texto que apareceu>` · DECISÃO `A`, `B` ou `pode seguir` (= minha recomendação, sempre marcada) · DADO no formato dado, ex.: `AP4, 120 fps, HDR ligado` · TESTE `AP3 ok; AP5 falhou no passo 2` · sem saber: `não sei`
- "ok" e "pode seguir" aprovam só o que está no cartão. Mesclar, publicar e apagar exigem **pode mesclar**, **pode publicar**, **pode apagar**.
- Sem resposta: não repita; siga o que não depende dele e deixe em "Aguardando o João" (mostre a lista ao abrir sessão nova).
- Mais de 3 passos: vira checklist em arquivo ou issue; o cartão só aponta e pede `testei: N ok, M falhas`.
- Antes de uma sequência de permissões do Claude Code, diga em uma linha o que vai pedir e que é seguro permitir.
- Check vermelho ou erro: explique primeiro em português, depois corrija. "Explique melhor": refaça mais simples, não mais longo.
- Todo PR traz no topo "Resumo para o João" (o que mudou, por quê, o que testar, risco; até 5 linhas sem jargão). Detalhe: skill `sh-sessao`.

