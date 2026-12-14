# Mensagens ao usuário final (João, 2026-12-14)

Vale para todo erro e aviso que o usuário do app vê: tela, overlay, bandeja, cortina, notificação e menu do Playnite.
Principalmente os **erros previstos** (o driver recusa uma resolução, o RTSS está fechado, a tarefa não foi permitida).

**Regra:** uma pessoa leiga entende o que aconteceu só lendo a mensagem.

A mensagem diz, nesta ordem e em frases curtas:
1. **O que não deu certo**, com as palavras da tela ("resolução", não "módulo display").
2. **Por quê**, em linguagem comum ("o driver de vídeo não aceita 2000 x 1200").
3. **O que ficou valendo** ("continua em 2560 x 1440; o resto do perfil foi aplicado").
4. **O que fazer**, se houver o que fazer. Limitação conhecida: dizer que é um limite, não um defeito.

Nunca na mensagem: código de erro (`DISP_CHANGE_BADMODE`, `0x8007...`), nome interno (`'display'`, classe, função),
texto de exceção ou "veja o app.log". O detalhe técnico vai só para o log, com código de evento.

Todo texto vem dos arquivos de idioma (pt-BR e en). Nenhum texto de usuário escrito no código (P9).

**Como se confere:** item na auto-revisão das skills `sh-padroes-codigo` e `sunrise-ds`. O teste automático que procura
código técnico nas mensagens entra junto com a correção das mensagens atuais (ideia I27).
