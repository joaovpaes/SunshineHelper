# 0050. Vários monitores: monitor de transmissão por ID estável; perfis Exclusivo, Principal e Preservar, sempre escolhidos pelo usuário; topologia temporária no snapshot

- Status: proposta (o autor revisa)
- Data: — (proposta escrita no PR A6, 2026-12-05)
- Marco: 0.2 (E38) e 0.3 (E39)
- Relacionados: 0010 (HDR antes da resolução), 0026 e 0058 (monitor virtual), 0034 (cortina), 0045 (recuperação), P2, P13

## Contexto

Com mais de um monitor, o app hoje mira o `\\.\DISPLAYn`, que muda quando monitores ou o driver mudam, e o Windows
pode aparecer nas outras telas durante a sessão.

## Decisão (proposta)

- **Monitor de transmissão:** identificado pelo ID estável do aparelho de vídeo, não por `\\.\DISPLAYn`. O assistente
  grava esse ID no `output_name` do Sunshine (configuração oficial; as opções `dd_*` continuam desligadas, ADR 0026).
  Resolução, HDR e FPS passam a mirar esse monitor.
- **Perfis** (escolha do usuário, nunca pré-marcada):

| Perfil | Na sessão | Para quem |
|---|---|---|
| Exclusivo | Só o monitor de transmissão fica ligado e principal | Quem joga longe do PC; experiência mais próxima do console na nuvem |
| Principal | Todos ligados; o de transmissão vira principal; cortina e fundo preto nas outras telas; cursor preso ao de transmissão | Quem quer as outras telas ligadas sem o Windows aparecer |
| Preservar | Topologia intacta; só resolução e HDR no monitor de transmissão; aviso de que alguns jogos abrem no principal | Quem usa o PC localmente ao mesmo tempo |

- **Snapshot de topologia:** antes de qualquer mudança, grava monitores ativos, posição, principal, resolução, HDR e
  escala (P2).
- **Mudança temporária:** `SetDisplayConfig` **sem** `SDC_SAVE_TO_DATABASE`, como a resolução já é hoje; depois de
  reiniciar, o Windows volta sozinho ao layout do usuário. O S8 prova isso antes do código.
- **Taxa de atualização nunca muda**; o snapshot devolve a taxa que já existia.
- **Cortina (E23) e fundo preto (E25)** em todas as telas ativas; Playnite abre e volta no monitor de transmissão;
  cursor preso a ele no perfil Principal (reaplicado a cada troca de foco).
- **Recuperação:** fim da sessão, tratador global (M25) e início seguinte devolvem o layout; **Restaurar monitores** no
  modo resgate antes de liberar o Exclusivo. Monitor desconectado no meio da sessão vira linha de log, sem travar.
- **P13:** nada de consulta periódica; reagir a `WM_DISPLAYCHANGE`.
- **Com um único monitor, nada muda.**

**Critérios de aceite (E38 e E39):**
- Dado dois monitores, quando o autor conecta, inicia, fecha e desconecta 10 vezes em cada perfil, então o Windows não
  aparece em nenhuma tela (no Preservar, só no monitor de transmissão).
- Dado uma sessão ativa, quando o app é encerrado à força ou a energia cai, então o layout original volta em 20 de 20.
- Dado o fim de um jogo, quando o Playnite volta, então ele está no monitor de transmissão.
- Dado um monitor desligado no meio da sessão, então nada trava e o log registra.

**Testes manuais** (T7 e matriz do Q7): transmissão no principal e no secundário; 60 Hz + 144 Hz; um monitor com HDR e
outro sem; escalas 100% e 150%; TV desligada ou cabo solto; queda simulada.

## Alternativas consideradas

- **Continuar com `\\.\DISPLAYn`:** muda sozinho e mira o monitor errado.
- **Um perfil fixo para todos:** não serve a quem usa o PC localmente durante a transmissão.
- **Gravar a topologia no banco do Windows:** a mudança ficaria permanente (contraria P2).

## Consequências

Itens S8, E38 e E39 no ROADMAP; o perfil passa a guardar a escolha de monitores (migração aditiva).

## Adendo (2026-12-12, decisão do João): S8 em duas partes; vários monitores com o monitor virtual

- O PC do autor tem um monitor só. O **S8** foi feito agora só no que um monitor prova (`docs/plano/s8-resultado.md`):
  o `output_name` do Sunshine recebe o `device_id`, e o app **calcula esse ID sozinho** (UUID v5 sobre EDID + ID de
  instância sem o contador, regra da libdisplaydevice), sem ler o log do Sunshine. O ID muda se o cabo for para outra
  porta: "ID salvo não encontrado" = conjunto de monitores mudou → perguntar de novo, nunca mirar outro monitor.
- **Os testes com vários monitores ficam para quando o monitor virtual existir (0.4):** o **S8b** (mudança sem gravar
  no Windows, volta em 20 de 20 após reinício e corte de energia) usa o monitor virtual como segunda tela, e o **E38**
  sai do 0.2 e vai junto, antes do E9 (que reaproveita o snapshot de topologia). Até lá o app segue tratando só o
  monitor principal (limite conhecido do README).
- Se o S9 não aprovar nenhum driver, o S8b precisa de uma segunda tela física; o João decide nessa hora.
