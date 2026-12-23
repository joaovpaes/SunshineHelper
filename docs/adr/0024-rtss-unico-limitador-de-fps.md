# 0024. RTSS como único limitador de FPS (exceção consciente ao código aberto)

- Status: aceita (decisão do autor, 2026-12-01)
- Data: 2026-12-01
- Marco: 0.1
- Relacionados: 0012 (permissão do perfil global do RTSS), 0041 (dependências), pilares P5, P6 e P7

## Contexto

O limite de FPS por aparelho é parte do perfil (P7: "RTSS o único limitador"). O RivaTuner Statistics Server (RTSS) é
o limitador que o projeto já usa (ADR 0012), mas é **freeware de código fechado**. O pilar P6 pede bundleware de código
aberto, com exceções só em ADR.

## Decisão

- O RTSS é o **único** limitador de FPS do SunshineHelper. Não há segundo limitador nem limitador próprio.
- É uma **exceção consciente ao P6**: freeware fechado, instalado à parte (componente "recomendado", marcado, no
  assistente do 0.3) e configurado só pelos meios oficiais (perfil global, ADR 0012; P5).
- O app nunca redistribui nem altera binários do RTSS.

## Riscos aceitos

- Código fechado: não dá para auditar nem corrigir; uma mudança no formato do perfil pode quebrar o módulo.
- Distribuição e licença dependem de terceiros (Guru3D); o download pode mudar de lugar ou deixar de ser gratuito.

## Saída futura

- O limite de FPS fica isolado no módulo do RTSS (contrato `IEnvironmentModule`): trocar de limitador é trocar o módulo.
- Gatilhos de revisão: RTSS deixar de ser gratuito, mudar a licença de uso, parar de receber versões ou quebrar o
  formato do perfil. Nesses casos, um ADR novo avalia uma alternativa de código aberto; até lá, nenhuma é adotada.

## Alternativas consideradas

- **Limitador de código aberto:** nenhum cobre jogos DirectX, Vulkan e OpenGL com a mesma estabilidade sem injeção
  própria; ficaria como dependência nova sem teste.
- **Limite do driver de vídeo:** varia por fabricante e exige ferramentas diferentes; contraria "um único limitador".
- **Sem limitador:** perde o limite por aparelho, parte central do perfil.

## Consequências

- O `CLAUDE.md` (P6) cita esta exceção; o ADR 0041 lista o RTSS entre as exceções.
- Notas de versão e README listam o RTSS como dependência recomendada, com a versão aprovada.

## Adendo (2026-12-08, só registro): RTSS e a frequência do monitor

- **Decisão mantida:** monitor ligado, **sem mudar a frequência**, RTSS como limitador (60, 90 e 120 fps). Nos testes do
  João, fluidez e frame pacing foram melhores assim.
- **Pendente de teste do João:** monitor de 180 Hz com FreeSync; 120 não divide 180. Teste: FreeSync ligado × desligado
  em 60, 90 e 120. **Hipótese:** só o 120 piora sem VRR.
- Possível recurso (a validar após o teste, no ROADMAP): detectar a frequência e o VRR do monitor e recomendar limites de FPS que dividam a frequência quando não houver VRR. **Não implementar** antes disso.

## Adendo (2026-12-23, aceito pelo autor no plano do dia): o RTSS não pode limitar o nosso overlay

**Problema (D-RTSS-FREIA-OVERLAY):** o limite do jogo vai no perfil `Global` do RTSS, que vale para todo programa em que ele se
prende, e ele se prendia ao nosso: o overlay ficava liso com o jogo em 120 quadros e picado em 60 ou 90. Nos logs de 2026-12-21 a
23, 0 de 405 animações do app instalado passaram do limite do momento.

**Causa:** o RTSS ignora programas feitos em WPF e os reconhece pelo módulo `PresentationFramework.dll` (`InjectionIgnoreTriggers`, no
modelo do perfil global). No `.exe` de um arquivo só, essa DLL ficava embutida e não aparecia entre os módulos.

**Decisão:** o pacote continua com o app num arquivo só, menos essa DLL, que vai ao lado do `.exe` (alvo `KeepWpfVisibleToRtss`, no
`SunshineHelper.App.csproj`). Nada muda no RTSS (P5). O teste de consumo da CI confere, no app publicado, que a DLL aparece.

**Consequências:**
- São dois arquivos para copiar: sem a DLL ao lado, o app não abre e o Windows não mostra aviso (testado em 2026-12-23). O tamanho
  somado não muda: 159 MB do `.exe` e 16 MB da DLL.
- Voltar a uma versão antiga por cima desta funciona: ela traz a DLL embutida e ignora a que ficou na pasta.
- Se uma versão nova do RTSS mudar essa lista, o freio volta. Para conferir: "Como medir de novo", em
  `docs/plano/plano-2026-12-23.md`.

**Recusado:** um perfil do RTSS só para o `SunshineHelper.exe`, com `EnableHooking=0`. É um caminho oficial, mas grava na pasta do RTSS,
que exige administrador, e o ADR 0012 só abre o arquivo `Global`.
