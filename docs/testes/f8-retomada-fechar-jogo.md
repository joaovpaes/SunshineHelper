# Retomada mantém o início da transmissão (fechar o jogo)

- ID ou PR: F-8
- Versão: —
- Situação: a automatizar
- Destino: S-ADB

**Antes:** perfil do tablet com "voltar ao desconectar" ligado (como no teste de 2026-12-06). Aparelho de teste: o tablet (AP4). Abra o `app.log` (`%LOCALAPPDATA%\SunshineHelper\logs\app.log`).

1. [ ] **Dado** uma transmissão nova pelo tablet, **quando** abrir um jogo pelo Playnite, desconectar o Moonlight (sem encerrar o app) e retomar, **então** o `app.log` diz `session-start`, motivo `resume`, e logo depois `resume of the same client: keeping when the stream began`.
2. [ ] **Quando** segurar o combo de fechar o jogo (View + Y), **então** o jogo fecha e o `app.log` **não** diz `it was open before the stream began`.
3. [ ] **Dado** um programa aberto no PC **antes** de iniciar a transmissão (por exemplo, o Bloco de Notas), **quando** ele estiver na frente e o combo for usado depois de uma retomada, **então** ele continua protegido (`open before the stream began`).
4. [ ] **Dado** uma transmissão encerrada pelo Moonlight (fechar o app no tablet), **quando** iniciar uma transmissão nova e usar o combo num jogo que ficou aberto da anterior, **então** ele é protegido como antes.

**Se algo falhar:** gere o pacote de diagnóstico (tela Log) e anote o passo que falhou.
