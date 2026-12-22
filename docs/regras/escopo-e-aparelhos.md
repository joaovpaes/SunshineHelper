# Escopo, aparelhos, jogos, controles, launchers e monitores (ADRs 0050, 0052, 0053 e 0057)

Abra este arquivo antes de propor qualquer coisa que configure jogos ou aparelhos, ao mexer nos textos do limite declarado,
ao registrar resultado de teste por aparelho, jogo, controle ou launcher, e ao tocar em monitores.

## Limite declarado: ajuste por jogo e por aparelho (ADR 0052)
- O SunshineHelper cuida do **PC e da sessão** (tela, HDR, limite de FPS pelo RTSS, monitores, controle, overlay,
  recuperação). **Não** configura jogos, **não** descobre o "melhor ajuste" por jogo ou aparelho e **não** edita arquivos
  de configuração de jogos. Cada jogo, PC, aparelho, Moonlight e Sunshine pede configuração e teste do usuário
  (resolução e qualidade do jogo, geração de quadros, HDR do jogo, áudio, bitrate etc.).
- É um **limite aceito pelo autor**, não uma pendência: resolver exigiria um esforço de engenharia que o projeto não vai
  assumir. Nunca implementar, planejar nem sugerir perfis por jogo, "otimização automática", leitura ou edição de
  configuração de jogos, nem um banco de "melhores ajustes". Se surgir a ideia, registre em `docs/progresso/ideias.log` como
  **fora-do-escopo (ADR 0052)** e siga.
- O critério de aceite de qualquer item do plano **nunca** depende de "ficar bom em um jogo específico": só de aplicar o
  que o perfil diz e desfazer depois.
- O limite precisa estar **visível**: README (en e pt, seção "O que faz e o que não faz"), `docs/ajuste-por-jogo.md`,
  assistente (Detectar e Conclusão), tela Geral, tela Perfis e notas de versão (linha "Limites conhecidos"). Ao mexer
  nesses textos, mantenha o sentido e o texto já publicado nesses arquivos.
- No escopo, e o que ajuda o usuário a ajustar: perfil por aparelho (resolução, HDR, limite de FPS, monitores), overlay ›
  Ajustes (muda ao vivo; X salva no perfil) e o guia.

## Aparelhos de referência (ADR 0053)
- O autor tem 6 aparelhos (AP1 a AP6, em `docs/matriz-dispositivos.md`); só o AP4 é de teste, os outros são uso do dia a dia. **Nunca assuma** o que está "a
  confirmar" na matriz (modelo do tablet, geração do Fire TV Stick, qual controle em cada aparelho exceto o celular, satélite e banda de
  cada aparelho, versão do cliente): pergunte ou deixe como está.
- **Quando testar onde (adendo 2 do ADR 0053, 2026-12-06):** todo teste, em qualquer fase e na candidata, é **só no AP4**
  (tablet Redmi). AP1, AP2, AP3, AP5 e AP6 são **uso do dia a dia**: nunca peça teste neles, nem como caixa, nem em cartão,
  nem como portão. O que o autor notar no uso entra na matriz ou numa issue de problema, marcado "uso do dia a dia".
- A causa do atraso e da oscilação no AP5 e no AP6 **não está confirmada**: escreva "observado pelo autor", nunca como
  fato. Não proponha ajuste automático por aparelho (ADR 0052).
- Um problema só é do app se o mesmo aparelho, jogo e lugar ficam **melhores sem o SunshineHelper**; igual com e sem o app
  é limite do aparelho, do cliente, da rede ou do jogo. Registre na matriz com a versão do cliente.
- O Moonlight Xbox (AP1) é da comunidade: testado e usado, **sem promessa de suporte**. A política de forks do ADR 0041
  vale para o que o app instala no PC, não para o cliente.
- Toda preview e candidata lista, nas notas, os **aparelhos testados** (o AP4) e, à parte, o que foi só **uso do dia a dia**.

## Jogos e controles de referência (T7; ADR 0053)
- **Jogos.** Use **só o ID e a categoria**. **Não escreva o nome dos jogos** em arquivo, issue, PR ou nota do repositório;
  se precisar saber qual é qual, pergunte ao usuário.
  | ID | Categoria |
  |---|---|
  | JR1 | Sem launcher (só no Playnite), usuário normal |
  | JR2 | Sem launcher (só no Playnite), **administrador** |
  | JR3 | Loja da Microsoft (Xbox Play Anywhere), usuário normal |
  | JR4 | Steam, usuário normal |
- **Lacunas.** Nenhum dos quatro usa anticheat (confirmado pelo autor). **Anticheat e multiplayer online estão adiados**
  (ADR 0057): sem teste e sem declaração de suporte; mantenha a proteção que já existe ("nunca congelar anticheat
  conhecido"; aviso "jogo não pausado").
- **Launchers (ADR 0057).** **Testados: Steam e app Xbox.** **Previstos, não testados: GOG Galaxy, EA app, Ubisoft Connect,
  Epic, Battle.net, Riot Client, REDlauncher, Rockstar Games Launcher, Amazon Games, itch.io e HoYoPlay**, pelo modelo de previsão (`docs/matriz-launchers.md`, criado no S3). A abertura silenciosa de
  launcher liga por padrão **só no Steam**; os previstos ficam desligados e etiquetados. **Nunca escreva "suportado"**
  para um previsto.
- **Controles.** Xbox Series (3), Xbox Elite Series 2 (1) e GameSir X5 Lite (para o celular, AP2). Não há controle
  PlayStation: giroscópio e touchpad do modo DualShock 4 (E34) ficam **não testados**.
- **GameSir e "View + Y".** O combo de fechar o jogo dispara um recurso do próprio controle. A contramedida **já existe e o
  autor já a testou**: trocar o combo **por perfil** (ADR 0020). Não proponha código novo; vale também para conflito com
  o Menu rápido do Moonlight Xbox.
- **Linha de base (03/12/2026).** A versão atual **atende melhor** que a solução anterior do autor, **mas os defeitos de
  overlay continuam, às vezes: o jogo nem sempre pausa, o Playnite recebe comandos com o overlay aberto e a música do
  Playnite não volta**. Q2, Q3 e Q4 seguem **P0 do 0.1**; nada sai do plano. Sem números: a bateria (BT-A, passos 3 e 4)
  e o Q0 medem.

## Monitores (ADR 0050)
- Resolução, HDR e FPS miram o **monitor de transmissão** (ID estável), não o principal. Mudança de topologia só
  temporária (sem gravar no Windows) e sempre pelo snapshot. A taxa de atualização nunca muda.
- O perfil de monitores (Exclusivo, Principal ou Preservar) é sempre escolha do usuário: nunca pré-marcar.
- **Monitor virtual (ADR 0058):** **sem adaptador HDMI** nem outro hardware; só driver existente, escolhido no S9, e só com
  as condições C1 a C8 do ADR 0058 (C1 opcional e desligado; C2 fora do repositório, com SHA-256; C3 só estável; C4 consentimento do certificado; C5 licença aberta; C6 reserva; C7 E35 antes; C8 só o monitor virtual). Nunca instalar driver antes do S9 e do meu "pode seguir".
