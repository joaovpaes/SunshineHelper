# Pendências da rodada de 2026-11-23

- ID ou PR: PR 12d, PR 56
- Versão: preview.2
- Situação: arquivado
- Destino: superado pelas rodadas seguintes

**Antes:** o app instalado. No Moonlight, só **encerrar a sessão** (Quit) faz o Sunshine rodar o comando Undo; apenas sair ou desconectar deixa tudo como está, a menos que o perfil tenha "Restaurar a tela ao desconectar".

1. [ ] (opcional, PR 12d) **Dado** o caminho do log do Sunshine vazio, **quando** gerar o relatório de diagnóstico, **então** a seção do log diz "not configured".
2. [ ] **Dado** a resolução já corrigida e o fechamento do Playnite confirmado, **quando** repetir a calibração do atraso do launcher (0 / 3000 / 5000 ms, 3 rodadas cada), **então** os tempos ficam medidos (tabela em [pr-10b-launcher-2](pr-10b-launcher-2.md)).
3. [ ] (PR 56) **Dado** o pacote de pré-lançamento, **quando** abrir a tela Geral, "Sobre", **então** aparece `0.1.0-preview.2` (no `dotnet run` aparece `1.0.0`, o que é normal).
