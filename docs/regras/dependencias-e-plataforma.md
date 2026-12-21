# Dependências e plataforma (ADRs 0041, 0049 e 0051; pilares P6 e P14)

Abra este arquivo antes de sugerir, instalar ou integrar qualquer dependência, ao falar de pré-requisitos ou de versão do
Windows, e quando o ambiente do Claude (plugins e MCP) for assunto.

## Dependências (ADR 0041)
- Host = Sunshine oficial (`SunshineStream/Sunshine`). Nunca sugerir, instalar nem integrar forks (Apollo, Vibepollo,
  Artemis etc.), nem nightly, beta ou pré-versão de nenhuma dependência. Exceção só com ADR.
- Cada dependência faz uma parte; monitor, resolução e HDR são do SunshineHelper (opções `dd_*` do Sunshine
  desligadas).
- Nada pago nem de código fechado novo (RTSS é a exceção já registrada).
- **Exceção registrada: monitor virtual (ADR 0058).** Driver existente, opcional e desligado de fábrica, fora do repositório,
  só versão estável com SHA-256 fixado, certificado auto-assinado só com consentimento, reserva testada, E35 antes. Só ele.

## Pré-requisitos e plataforma (P14, ADR 0051)
- **Sistema:** só Windows 11 x64 na versão e build mais recentes, que é onde o app é desenvolvido e testado. Windows
  10, builds antigas do 11 e Arm64 estão **fora do escopo**: não escreva código de compatibilidade para eles e pode usar
  APIs do Windows 11 atual. Leia a versão deste PC em `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion`
  (`DisplayVersion`, `CurrentBuild`, `UBR`).
- **Hardware:** o que o Sunshine exige na versão aprovada. Nada a mais.
- Nunca propor runtime instalado à parte, driver, hardware ou ajuste manual além disso. Se a tarefa exigir, pare e use
  o protocolo de escalada. Requisito a mais só em recurso opcional e desligado (ADR 0051).
- O README mantém a tabela de pré-requisitos com a coluna "quem exige"; ao aprovar versão nova de uma dependência,
  confira a documentação oficial e atualize a tabela no mesmo PR.
- **Toda versão publicada** (preview, candidata e estável) tem a seção **Pré-requisitos / Requirements** nas notas,
  com o Windows deste PC (versão e build) e o hardware do Sunshine (modelo na skill `sh-notas-release`).

## Ambiente do Claude (ADR 0049)
- No início de toda sessão, o hook roda `python tools/conferir_ambiente.py`. Se aparecer **FALTA** ou **EVITAR**,
  avise o usuário na primeira resposta, em modo professor, com o passo a passo de instalação ou remoção (onde
  clicar, o que vai aparecer, "deu certo se…"). Não instale nem remova nada sozinho: peça ao usuário.
- Recomendados:
  - plugins `dotnet`, `dotnet-diag` e `dotnet-advanced` (marketplace `dotnet/skills`), a partir do C1 (o analisador de C# do `dotnet` é pré-versão: exceção no adendo do ADR 0049);
  - MCP Microsoft Learn, a partir do C2.
- `NÃO VERIFICADO · sem acesso ao comando claude` não é FALTA: o usuário usa o VS Code e o comando `claude` não está no
  PATH (a extensão traz uma cópia própria, sem o comando). Não cobre plugin nem MCP por isso: peça a instalação do
  Claude Code CLI antes do ciclo C1 (o passo a passo está no Manual Operativo dele).
- Não recomendar outros plugins ou MCPs. Ideia nova vai para `docs/progresso/ideias.log` (seção "Ideias" de `docs/regras/git-e-releases.md`).
