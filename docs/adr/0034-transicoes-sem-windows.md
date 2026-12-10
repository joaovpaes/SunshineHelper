# 0034. Transições sem Windows: cortina do app; Playnite e launchers configurados pelo app só durante a sessão, com reversão

- Status: planejada (só o registro; a decisão é tomada no marco 0.2)
- Data: —
- Marco: 0.2 (E12, E23 a E25)
- Relacionados: 0035 (extensão em C#), 0057 (launchers), 0050 (vários monitores), 0060 (cartões da cortina), P2, P8

## Contexto (seção 11.1 do plano da adaptação)

Hoje o Windows aparece ao conectar (troca de resolução e HDR), ao iniciar um jogo (o Playnite se minimiza e o launcher
surge com a barra de tarefas) e ao fechar (o jogo some antes de o Playnite voltar). **Princípio:** o usuário não
configura nada por jogo nem por launcher; o app faz tudo e desfaz no fim (P2, P8).

**Playnite por sessão (E12, pela extensão em C#):**

| Ajuste | Durante a sessão | No fim |
|---|---|---|
| Não minimizar ao iniciar o jogo (modo tela cheia) | desligado | valor original |
| Restaurar a janela ao fechar o jogo | ligado | valor original |
| Fechar os launchers ao fim de cada jogo | desligado | valor original |
| Música de fundo | silenciada | valor original |

- Avisos da extensão para o app: "jogo iniciando" (no clique em Jogar, antes de o Playnite sair da tela, com origem,
  pasta de instalação e capa), "início cancelado" e "jogo parou". O spike S2 confere no SDK os nomes das opções e se
  podem mudar com o Playnite aberto; o que não puder vira ajuste com o Playnite fechado, com backup.

**Cortina de transição (E23)**, componente da skill `sunrise-ds`:
- entra antes de qualquer janela mudar: início da sessão; "jogo iniciando"; fechar pelo overlay ou pelo combo View + Y;
  "jogo parou";
- sai só com o destino à frente e foco confirmado (cascata de foco do overlay); senão, após o limite de tempo, com aviso;
- enquanto ativa, janelas de launchers conhecidos que vierem à frente são minimizadas, nunca fechadas;
- launcher à frente por mais de alguns segundos (atualização, login): aviso; **A** mostra o launcher (a cortina volta
  sozinha), **B** continua esperando;
- jogo que não pega o foco sem o Playnite minimizar: registrar na matriz e, só para aquele jogo, deixar o Playnite
  minimizar, com a cortina cobrindo. Automático, sem configuração por jogo.

**Launchers silenciosos (E24; ADR 0057):** só o Steam abre em modo silencioso (`-silent`), uma vez, antes da escolha do
jogo; os previstos ficam desligados ("previsto, não testado"); o app Xbox só tem a cortina. Linha de log `launcher:`
com a origem do jogo e se uma janela de launcher ficou à frente. No fim, os launchers que o app abriu fecham de forma
graciosa e só depois de alguns minutos (sincronização de saves).

**Ambiente de sessão (E25)**, sem administrador e revertido pelo snapshot: barra de tarefas com ocultar automático;
janela de fundo preta do próprio app atrás de tudo (não troca o papel de parede, some se o app cair); Não perturbe
(sem jeito oficial: estudo prático no E25).

## Decisão

A registrar no marco 0.2, depois dos spikes S1, S2 e S3.

### Nota do spike S1 (2026-12-09)
Cortina × JR1 a JR4 feito pelo teste automatizado no AP4 (`docs/plano/s1-resultado.md`): nenhum dos 4 usa tela cheia
exclusiva (só sem borda); a cortina sem ativação e sem clique nunca tomou o foco (755 amostras) e o jogo chegou à frente;
JR3 e JR4 mostram janelas de launcher à frente por vários segundos, que a cortina deve cobrir minimizando-as. Pendente:
se a cortina aparece no vídeo do Moonlight (E23).

### Nota do spike S2 (2026-12-10): opções do Playnite 10.67 (lido do SDK e do `Playnite.dll` instalado)

| Ajuste do plano | Onde existe no Playnite | Pelo SDK público? |
|---|---|---|
| Música de fundo | `IFullscreenSettingsAPI.IsMusicMuted` (leitura e escrita) | **Sim** |
| Não minimizar ao iniciar o jogo | `FullscreenSettings.MinimizeAfterGameStartup` (`fullscreenConfig.json`) | **Não**: só na classe pública `Playnite.FullscreenSettings`, com escrita |
| Restaurar a janela ao fechar o jogo | `PlayniteSettings.AfterGameClose` (`config.json`): `None`=0, `Restore`=1, `RestoreOnlyFromUI`=2, `Exit`=3 | **Não**: só em `Playnite.PlayniteSettings` |
| Fechar os launchers ao fim do jogo | `PlayniteSettings.ClientAutoShutdown` (`ShutdownClients`, `GraceTimeout`, `MinimalSessionTime`, `ShutdownPlugins`) | **Não** |

- `IPlayniteSettingsAPI` (o que a extensão recebe) só tem **leitura** dessas opções; as classes concretas são públicas,
  então a extensão em C# alcança o objeto vivo por conversão de tipo (`PlayniteApi.ApplicationSettings as PlayniteSettings`,
  `.Fullscreen`). Sem o SDK, não há caminho oficial além do arquivo com o Playnite fechado.
- **Ainda sem prova no PC:** se mudar a propriedade com o Playnite aberto vale já no próximo jogo (esperado: o Playnite
  lê a opção no evento de início e de fim do jogo) e se o Playnite regrava o valor original ao sair. Isso é o primeiro
  teste do E12; se falhar, vale a alternativa do plano (ajuste com o Playnite fechado, com backup).
- Risco aceito (P5): conversão para tipo interno amarra a extensão à versão do Playnite; E12 confere a versão em
  tempo de execução e, se o tipo mudar, não mexe em nada e registra no log.

## Alternativas consideradas

A registrar no marco 0.2.

## Consequências

Critério de saída do 0.2: conectar, iniciar e fechar cada um dos 4 jogos de referência (JR1 a JR4) 10 vezes sem o
Windows aparecer.
