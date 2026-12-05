# 0028. Instalador e atualização com Velopack

- Status: planejada (só o registro; a decisão é tomada no marco 0.3)
- Data: —
- Marco: 0.3 (E4, T8, SS2)
- Relacionados: 0027 (smart wizard), 0041 (critério de "fork que virou a linha principal"), 0047 (assinatura), 0051

## Contexto

Hoje o app é distribuído em zip (previews). Para ser instalável por outras pessoas, precisa de instalador e de
atualização automática.

- O **Velopack** passa no critério de "fork que virou a linha principal" do ADR 0041 (o projeto de origem foi
  substituído, é a linha recomendada, tem versão estável assinada e licença aberta).
- O Velopack não mostra telas: o assistente (ADR 0027) abre logo após instalar.
- Publicação autocontida: o runtime do .NET 10 vai dentro do instalador (ADR 0051, "nada a mais").
- Os Prep Commands do Sunshine apontam para o Trigger protegido, **nunca** para a pasta do Velopack (E4).
- Canal de preview do Velopack para atualizar previews sozinho (T8, 0.3 · E4).
- Instalador e pacote de atualização assinados (SS2, ADR 0047).

## Decisão

A registrar no marco 0.3, depois do spike S5.

## Alternativas consideradas

A registrar no marco 0.3.

## Consequências

Item E4 no ROADMAP (marco 0.3), dependente do S5.
