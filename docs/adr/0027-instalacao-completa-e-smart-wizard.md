# 0027. Instalação completa e smart wizard (dependências, apps do Sunshine, Playnite, modo resgate)

- Status: planejada (só o registro; a decisão é tomada no marco 0.3)
- Data: —
- Marco: 0.3 (E21, E22, E13)
- Relacionados: 0028 (Velopack), 0041 (dependências), 0024 (RTSS), 0042 (ViGEmBus), 0058 (monitor virtual), P4, P8

## Contexto (seção 11 do plano da adaptação)

A instalação mais o smart wizard devem formar uma solução **completa**: o usuário não configura praticamente nada.

- **Onde acontece:** o Velopack não mostra telas, então o assistente abre logo após instalar. Passos: Detectar →
  **Componentes** → Propor → Aplicar → Verificar → Conclusão.
- **Dependências:** winget com ID exato e modo silencioso; sem winget, download oficial com SHA-256 fixado numa lista
  de versões aprovadas.

| Componente | Nível | winget / origem | Licença |
|---|---|---|---|
| Sunshine (oficial, só estável) | obrigatório | `LizardByte.Sunshine` (conferir o pacote no S5: o instalador virou `.msi` e o repositório agora é `SunshineStream/Sunshine`) | GPL-3.0 |
| Playnite | obrigatório | `Playnite.Playnite` | MIT |
| ViGEmBus (o overlay depende dele) | obrigatório | `ViGEm.ViGEmBus` | BSD-3 (projeto encerrado) |
| Extensão SunshineHelper para o Playnite | obrigatório | pacote do app | MIT |
| RTSS | recomendado (marcado) | `Guru3D.RTSS` | freeware fechado (ADR 0024) |
| Tema Solaris (tela cheia do Playnite) | recomendado (marcado) | release de And360red/Solaris | MIT |
| Monitor virtual | opcional (desmarcado) | driver existente escolhido no S9 (ADR 0058), versão estável com SHA-256 fixado; sem aprovação do S9, o item não aparece | conforme o driver aprovado |
| Jogos do Playnite no Moonlight | opcional | criado pela extensão | — |

- **Um único UAC:** Sunshine, ViGEmBus e RTSS no setup elevado temporário; o Playnite instala por usuário.
- **Apps do Sunshine** (`apps.json` com cópia de segurança, sem apagar os do usuário e sem duplicar): Playnite (tela
  cheia, `Playnite.FullscreenApp.exe --hidesplashscreen`), SunshineHelper Resgate (`SunshineHelper.exe --rescue`),
  Desktop mantido e, opcional, um app por jogo via `playnite://playnite/start/<id>`. Os Prep Commands do Trigger
  continuam globais.
- **Playnite na instalação (permanente):** extensão instalada, tela cheia preparada para o controle e Solaris aplicado se
  escolhido (com outro tema em uso, o assistente pergunta antes). Guia de melhor experiência na conclusão, só com o que
  o app não faz sozinho (conectar bibliotecas, baixar capas e metadados).
- **Modo resgate (E13):** encerra só o processo travado do app e assume; retoma o que estiver congelado; restaura o
  snapshot e os monitores; fecha o jogo travado, se o usuário pedir; reabre o Playnite e o RTSS; mostra uma tela
  navegável pelo controle com o estado de cada passo e "Gerar relatório". Nenhum privilégio novo.
- **Critério de saída do 0.3:** um PC sem Playnite, sem ViGEmBus e sem configuração fica pronto em menos de 15 min, sem
  editar arquivos, com Playnite e Resgate no Moonlight e todas as telas no Sunrise DS.

## Decisão

A registrar no marco 0.3, com o resultado do spike S5. Até lá, o contexto acima é o plano.

## Alternativas consideradas

A registrar no marco 0.3.

## Consequências

Itens E21, E22 e E13 no ROADMAP (marco 0.3), dependentes do S5 e do ADR 0028.

## Adendo (2026-12-08, decisão do João): monitor virtual na tabela e princípios do assistente

**Monitor virtual na tabela de dependências:** a linha "Monitor virtual | opcional (desmarcado)" passa a ser lida como
**escolha do usuário, implantada sem prioridade**, depois da experiência sólida com monitor físico + RTSS (ADR 0026,
adendo de 2026-12-08; ADR 0058, C1 inalterada: desmarcado de fábrica).

**Princípios do assistente de configuração (marco 0.3):**
1. **Ler antes de escrever.**
2. **Mudar o mínimo:** só os `dd_*` e os comandos do Trigger; encoder, bitrate e rede ficam como o usuário deixou.
3. **Mostrar a diferença antes de aplicar.**
4. **Cópia de segurança e desfazer**, inclusive ao desinstalar.

Vale para o `sunshine.conf` e para o `apps.json`.

**Importação de configuração de derivados (Apollo, Vibepollo): a validar com usuários.** Por **tradução com relatório**:
- importar ajustes de encoder, bitrate, rede e apps (sem duplicar);
- **não** importar tela, resolução e HDR;
- listar e ignorar as chaves que só o fork tem;
- marcar para revisão os comandos de preparação que chamem ferramentas do fork;
- **nunca** importar pareamento, credenciais nem o arquivo de estado.

Só lê arquivos, então é testável com arquivos de exemplo. **Antes de qualquer código: estudo de formatos, sem código.**

**Anotação:** o João precisou ajustar um valor do Sunshine em placa AMD e não lembra qual; vai abrir o `sunshine.conf`
para identificar. O valor **ainda não está registrado** e não deve ser inventado.
