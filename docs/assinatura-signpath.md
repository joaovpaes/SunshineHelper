# Inscrição na SignPath Foundation (SS0, ADR 0047)

Texto pronto para o formulário de <https://signpath.org/apply>, na ordem em que os campos aparecem (conferido pelo autor
em 2026-12-05). Exigências: <https://signpath.org/terms>. Campo com `*` é obrigatório.

## Antes de enviar

- Confirme que a sua conta do GitHub tem **verificação em duas etapas** ligada (foto do perfil › **Settings** ›
  **Password and authentication**). A SignPath exige.
- **Expectativa honesta:** o campo **Reputation** pede prova de que o projeto é muito usado ou confiável, e o projeto é
  novo (repositório de novembro de 2026, sem estrelas nem forks, pouquíssimos downloads). Podem recusar. Sem aprovação,
  o projeto segue sem assinatura.
- Se pedirem um nome mais específico (porque "Sunshine" é o nome de outro projeto), não troque na hora: é uma decisão
  nova.

## Campos

| Campo | O que preencher |
|---|---|
| Project Name* | `SunshineHelper` |
| Repository URL* | `https://github.com/joaovpaes/SunshineHelper` |
| Homepage URL* | `https://github.com/joaovpaes/SunshineHelper` |
| Download URL | **deixe vazio**: a página indicada precisa citar a SignPath, e a de Releases ainda não cita; a página principal cita e leva às Releases |
| Privacy Policy URL | `https://github.com/joaovpaes/SunshineHelper#code-signing-policy` |
| Wikipedia URL | deixe vazio |
| Tagline* | `Per-device display profiles for Sunshine game streaming on Windows` |
| Category* | na lista, a opção mais próxima de jogos ou utilitário de área de trabalho (*gaming*, *desktop*, *utilities*) |
| Description* | texto abaixo |
| Reputation* | texto abaixo |
| Maintainer Type | a opção de pessoa só (*individual*) |
| Build System* | `GitHub Actions` |
| First Name* | o seu primeiro nome |
| Last Name* | o seu sobrenome |
| Email* | o seu e-mail |
| Company Name | deixe vazio |
| Primary Discovery Channel* | a verdade; se foi nesta conversa, a opção de assistente de IA (ou *Other*) |
| Please specify the exact source | opcional; no mesmo caso: `Claude (AI assistant)` |

### Description

```text
SunshineHelper is an independent, open-source Windows tray app that complements the Sunshine game streaming host and
the Moonlight clients. When a stream starts, it applies the display settings chosen for the connecting device, and it
puts the PC back the way it was when the session ends. It also offers an on-screen overlay driven by the game
controller. It does not modify or redistribute Sunshine, Moonlight or any other third-party program.
```

### Reputation

```text
This is an early-stage project and we want to be upfront about it: it is not widely used yet. The public repository
was created in November 2026 and has no significant stars, forks or download numbers. What can be verified today:
- Full source code and history under the MIT license: https://github.com/joaovpaes/SunshineHelper
- Activity through pull requests: https://github.com/joaovpaes/SunshineHelper/pulls?q=is%3Apr
- Every change is checked by GitHub Actions (build, tests, CodeQL, secret scanning, vulnerable packages):
  https://github.com/joaovpaes/SunshineHelper/actions
- Test releases built by GitHub Actions, with SHA256 checksums: https://github.com/joaovpaes/SunshineHelper/releases
- Documented design decisions (docs/adr), security policy (SECURITY.md) and uninstall instructions.
```

## Caixas no fim do formulário

| Caixa | Marcar? |
|---|---|
| I have read and agree to the SignPath Foundation Code of Conduct…* | sim, **depois de ler** (o link está nos termos) |
| I agree to receive other communications from SignPath | opcional (propaganda); pode deixar desmarcada |
| I agree to allow SignPath to store and process my personal data* | sim, se concordar; sem ela o formulário não é enviado |

## Depois de enviar

- A resposta chega por e-mail. Não há prazo informado nas páginas conferidas.
- Aprovado: a assinatura na CI é o item **SS1** (C6, junto do A11). Recusado: registre no ADR 0047 e siga sem
  assinatura.
