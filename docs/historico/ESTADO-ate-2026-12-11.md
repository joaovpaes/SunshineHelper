# Estado até 2026-12-11 (seção Agora antes da limpeza pós-v0.1)

## Agora (como estava)
- Marco: 0.2 · Transições (ROADMAP); o 0.1 fechou com a `v0.1.0`
- Ciclo (decisão do João, 2026-12-10, opção D): **design primeiro**. Ordem: UX-S1 (feito, #383: o runner desenha as telas fora da tela, igual toda vez, 6 testes) → S2 e S1 → E37 (referências das telas de hoje) → E18 (revisão do protótipo e da ADR 0060 pelo João antes; tela-piloto Geral, depois as outras, uma por PR; editor de perfil com abas em PR próprio). Overlay (E19) e cortina ficam para o ciclo seguinte; S3 e S8 antes do Bloco B
- E18a a E18e feitos (#387 a #391, mesclados): cartões e controles Sunrise DS nas telas Geral, Painel, Perfis, Dispositivos e Controle; detalhe de S1, S2 e E37 em `docs/historico/ESTADO-ate-2026-12-10.md`. Pendente no E18: 2 exceções de contraste do L1; textos dizem Select/Start (nomes Xbox: View/Menu)
- **Decisão do João (2026-12-10):** o PDF do protótipo é o objetivo, sem inferir design (regra em CLAUDE.md, Interface). Comparação: `docs/plano/briefings/comparacao/` (local)
- E18f feito (#392, mesclado): menu, cabeçalho e tela Controle iguais ao protótipo; o que o PDF não mostra foi para "Mais opções" (decisão A do João)
- E18g feito (#393, mesclado): tela Atalhos; clicar na linha abre o editor (decisão A do João)
- E18h feito (#394, mesclado): tela Dispositivos; linha abre o perfil; sem perfil tem "Criar perfil" (decisão A do João). E18i (ramo `ui/e18i-aparelhos-resolucao`): resolução e HDR da última conexão na linha (adendo ao ADR 0014); som e pareados são ideias I17 e I18. E18j (#396): tela Geral como no protótipo (decisão A do João, aprovação visual dada); resto em "Mais opções". **Próximo:** E18k, Tema (Sistema, Claro, Escuro) na Geral; depois Log, Painel e Perfis, uma por PR, perguntando o que o PDF não responder. Para depois: botão do Log, editar exceções e item Saúde (0.3). **Só depois da interface completa (pedido do João, 2026-12-11):** I19 cortina desativável, I20 Playnite "minimizar após iniciar" desmarcado por padrão, e o defeito D-OVERLAY-PLAYNITE-ENTRADA (Playnite segue recebendo o controle com o overlay aberto; primeiro teste automatizado que reproduza, sem inferir)
- Teste instável no CI desde o #386: `OverlayRenderingTests.An_overlay_screen_draws_the_same_picture_twice...` (2 desenhos diferem às vezes, só no runner; causa desconhecida). Ao falhar, o log diz tela e pixels: ler `pixels differ`
- Decisões que valem: ciclo fecha por objetivo (ADR 0055); nenhuma versão espera uso, só o teste livre de 15 min do João no AP4 (ADR 0040)
- Na estável, 6 interruptores vêm ligados (`OnByDefault` no `FeatureCatalog`); `diagnostics.markProblem` fica desligado
- Bloqueios: nenhum. Visão e objetivos: ADR 0065
- Ideia I16 (João, 2026-12-10): configurar a frequência (Hz) do monitor no perfil; só depois de todo o marco 0.2, pode vir antes do instalador (E4). Pede adendo aos ADRs 0050 e 0024 antes do código
- Pendências: `baseline.json` do PF4 (artefato `microbenchmarks` do `semanal.yml`) · D-CI-START-SEM-RESPOSTA e D-DIAG-SETTINGS-BOM (`problemas.log`)

