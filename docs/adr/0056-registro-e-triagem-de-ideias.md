# 0056. Registro e triagem de ideias (`ideias.log`, issue "Ideia", triagem na abertura do ciclo)

- Status: aceita (decisão do autor, 2026-12-03)
- Data: 2026-12-03
- Marco: adaptação
- Relacionados: 0055 (ciclo), 0052 (fora do escopo)

## Contexto

Ideias surgiam no meio dos PRs e ficavam só em "Sugestões" no corpo do PR, ou eram implementadas sem decisão do autor.

## Decisão

- **Onde:** `docs/progresso/ideias.log`, só acréscimo, cabeçalho `# data | ID | status | origem | marco | resumo |
  destino`. IDs **I1, I2...** (a última linha de cada ID vale).
- **Comandos** (`tools/fechar_pr.py`): `ideia "resumo" --origem usuario|claude|teste|copilot --marco 0.3` registra com
  status `nova`; `ideias` lista as sem triagem (até 10 linhas); `ideia-status I7 aceita|depois|descartada|fora-do-escopo
  --destino E41 --marco 0.3` registra a decisão.
- **Status:** `nova` → `aceita` (com destino: novo `E<n>` ou `M<n>`, o maior do ROADMAP mais 1, e o marco; ADR se mudar
  uma decisão) | `depois` | `descartada` | `fora-do-escopo` (citando o ADR, por exemplo 0052).
- **Três entradas:** (1) o Claude registra na hora e segue a tarefa, sem implementar; (2) a issue **"Ideia"**
  (`feature.yml`, rótulos `enhancement` e `ideia`), aberta pelo celular; na triagem o Claude a registra e fecha com
  "registrada como I7"; (3) ideia conversada com o Copilot: o autor pede "registre a ideia: ...".
- **Triagem:** na abertura de cada ciclo, `fechar_pr.py ideias` e `gh issue list --label ideia --state open`; uma ideia
  por vez, o autor decide o destino. **Nada é implementado sem a decisão do autor.** Ideia que contraria um ADR ou
  pilar também é registrada, citando qual.
- **Visibilidade:** "Ideias sem triagem: N" no `ESTADO.md`; seção `[IDEIAS - sem triagem: N]` no relatório.
- **Correção não é ideia:** defeito vai para `problema`.

## Adendo (2026-12-21, a pedido do autor): só ideias não implantadas

O `ideias.log` guarda só o que ainda não foi implantado. Ideia implantada sai com todas as suas linhas para
`docs/historico/ideias-feitas.log`. O `fechar_pr.py ideia` conta os dois arquivos: número usado não volta. No resto, o
log continua só com acréscimo.

## Alternativas consideradas

- **Só issues no GitHub:** gasta cota para ler; o log é lido por script.
- **Implementar ideias pequenas na hora:** tira o controle do escopo do autor.

## Consequências

O `CLAUDE.md` tem a seção "Ideias".
