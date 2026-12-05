# Registro de quem passa pela frente (evidência do D-MUSICA-TELA)

- ID ou PR: F-5
- Versão: v0.1.0-preview.22
- Situação: passou o registro (2026-12-05, preview.22): a música voltou; evidência no app.log

**Antes:** prévia que inclui o F-5 instalada, Playnite em tela cheia com a música ligada, extensão 0.2.0.

1. [x] **Dado** um jogo aberto pelo Playnite, **quando** trocar resolução e HDR juntos pelo overlay e fechar o overlay, **então** a tela Log mostra as linhas `front trace after the change:` e `front trace after the overlay closed:`.
2. [ ] **Dado** o defeito repetido (a música voltou), **quando** esperar 10 segundos sem trocar de janela, anotar a hora e clicar em "Gerar pacote de diagnóstico", **então** o arquivo traz as duas linhas dessa hora.
3. [ ] **Dado** o mesmo teste sem a música voltar, **quando** olhar as linhas, **então** anotar que não voltou (também é resultado).
