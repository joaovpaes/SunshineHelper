# Checklist de regressão de 15 minutos (AP4)

Não é roteiro de PR: é a **passada final** no tablet (AP4) antes de promover uma versão (portão da candidata, Q7c).
Cabe em 15 minutos, na ordem de execução. Começa pelo que impede jogar; termina conferindo que nada quebrou.
O que a CI já prova não está aqui; o que só se percebe usando está em [uso-do-dia-a-dia.md](uso-do-dia-a-dia.md).

**Antes:** versão a testar instalada no PC (anote qual); Moonlight do AP4 pareado; `app.log` aberto
(`%LOCALAPPDATA%\SunshineHelper\logs\app.log`). Jogos só por categoria (JR1 a JR4). Fluxo do tablet:
`tools/tablet_adb.ps1` (S-ADB). Cada item: marque a caixa ou anote o que falhou e a gravidade (`bloqueante`,
`importante`, `menor`).

## Do que impede jogar (até ~10 min)

1. [ ] **Abrir (2 min)** · app da bandeja abre sem erro, os perfis continuam e o aviso de versão confere (PR J1, M25).
2. [ ] **Transmitir com perfil (2 min)** · transmissão pelo AP4 inicia, o PC muda para o perfil do AP4 (resolução, HDR, FPS) e o jogo abre pelo Playnite (JR1) (PR 5a, 5b, 6, 11b).
3. [ ] **Overlay (2 min)** · combo abre o overlay na frente do jogo, o jogo pausa (JR1), B fecha, o jogo volta e responde ao controle (ADR 0015, 0019, foco-overlay).
4. [ ] **Fechar o jogo (2 min)** · combo de fechar com jogo comum (JR1) pede confirmação e fecha; jogo aberto antes da transmissão fica aberto (ADR 0016, M35).
5. [ ] **Encerrar e o PC voltar (2 min)** · Voltar e depois Sair do Jogo: tela, HDR, FPS e som iguais ao de antes; nenhum processo congelado. O `app.log` traz a linha `session summary` com `reverted=ok` (P2, M19c).

## Jogo de administrador e som (~3 min)

6. [ ] **Jogo de administrador (JR2) (2 min)** · pausa e fechar funcionam (ou o app avisa que precisa de permissão, sem travar); nada fica congelado ao encerrar (ADR 0017, D2c, P2).
7. [ ] **Som (1 min)** · a música do Playnite não toca por cima do jogo e volta depois dele; o som não some depois do overlay (Q4).

## Nada do que já funcionava quebrou (~2 min)

8. [ ] **Fechamento** · depois de tudo, o PC está como antes (tela, HDR, FPS, som); a bandeja não mostra erro; o `app.log` não tem `ERROR` novo nem linha de falha de restauração. Se a versão teve a tela Log: gere o pacote de diagnóstico e confira que o resumo lista as sessões feitas, todas com "reverteu" (E43).

**Registrar:** `testei: N ok, M falhas` e, por falha, o item, a gravidade e o pacote de diagnóstico. Pausa, frente, som e
pior problema do AP4 entram na [matriz](matriz-compatibilidade.md) por `python tools/gerar_matriz.py colher` e `anotar`.
