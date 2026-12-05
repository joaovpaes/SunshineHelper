# Reaproveitar o Sunrise DS em projeto novo

1. Copie a pasta `sunrise-ds/` para `.claude/skills/` do projeto novo.
2. Mantenha `references/foundations.md`, `components.md` e `patterns.md` (núcleo) sem mudanças de estrutura.
3. Crie `profiles/<produto>.md` com: público, tom de voz, telas principais, vocabulário, ícones específicos e padrões
   próprios. Apague o perfil do SunshineHelper.
4. Para outra identidade, troque só os primitivos de cor em `tokens/tokens.json` (por exemplo o âmbar `Sol` por outro
   tom), confira o contraste AA e regenere `tokens.css` e `*.xaml`.
5. Atualize a tabela "Quando carregar o quê" do `SKILL.md` para apontar o novo perfil.
6. Versão: SemVer no `tokens.json` (`$version`); mudança de valor = minor; remoção ou renomeação = major.

Plataformas: `tokens.css` + `web/sunrise.css` servem web e protótipos (o protótipo é gerado deles); `*.xaml` serve WPF. Para outra plataforma, gere a partir do
`tokens.json` (formato Design Tokens da W3C).
