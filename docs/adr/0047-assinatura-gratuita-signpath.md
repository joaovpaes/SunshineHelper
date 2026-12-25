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

## Adendo (2026-12-20, aceito pelo autor): alerta do Defender no auxiliar de administrador

**Problema:** em 2026-12-14 o Microsoft Defender marcou como `Behavior:Win32/Execution.A!ml` uma cópia do
`SunshineHelper.Elevated.exe` **compilada no PC do autor** e a apagou (D-DEFENDER-AUXILIAR). Em 2026-12-19, sem a exceção do
Defender, o auxiliar gerado pela CI (`preview.5`) foi instalado e usado em duas rodadas no AP4, sem alerta (nenhum evento
1116 ou 1117).

**Decisão:**
- O caso está encerrado e não bloqueia a publicação. Sem contorno e sem exceção no projeto.
- A cada versão **que mudar o auxiliar**, repetir a prova com o arquivo da CI e sem exceção no PC.
- **Só se o Defender alertar:** reabrir o problema, enviar o arquivo da CI ao WDSI e pôr nas notas uma seção "Aviso conhecido"
  com a explicação e o SHA-256, sem orientar a desligar a proteção.
- Não instalar auxiliar compilado no PC: foi essa a cópia que gerou o alerta.

**Como se cumpre (E6, 2026-12-25):** `tools/checar_publicacao.py` compara o código do auxiliar com o da versão anterior e pede a caixa da
prova na issue de teste; lê os alertas 1116 e 1117 deste PC e, com alerta, barra a versão sem o aviso nas notas; uma prova que ficou
devendo passa para a versão seguinte. A assinatura, quando houver, é conferida ao montar o pacote (`scripts/ci-check-signature.ps1`).

**Alternativa descartada:** aviso nas notas e envio ao WDSI em toda versão (revisão 40 do plano). Assustaria o usuário por um
alerta que não se repetiu.

**Risco:** outra máquina pode receber o alerta, porque o programa continua sem assinatura. O efeito fica restrito ao recurso
opcional de administrador (ADR 0061).

## Alternativas consideradas

- **Certificado comercial:** pago; fora pela regra de custo zero.
- **Auto-assinatura:** não ajuda no SmartScreen.

## Consequências

O Manual Operativo ensina o desbloqueio do arquivo enquanto não houver assinatura.
