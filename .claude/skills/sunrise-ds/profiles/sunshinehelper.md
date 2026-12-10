# Perfil · SunshineHelper

- **Produto:** companheiro do Sunshine/Moonlight para uma experiência de console em nuvem pessoal.
- **Tom:** direto, calmo e confiável, como a interface de um console. O app tranquiliza: "o PC volta ao normal no fim".
- **Linguagem visual:** a do **Xbox Series** (dashboard e Guia): blocos de cantos discretos, verde Xbox para ação,
  foco com contorno sólido, Bahnschrift + Segoe UI, glifos do controle Xbox. Base anterior: temas claro/escuro sobre
  tokens compartilhados (case GROH, Behance).
- **Marca:** sol nascente (disco + 5 raios arredondados) branco sobre bloco verde (#107C10, cantos de 22%). Não usar o
  logotipo do Xbox (marca registrada).
- **Ícone do aplicativo (ADR 0060):** a mesma marca, com desenho óptico por tamanho: 64 px ou mais, 5 raios e gradiente
  suave (#169416 a #0B5E0B); 28 a 63 px, chapado; 20 a 27 px, chapado com disco maior; 16 a 19 px, 3 raios. Arquivos:
  `Assets/app.ico` (16, 20, 24, 32, 40, 48, 64, 96, 128 e 256 px, PNG dentro do ICO) e `Assets/tray-normal.ico`,
  `tray-transmitindo.ico`, `tray-atencao.ico` e `tray-erro.ico` (16, 20, 24 e 32 px). Fonte: `docs/marca/`.
- **Bandeja:** quatro estados, com selo no canto inferior direito e anel #0F0F10: normal (sem selo), transmitindo (Ok,
  play), atenção (Warn, !) e erro (Danger, ×).
- **Na interface:** a marca da barra lateral e da cortina usa a mesma geometria do ícone (cantos de 22%); nunca desenhar
  outra versão. **Não fazer:** sol sem o bloco, outra cor de bloco, texto ou logotipo do Xbox sobre o ícone.
- **Superfícies:** cortina de transição (conectar, iniciar e fechar jogos); janela do app (Painel, Perfis e o editor de
  perfil, Dispositivos, Controle, Atalhos, Saúde, Geral, Log), overlay pelo
  controle, assistente de primeira execução, aviso do combo de fechar o jogo.
- **Vocabulário fixo:** transmissão, perfil, aparelho, overlay, congelar, restaurar, Playnite, RTSS, monitor virtual,
  "Seguir o cliente / Fixar / Não mexer"; nomes de botões Xbox: View, Menu, LS, RS, LB, RB.
- **Estados próprios:** Transmitindo (Info + ponto vivo), Jogo congelado (Frozen), Playnite silenciado (neutro),
  Restaurado (Ok), Administrador (Warn), Launcher / Aberto antes (neutro).
- **Referência visual:** PDF de telas do autor, `C:\Projetos\plano\SunshineHelper_Telas_Prototipo.pdf` (fora do repositório). É o objetivo: conferir a tela nele antes de desenhar; não inferir design, perguntar.
