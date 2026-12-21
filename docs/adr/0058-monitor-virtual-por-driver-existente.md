# 0058. Monitor virtual por driver existente no método do Vibepollo; exceção ao 0041 só para este item, com condições C1 a C8; sem adaptador HDMI

- Status: aceita (direção; decisão do autor, 2026-12-04; o driver sai do S9)
- Data: 2026-12-04
- Marco: 0.4 (S9, E8 a E11)
- Relacionados: 0026 (provedores Nenhum e Driver), 0041 (exceção), 0045 (R2), 0050 (vários monitores)

## Contexto

O autor não tem adaptador HDMI. Os drivers de monitor virtual existem e são usados com o Sunshine, mas nenhum é o
"projeto original" do ADR 0041. O Vibepollo (fork do Apollo, GPL-3.0) mostra um método de implantação seguro: driver em
pacote separado com versão e SHA-256 travados; comparação pela versão numérica do INF; verificação de certificado,
catálogo e ID de hardware antes de instalar; driver principal e reserva; protocolo versionado em tempo de execução;
relógio de guarda; restauração do layout. O monitor virtual é **recurso adicional, não prioridade**: o S9 fica no 0.4
e não é antecipado.

## Decisão

O monitor virtual vem de **um driver de terceiros já existente**, instalado como **dependência opcional e separada** e
controlado pelo SunshineHelper (`VirtualDisplayModule`).

**Exceção ao ADR 0041, limitada a este item, com condições:**
- **C1 · Opcional e desligado de fábrica;** só o usuário liga, pelo assistente.
- **C2 · Fora do repositório e do instalador do app:** o assistente baixa da fonte oficial a **versão aprovada** e
  confere o **SHA-256** (mesmo padrão do E21).
- **C3 · Só versão estável** (sem nightly, beta ou pré-versão).
- **C4 · Certificado:** se o driver for **auto-assinado**, o assistente mostra uma tela própria de **consentimento** (o
  que é, impressão digital, que a confiança vale para qualquer código com a mesma chave, como remover) e há um roteiro
  de remoção. Sem consentimento, o recurso fica desligado. **Preferir** driver assinado por quem o Windows já confia.
- **C5 · Licença aberta;** GPL só como componente **separado** (driver instalado à parte), nunca ligado ao app (MIT).
- **C6 · Reserva:** um segundo driver testado e um interruptor de troca em Geral. **Protocolo incompatível** desliga o
  recurso, volta ao monitor físico e avisa.
- **C7 · Rede de segurança primeiro:** nenhuma fase com monitor virtual é liberada sem o **E35 (R2)** aprovado.
- **C8 · Só o monitor virtual tem exceção:** host, cliente e as demais dependências seguem o ADR 0041.

**Candidatos (o S9 escolhe, nesta ordem de teste):** Virtual-Display-Driver (VirtualDrivers, MIT, pacotes assinados);
se não der o controle necessário, o driver do Vibepollo ou o SudoVDA, só com o consentimento do C4.

## Adendo (2026-12-21, revisão 40): candidatos do S9, critérios C9 a C12 e o caminho do Sunshine

O monitor virtual continua opcional, sem prioridade, no fim do 0.4; o S9 não é antecipado e nada começa antes do E35 (C7).

**Candidatos** (substitui a lista acima; situação conferida em 2026-12-21):

| Driver | Papel | Situação |
|---|---|---|
| Virtual Display Driver (VirtualDrivers) | Principal | MIT; 26.12.3 de 2026-12-03; pacotes assinados pela SignPath Foundation |
| SudoVDA (SudoMaker) | Reserva, **se cumprir as condições** | MIT/CC0 no README; tem relógio de guarda; **nenhuma versão publicada** e sem mudanças desde 2025-04-14: hoje não cumpre C3 nem C12 |
| libvirtualdisplay (LizardByte) | Só acompanhar (U1-VD) | MIT; sem versão publicada |

**Excluídos:** o driver do Vibepollo (experimental, de um fork), parsec-vdd e usbmmidd (fechados) e IddSampleDriver
(superado). O método de implantação do Vibepollo continua sendo a referência; o driver dele, não.

**Critérios novos do S9** (somam-se a C1 a C8):
- **C9 · Volta sozinho:** monitor temporário ou relógio de guarda; o monitor físico volta com o app encerrado à força e
  com corte de energia, em 20 de 20 tentativas.
- **C10 · Controle em uso:** criar, trocar e remover o monitor 50 vezes, sem reiniciar o PC e sem falha.
- **C11 · Fluidez:** captura pelo Sunshine oficial com ritmo de quadros igual ou melhor que o do monitor físico, medido
  com o PresentMon a 60, 90 e 120 fps.
- **C12 · Projeto vivo:** versão estável nos últimos 6 meses, assinatura confiável e licença aberta.

**U1-VD (a cada marco):** se o Sunshine oficial passar a criar o monitor virtual, o app não instala driver nenhum; só
configura e prova o recurso do Sunshine, e o E9, o E10 e o E11 encolhem.

**Ponto em aberto para o S9:** o C6 exige uma reserva testada, e hoje nenhuma cumpre as condições. Se continuar assim, o
S9 leva ao João a escolha entre seguir sem reserva (mudando o C6) ou ficar sem monitor virtual.

## Alternativas consideradas

- **Adaptador HDMI:** o autor não tem; nenhum texto pode pedir hardware (E33 e V0 retirados).
- **Criar um driver próprio:** fora do escopo.
- **Adotar o Vibepollo como host:** substituiria o Sunshine (ADR 0041).
- **Um monitor por cliente:** fora do escopo.

## Consequências

- ADR 0026 reescrito (provedores **Nenhum** e **Driver**; sem provedor de hardware); E33 e V0 retirados; critérios do
  0.4 sem adaptador; riscos D14 e D18 reescritos.
- O S9 cria `docs/monitor-virtual-s9.md` com as 11 respostas e a recomendação; antes de instalar qualquer driver, o
  Claude pede ao autor um ponto de restauração do Windows.
- **Revisão:** novo ADR depois do S9 (escolha do driver) ou se o driver escolhido mudar de licença, assinatura ou
  protocolo.
