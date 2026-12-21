# 0067. Tema do Playnite: base no Solaris, fora deste repositório e adiado até haver usuários

- Status: aceita (adiamento; a forma do fork é recomendação, a confirmar antes do TM1)
- Data: 2026-12-21
- Marco: sem marco (só o TM0 pode seguir)
- Relacionados: 0025 (Playnite como único launcher), 0027 (assistente), 0033 (Sunrise DS), pilares P5, P7 e P12

## Contexto

O Playnite em tela cheia é a primeira tela que a pessoa vê na transmissão, e o visual dele não segue o Sunrise DS. O
João escolheu como base o **Solaris** (And360red, licença MIT, projeto ativo; conferido em 2026-12-21). A revisão 40
propôs um tema próprio derivado dele (itens TM0 a TM5). A mesma revisão apontou que o plano cresce mais rápido que a
validação com usuários reais.

## Decisão

1. **Adiado (João, 2026-12-20):** TM1 a TM5 esperam haver usuários. Só o **TM0** pode seguir: a conversa com o autor do
   Solaris sobre colaboração, fork e nome. Escrever a ele exige a autorização do João.
2. **Base:** Solaris. Não se cria um tema do zero.
3. **Forma recomendada, a confirmar pelo João antes do TM1:** fork em **repositório próprio**, com a licença MIT original,
   créditos, `Id` próprio no `theme.yaml` e nome distinto. Melhorias genéricas voltam ao Solaris por PR.
4. **O que este repositório pode receber quando o tema existir:** este ADR, o gerador que transforma os tokens do Sunrise
   DS em recursos do tema (TM2) e a oferta opcional no assistente (TM5). Nenhum XAML de tema entra aqui.
5. **Sempre opcional:** o app funciona com qualquer tema do Playnite e nunca troca o tema da pessoa sem ela pedir (P8).

## Alternativas consideradas

- **Tema dentro deste repositório:** mistura dois ciclos de versão e aumenta a CI do app.
- **Tema do zero:** muito trabalho para refazer o que o Solaris já entrega.
- **Só contribuir com o Solaris, sem fork:** possível; depende da conversa do TM0. O visual do Sunrise DS pode não
  interessar ao projeto original.
- **Começar já:** tira tempo das transições (P1) sem saber se alguém quer o tema.

## Consequências

- Até lá, o Playnite mantém o tema que a pessoa escolheu, e a diferença visual para o overlay é aceita.
- O Solaris continua podendo ser sugerido como opcional no guia e no assistente (E22), sem modificação.
- **U1-TM:** quando o tema existir, sincronizar com o Solaris a cada marco e quando a API de temas do Playnite mudar.
- **Revisão:** quando houver usuários de fora com relatos, ou se a conversa do TM0 mudar a base.
