# 0033. Sunrise DS v2 (linguagem Xbox Series) como padrão visual

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.2 (instalado na adaptação, PR A7)
- Relacionados: 0048 (testes de UI), 0060 (identidade visual), pilar P12

## Contexto

As telas atuais cresceram sem um padrão único: valores visuais soltos, foco pouco visível no overlay e telas novas
(assistente, saúde, resgate, cortina) a caminho.

## Decisão

- Toda UI segue a skill **`sunrise-ds`** (v2.3), na linguagem visual do Xbox Series (pilar **P12**).
- **Fonte única:** o protótipo do autor é gerado a partir dos arquivos da skill; o que aparece nele é o que a skill
  define.
- **`tokens/tokens.json` é a fonte da verdade:** XAML e C# só usam chaves dos dicionários de tema (`Color.*`, `Brush.*`,
  `Space.*`, `Radius.*`, `FontSize.*`, `Motion.*`); faltou chave, propõe-se no PR e atualiza-se o `tokens.json`.
- **Remodelação no 0.2 (E18 temas e controles base, E19 overlay) e telas novas no 0.3 (E20)**, em PRs **separados** das
  correções de comportamento. O marco 0.1 não muda visual.
- **Definição de pronto de qualquer PR de UI:** skill carregada e nenhum literal visual; temas claro e escuro com print
  dos dois no PR; contraste AA; foco no estilo Xbox; navegação por teclado e, no overlay, por controle; alinhamento
  (ícones e glifos centrados com o texto, diferença de até 2 px em zoom de 200%; cards alinhados; ações à direita);
  respiro da escala (página 48, card 32, entre blocos 24, linha de lista 16); estados normal, foco, desabilitado,
  carregando, vazio e erro; textos nos arquivos de idioma com os nomes Xbox dos botões.

## Alternativas consideradas

- **Fluent padrão do Windows:** não serve para a TV nem para o controle.
- **Remodelar junto com as correções:** mistura riscos e dificulta reverter.

## Consequências

- O `CLAUDE.md` tem a seção "Interface (UI)" e o pilar P12; o MAPA aponta a skill na área "App: telas e tema".
- `src/SunshineHelper.App/Themes/` só é trocado no E18.
