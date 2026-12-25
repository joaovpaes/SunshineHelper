# Padrões · Sunrise DS v2.3

## Overlay pelo controle (no estilo do Guia do Xbox)
- Painel à **esquerda** (40% da largura, mín. 400 px), deslizando da esquerda, com `SurfaceOverlay` + desfoque 20 px.
- Ao abrir: o jogo é **congelado antes** de o painel aparecer (ADR 0029); fundo escurecido; chips "Jogo congelado" e
  "Playnite silenciado".
- Topo: **abas** com LB/RB nas pontas (Início, Perfis, Ajustes, Janelas, Atalhos). Abaixo: estado da transmissão,
  título da aba e chips.
- Lista vertical: ↑↓ move (circular), A executa, ←→ muda valores em Ajustes, X/Y ações secundárias, **B fecha o overlay**
  em qualquer aba (como o Guia).
- Início traz ações rápidas: Voltar ao Playnite e Fechar o jogo. A aba Problema (a última) traz Restaurar agora, Gerar relatório e Marcar problema.
- Acima das ações, o **cartão do jogo** (E27a, proposta aprovada em 2026-12-12): capa 3:4, nome, loja e há quanto tempo a
  transmissão está ligada; sem jogo, uma linha só. É informação: o foco não entra nele.
- Acima do cartão do jogo, só na 1ª abertura e só se algo falhou no começo da transmissão: o **aviso do começo** (PV10,
  contorno `Warn`). Até 10 linhas, com reticências: o painel não rola, e as ações nunca saem da tela.
- Rodapé fixo com glifos das ações válidas na aba (LB RB Abas, A, X, Y, B).
- Destrutivas (Fechar o jogo, Restaurar, Finalizar) pedem confirmação em modal: A confirma, B cancela.
- Texto mínimo 18 px; no máximo 6 itens visíveis.

## Transições sem Windows (cortina)
- O usuário nunca vê o desktop, a barra de tarefas ou um launcher surgindo: a **cortina de transição** cobre conectar,
  iniciar um jogo, fechar ou forçar o fechamento e o jogo cair sozinho.
- Gatilhos: início da sessão; aviso "jogo iniciando" da extensão do Playnite (antes de o Playnite sair da tela); aviso
  "jogo parou"; ação de fechar no overlay ou no combo View + Y.
- Conteúdo: cartão (capa do jogo ou do aparelho, ver "Cartões da cortina"), nome, origem (Steam, EA…), passos curtos
  ("Steam já aberta em segundo plano", "Aguardando a janela do jogo"). Nada de jargão técnico.
- Saída: só quando o destino (jogo ou Playnite) está à frente com foco confirmado; senão, após o limite de tempo, com
  aviso.
- Launcher pedindo atenção (atualização, login): aviso na própria cortina — **A** mostra o launcher (a cortina se recolhe
  e volta sozinha), **B** volta ao Playnite; esperar não pede botão (`transitions.curtainExit` desligado: B continua esperando).
  Nunca fechar janelas por conta própria.
- **Saída escrita (CE2):** cortina que passa de 15 s mostra no rodapé a mesma barra da tela 38, só com o **B**: "Voltar ao Playnite" ou, ao
  conectar, "Ver a tela". Uma barra por vez; a pergunta sobre o jogo toma o lugar dela. A cortina que volta
  depois da loja já vem com a saída.
- **Encerrar a sessão (CE3):** programa que não fecha ganha um passo próprio ("Fechando …") e, aos 15 s, a mesma barra: **A** "Encerrar agora",
  **B** "Ver a tela". A cortina só diz que acabou quando acabou: 15 s depois, "A transmissão não terminou", só com o **B**.

## Cartões da cortina (ADR 0060)
- Formato **3:4** (168 × 224 px no desenho de 1240 × 697 do protótipo, que escala com a altura da tela), cantos `LG`, sombra 3, véu escuro embaixo (de transparente a 72% preto)
  e título branco em 18 px: contraste mínimo 4,5:1 sobre qualquer imagem.
- **Cortina de jogo:** usa a primeira fonte que existir, nesta ordem: (1) capa do Playnite; (2) arte do launcher já
  baixada no PC; (3) ícone do programa do jogo sobre uma cor estável (sai do nome); (4) cartão gerado: iniciais sobre
  degradê estável. Nunca vazio e **nunca baixa imagem da internet**.
- **Cortina de conexão e de encerrar a sessão:** cartão do aparelho, definido no perfil: ícone Fluent sobre uma das 6 cores do DS, ou uma imagem
  escolhida pelo usuário. Título = nome do aparelho.
- Imagem pronta **antes** de a cortina aparecer; se passar de 150 ms, usar a fonte 4 e não trocar depois (sem piscar).
  Cópia reduzida (480 × 640 px, JPEG) em cache descartável.

## Editor de perfil
- Página própria dentro de Perfis (voltar: "Perfis"), com **abas**: Identificação · Cartão da cortina · Tela do PC ·
  Controle · Comportamento. À direita, a pré-visualização fixa "Como fica na cortina" (cartão, título, chips) e o botão
  "Ver a cortina": a cortina de conexão dos campos atuais (salvos ou não) em tela cheia; fecha com clique, Esc ou
  quando perde o foco, com o aviso "Clique ou Esc para fechar" no rodapé. Só tem linha o que o perfil fixa.
- Cabeçalho: Cancelar e **Salvar** (desabilitado até haver mudança válida) e o chip Warn "Alterações não salvas".
- Campo: rótulo à esquerda (150 px), controle à direita. Modos em controle segmentado (Seguir o cliente / Fixar / Não
  mexer); o campo de valor só aparece em "Fixar". Campo de texto: 40 px, fundo `SurfaceRaised`, contorno
  `ControlStroke`, foco com contorno de 3 px (`Focus`).
- Erro: mensagem `Danger` com ícone abaixo do campo, ponto vermelho na aba e callout "Falta acertar" ao lado; Salvar fica
  desabilitado.
- Duplicar e Excluir ficam na aba Identificação. Excluir pede confirmação e diz para onde os aparelhos vão; o último
  perfil não se exclui. Sair com mudanças pergunta "Descartar as alterações?".
- Texto: "Mudanças só valem depois de salvar."; ao salvar: "Perfil salvo · vale na próxima conexão".

## Assistente (smart wizard)
- 4 passos: Detectar → Propor → Aplicar → Verificar, mais tela de conclusão.
- Detectar é só leitura (dizer isso no rodapé). Propor mostra **antes → depois** e um callout do único UAC.
- Aplicar mostra a lista de passos com progresso; botão de avançar desabilitado até terminar.
- Verificar: teste curto com pergunta direta ("A tela mudou e voltou?") e caminho de ajuda se a resposta for não.

## Estados
| Estado | Padrão |
|---|---|
| Carregando | spinner 20 na linha + texto "Procurando…"; nunca tela vazia |
| Vazio | ícone grande em tint + frase do que fazer + ação primária |
| Erro corrigível | callout warn + botão "Corrigir" |
| Erro grave | callout danger + "Gerar relatório" |
| Sucesso | chip Ok; telas de conclusão com check grande em OkTint |

## Texto (microcopy)
- Português simples, frases curtas, voz ativa: "O RTSS está fechado. Sem ele, o limite de FPS não é aplicado."
- Botões com verbo: Restaurar, Corrigir, Abrir RTSS, Salvar no perfil.
- Unidades e formatos: 3840 × 2160; 60 FPS; 2 h 14 min; datas relativas (Ontem, Sábado).
- Nunca culpar o usuário; dizer o que acontece e o que fazer.
