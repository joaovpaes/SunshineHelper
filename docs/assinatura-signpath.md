# Inscrição na SignPath Foundation (SS0, ADR 0047)

Texto pronto para o formulário de assinatura gratuita. Exigências conferidas em 2026-12-05 em
<https://signpath.org/terms>. Os nomes dos campos vêm da planilha oficial do repositório do site deles
(`SignPath/fdn-website`, `OSSRequestForm-v4.xlsx`); a página <https://signpath.org/apply> pode mostrar nomes um pouco
diferentes ou menos campos. Preencha pelo sentido.

## Antes de enviar

- Confirme que a sua conta do GitHub tem **verificação em duas etapas** ligada (foto do perfil › **Settings** ›
  **Password and authentication**). A SignPath exige.
- **Expectativa honesta:** eles pedem "reputação verificável" para programas, e o projeto é novo (repositório de
  novembro de 2026, ainda sem estrelas nem forks). Podem recusar, sem recurso. Sem aprovação, o projeto segue sem
  assinatura.
- Se perguntarem sobre o nome: "Sunshine" é o nome de outro projeto. A descrição abaixo já diz que este é um
  complemento independente. Se pedirem um nome mais específico, não aceite nem troque na hora: é uma decisão nova.

## Campos

| Campo | O que preencher |
|---|---|
| Name | `SunshineHelper` |
| Handle | `SunshineHelper` |
| Type | `Program` |
| License | `MIT License, https://opensource.org/license/mit` |
| Repository URL | `https://github.com/joaovpaes/SunshineHelper` |
| Homepage URL | `https://github.com/joaovpaes/SunshineHelper` |
| Download URL | `https://github.com/joaovpaes/SunshineHelper/releases` |
| Privacy Policy URL | `https://github.com/joaovpaes/SunshineHelper#code-signing-policy` |
| Wikipedia URL | deixe vazio |
| Tagline | `Per-device display profiles for Sunshine game streaming on Windows` |
| Description | texto abaixo |
| Reputation | texto abaixo |
| User Full Name | o seu nome completo |
| User Email | o seu e-mail |
| Build System | `GitHub Actions` |
| Accept terms of use | leia os termos e, se concordar, digite `I hereby accept the terms of use` |

### Description

```text
SunshineHelper is an independent, open-source Windows tray app that complements the Sunshine game streaming host and
the Moonlight clients. When a stream starts, it applies the display settings chosen for the connecting device, and it
puts the PC back the way it was when the session ends. It also offers an on-screen overlay driven by the game
controller. It does not modify or redistribute Sunshine, Moonlight or any other third-party program.
```

### Reputation

```text
This is an early-stage project and we want to be upfront about it: the public repository was created in November 2026
and does not have significant stars, forks or download numbers yet. What can be verified today: the full source code
and history on GitHub under the MIT license; development through pull requests checked by GitHub Actions (build, tests,
CodeQL, secret scanning and vulnerable package checks); test releases built by GitHub Actions and published with
SHA256 checksums; documented design decisions (docs/adr), security policy (SECURITY.md) and uninstall instructions.
```

## Depois de enviar

- A resposta chega por e-mail. Não há prazo informado nas páginas conferidas.
- Aprovado: a assinatura na CI é o item **SS1** (C6, junto do A11). Recusado: registre no ADR 0047 e siga sem
  assinatura.
