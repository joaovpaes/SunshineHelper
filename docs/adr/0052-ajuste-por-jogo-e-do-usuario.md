# 0052. Limite declarado: o ajuste por jogo e por aparelho é do usuário; o app não configura jogos

- Status: aceita (decisão do autor, 2026-12-03)
- Data: 2026-12-03
- Marco: adaptação e 0.3 (E40)
- Relacionados: 0053 (critério de leitura de problemas), pilar P7

## Contexto

O PC é configurável; cada jogo, PC, aparelho, configuração do Moonlight e do Sunshine tem capacidades e opções
próprias.

## Decisão

- O SunshineHelper cobre o que é **do PC e da sessão**: tela, HDR, limite de FPS (RTSS), monitores, controle, overlay e
  recuperação.
- Ele **não** configura jogos, **não** descobre o "melhor ajuste" por jogo ou aparelho, **não** edita arquivos de
  configuração de jogos e **não** substitui o teste do usuário.
- O usuário configura e testa cada combinação: jogo, cliente (Moonlight), perfil no SunshineHelper e, se preciso, o
  Sunshine.
- **O que ajuda o usuário e continua no escopo:** perfil por aparelho, overlay › Ajustes (muda ao vivo, X salva no
  perfil) e o guia.

## Alternativas consideradas

- **Perfis por jogo ou "otimização automática":** muitas combinações, impossível testar, e mexe em arquivos de terceiros.

## Consequências

- O limite fica **visível**: README, `docs/ajuste-por-jogo.md`, assistente (Detectar e Conclusão), tela Geral, tela
  Perfis, notas de toda versão e wiki.
- O critério de aceite de qualquer item do plano **nunca** depende de "ficar bom em um jogo específico", só de aplicar o
  que o perfil diz e desfazer.
- Pedidos nessa direção (perfis por jogo, "otimização automática", leitura ou edição de configuração de jogos, banco de
  "melhores ajustes") são **fora do escopo** e registrados como ideia, nunca implementados.
- **Revisão:** só com novo ADR e decisão do autor.
