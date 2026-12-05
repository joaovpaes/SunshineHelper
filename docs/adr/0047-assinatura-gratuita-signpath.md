# 0047. Assinatura gratuita (SignPath Foundation) contra o SmartScreen; WDSI por versão estável

- Status: aceita
- Data: — (sem data de decisão registrada; escrito no PR A6, 2026-12-05)
- Marco: 0.1 (C1 SS0, C6 SS1), 0.3 (E4 SS2)
- Relacionados: 0028 (Velopack), 0036 (esteira), 0040 (lançamento)

## Contexto

O aviso "O Windows protegeu o computador" aparece porque os pacotes não são assinados. O projeto tem custo zero.

## Decisão

- **SignPath Foundation:** assina de graça projetos de código aberto (licença OSI, como MIT; repositório público e
  ativo; página de download no GitHub Releases). O editor que aparece no Windows é a "SignPath Foundation". A chave fica
  no HSM da fundação; a assinatura é pedida pela CI, com verificação de origem, e cada versão é aprovada por um clique
  do autor no site da SignPath.
- **Expectativa honesta:** a reputação do SmartScreen se acumula no certificado; as primeiras versões assinadas ainda
  podem avisar. Sem assinatura, cada versão recomeça do zero.

| ID | O quê | Quando |
|---|---|---|
| SS0 | Inscrição (tarefa do autor; o Claude ajuda com o texto e a página de Releases) | 0.1 · C1 |
| SS1 | Assinar na CI: `Trigger.exe`, `SunshineHelper.exe` e DLLs próprias, antes de compactar; previews e candidatas | 0.1 · C6 (com o A11), ou na primeira preview depois da aprovação |
| SS2 | Instalador e pacote de atualização do Velopack assinados | 0.3 · E4 |
| SS3 | Por versão estável: conferir a assinatura; se o Defender reclamar, enviar ao WDSI | A partir do 0.1.0 |
| SS4 | Revisar as políticas da SignPath quando o workflow mudar | Contínuo |

- Sem aprovação da SignPath, o projeto segue sem assinatura.

## Alternativas consideradas

- **Certificado comercial:** pago; fora pela regra de custo zero.
- **Auto-assinatura:** não ajuda no SmartScreen.

## Consequências

O Manual Operativo ensina o desbloqueio do arquivo enquanto não houver assinatura.
