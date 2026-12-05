# 0051. Pré-requisitos e plataforma (P14): hardware do Sunshine; Windows 11 x64 atual, sem legado; nada a mais; pré-requisitos no README e nas notas

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: adaptação
- Relacionados: 0028 (instalador autocontido), 0040 (notas), 0058 (driver opcional), pilar P14

## Contexto

Sem uma plataforma declarada, cada problema em Windows antigo vira código de compatibilidade que o autor não consegue
testar.

## Decisão

- **Sistema:** Windows 11 x64, versão e build mais recentes, que é o ambiente de desenvolvimento e teste do autor.
- **Sem legado:** Windows 10, builds antigas do Windows 11 e Arm64 não são suportados. Nada de código de compatibilidade;
  APIs do Windows 11 atual podem ser usadas.
- **Hardware:** o mínimo do Sunshine na versão aprovada (placa de vídeo, processador, memória e rede).
- **Nada a mais:** o runtime do .NET 10 vai dentro do instalador (publicação autocontida pelo Velopack); administrador
  só no pedido único da instalação, que as dependências já exigem; requisito a mais (hardware, driver) só em recurso
  **opcional e desligado**, explicado na tela e no README (exemplo: o driver do monitor virtual do 0.4).
- **Assistente e painel de saúde:** conferem os itens e dizem **quem exige** o que falta. Em Windows 10 ou numa build
  anterior do Windows 11, mostram "fora do ambiente suportado: atualize o Windows" e seguem sem bloquear; problemas
  nesse cenário não são corrigidos.
- **README:** tabela de pré-requisitos, conferida na documentação oficial a cada versão aprovada de dependência.
- **Notas de versão:** toda preview, candidata e estável traz **Pré-requisitos / Requirements**, em pt-BR e em inglês:
  Windows 11 x64 com a versão e a build deste PC (lidas do registro), hardware do Sunshine e as versões aprovadas das
  dependências. O `checar_publicacao.py` dá **FALTA** se a seção ou a build estiverem ausentes.
- **Testes:** a matriz da candidata (Q7) e o teste da semana usam o Windows 11 atualizado; a issue de teste registra a
  versão e a build.

## Alternativas consideradas

- **Suportar Windows 10:** fim de suporte da Microsoft; sem como testar.
- **Exigir runtime do .NET instalado:** requisito a mais para o usuário.

## Consequências

Pilar P14 no `CLAUDE.md`; `docs/regras/dependencias-e-plataforma.md` traz o detalhe.
