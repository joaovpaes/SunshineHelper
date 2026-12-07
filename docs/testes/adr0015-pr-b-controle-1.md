# Leitor do controle (XInput): combo no log

- ID ou PR: PR B do ADR 0015
- Versão: —
- Situação: arquivado
- Destino: lógica do leitor coberta por teste; o controle físico vai ao uso do dia a dia

**Antes:** no Sunshine, `gamepad` em `x360` (controle virtual estilo PlayStation não é visto pelo XInput). App fechado; no `settings.json`, antes da última chave (com vírgula depois da seção anterior): `"controller": { "closeGame": { "enabled": true } }`. O combo só aparece como linha no `app.log` (aba **Log**).

1. [ ] **Dado** o app aberto **sem transmitir**, **quando** segurar Select + Y por 10 s num controle do PC, **então** nada aparece no `app.log`.
2. [ ] **Dado** uma transmissão pelo Moonlight, **quando** ela começar, **então** o log mostra `watching the controllers for 1 combo(s): closeGame` e `controller 0 connected (Xbox-style, read by XInput)` (o número pode ser outro).
3. [ ] **Dado** a transmissão, **quando** segurar Select + Y por 5 s e continuar mais 10 s, **então** há **uma** só linha `combo 'closeGame' fired on controller 0 (held 5000 ms)`.
4. [ ] **Dado** o combo já disparado, **quando** soltar tudo e segurar de novo por 5 s, **então** aparece outra linha.
5. [ ] **Dado** Select + Y segurados, **quando** apertar X antes dos 5 s, **então** não dispara; soltando o X e segurando certo por 5 s, dispara.
