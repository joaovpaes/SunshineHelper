# Estado do projeto
Última atualização: 2027-01-02 · estável `v0.2.0` · preview `v0.3.0-preview.2` **aprovada** (issue #740)

## Agora
- **Próximo: SITE2** (domínio da página), depois SITE3 e SITE4 (ADR 0072), **antes da `v0.3.0-rc.1`**, que traz o teste completo no AP4;
  depois, estável. **E55 pronto** (ADR 0024). **E54 saiu da 0.3**
- **E7, E20, E26, E36 e E53 prontas** (ADRs 0023 e 0036; `docs/plano/e53-resultado.md`); Wiki no ar
- **E13 pronto** (modo resgate, ADR 0027): pelo Moonlight (com capas à escolha) e pelo menu do Playnite. Testado em 2026-12-30
- **E5 (E5a a E5g, ADR 0027):** tela Saúde (o que falta, com botão) e assistente que instala, configura, testa a tela e conclui,
  com 1 UAC (ADR 0017, seção 13). **Testado** em 2026-12-29
- **Instalar e atualizar (E4, T8, E21, E52):** cartões na tela Geral (ADRs 0017, 0027 e 0028)
- **Os 7 recursos da 0.3 vêm ligados de fábrica** e fora da tela Geral (E57; ADR 0039)
- **Entrada lenta do overlay em jogo a 60: limitação conhecida** (João, 2026-12-28; ADR 0029, adendo 6).
- **D-OVERLAY-TRANCO-PLAYNITE:** 2 testes completos sem a parada rara; falta decidir se fecha
- **Tela que caía ao fechar o jogo: corrigida (PR #656) e provada pelo João** no notebook. Piscadas com o jogo
  aberto não serão tratadas (ADR 0010)
- **Controle do estado fechado (CE1 a CE5):** provado no AP4 em 2026-12-25 e **sempre ligado**: os 5 interruptores saíram (E56; ADRs 0016, 0034, 0068,
  0021 e 0070)
- **O app publicado são dois arquivos** (`GameStreamingHelper.exe` e `PresentationFramework.dll`): sem a DLL ao lado, ele não abre (FL1)
- **Com o João transmitindo:** não compilar, não dar push nem usar o tablet
- App de uso do João: a `v0.3.0-preview.2` publicada, desde 2027-01-02, em `C:\Projetos\GameStreamingHelper-App`, dados em
  `%LOCALAPPDATA%\GameStreamingHelper`; para voltar: `C:\Projetos\Histórico\app-antes-da-v0.3.0-preview.2-2027-01-02`
- Bloqueios: nenhum. Em aberto: `docs/progresso/ABERTOS.md` (gerado)
- Sexta, antes das 17h: resumo da semana (`docs/regras/ciclo-e-cota.md`)

## Último teste no PC
- 2027-01-02 · **testes do João na `v0.3.0-preview.2`** (issue #740): Fire TV (AP6, 30 min) e celular (AP2, fechar pelo overlay), sem falha.
  `Setup.exe` e padrões de fábrica provados no PC
- 2027-01-01 · **teste do monitor** (E55, AP2, JR6): sem FreeSync, 120 em 180 Hz sai irregular; com ele, regular. 60 e 90 regulares
- 2027-01-01 · **2º teste completo** no AP4 (`main` 784775dc): 85 de 86 (1º: 83 de 85). Falha: D-CORTINA-AVISO-TARDIO (JR5, 1 vez). Overlay:
  66 ms na 1ª abertura, p95 até 101 ms. `overlay#2014` sem prova: o roteiro não liga as estatísticas do RTSS

## Aguardando o João (máx. 5 linhas: ID · o quê · tipo · bloqueia?)
- SITE2 · registros no registro.br e verificação no GitHub (`docs/dominio-do-site.md`) · AÇÃO · bloqueia publicar
- D-OVERLAY-TRANCO-PLAYNITE · fechar com 1 quadro de 69 ms (critério: 67)? · DECISÃO · não bloqueia
- CI-UITEST-TEMPO-ABERTURA · gravar o `paused.json` sem esperar o disco físico (muda o ADR 0019) · DECISÃO · não bloqueia
- RV1, RV2, RV5 (revisão 40), ADR 0050 e limpeza pós-0.1 · proposta a revisar e restos · DECISÃO · não bloqueia
- ISSUE-4432 · licença para escrever ao Playnite · DECISÃO · não bloqueia

## Ajustes de processo pendentes (máx. 5 linhas; levar no próximo PR de trabalho)
- nenhum

## Histórico
`docs/historico/ESTADO-ate-2026-12-28.md` tem o texto inteiro até esta data (não ler na rotina)
