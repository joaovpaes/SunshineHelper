# Linha de base de performance (PF0, ADR 0043)

Retrato do app antes das mudanças do marco 0.1. Versão medida: `v0.1.0-preview.20`, no PC do autor (20 processadores
lógicos, Windows 11). Data: 2026-12-05.

## Como repetir

- Tempos, pelo `app.log`: `python tools/medir_desempenho.py --versao 0.1.0-preview.20`
- Consumo, com o app aberto: `powershell -ExecutionPolicy Bypass -File tools/medir_processo.ps1 -Minutos 10 -Rotulo ocioso`
- Contadores do .NET: ferramenta `dotnet-counters` (`dotnet tool install --global dotnet-counters`); sem ela o resto é medido.

## Tempos

| Medida | Amostra | Vezes | Mediana | p95 | Máximo | Orçamento | Situação (p95) |
|---|---|---|---|---|---|---|---|
| Aplicar o perfil | `preview.20` | 7 | 490 ms | 1160 ms | 1160 ms | < 10 s | dentro |
| Aplicar o perfil | todo o log | 75 | 453 ms | 841 ms | 1160 ms | < 10 s | dentro |
| Abrir o overlay | `preview.20` | 23 | 29 ms | 222 ms | 272 ms | < 150 ms | **fora** |
| Abrir o overlay | todo o log | 164 | 28 ms | 100 ms | 334 ms | < 150 ms | dentro |

"Abrir o overlay" vai da linha `combo 'overlay' fired` até `overlay: opened`: aproxima o tempo até a janela visível, sem
medir o desenho na tela. Com 23 vezes, o p95 depende de uma ou duas aberturas lentas.

## Em repouso (10 minutos, 195 amostras, sem transmissão)

| Métrica | Média | Máximo | Orçamento | Situação |
|---|---|---|---|---|
| CPU (do PC inteiro) | 0,008% | 0,10% | < 0,2% | dentro |
| Memória (conjunto de trabalho) | 246 MB | 248 MB | < 120 MB | **fora** |
| Memória privada | 172 MB | 174 MB | — | — |
| GPU | 0% | 0% | — | — |
| Threads / identificadores | 18 / 715 | 19 / 862 | — | — |
| Memória reservada pelo coletor do .NET | 18 MB | 18 MB | — | — |
| Alocação do .NET | cerca de 15 KB/s | 29 KB/s | — | — |
| Pausas do coletor do .NET | quase zero | 1 ms em 2 s | — | — |

Leitura: o coletor do .NET responde por cerca de 18 MB; a maior parte da memória está fora dele (a causa ainda não foi
medida). O app estava aberto havia cerca de 4 horas, já tendo atendido sessões e aberto janelas.

## Durante uma sessão (15 minutos, 2026-12-05, AP2: celular, perfil `Celular`)

Sessão de 12:19 a 12:34, com o overlay aberto 10 vezes nos últimos minutos. 287 amostras: 274 com o overlay fechado e
13 com ele aberto. Com o JR1; o autor relatou que o jogo rodou como sempre e que o overlay respondeu bem.

| Métrica | Overlay fechado (média / máximo) | Overlay aberto (média / máximo) | Orçamento (fechado) | Situação |
|---|---|---|---|---|
| CPU (do PC inteiro) | 0,08% / 1,40% | 0,28% / 0,52% | < 0,5% (pico < 2%) | dentro |
| GPU | 0,001% / 0,18% | 0,03% / 0,08% | 0% | praticamente zero, com picos curtos |
| Memória (conjunto de trabalho) | 262 MB / 335 MB | 333 MB / 349 MB | — (o limite de 120 MB é o de repouso) | para comparar |
| Memória privada | 185 MB / 270 MB | 264 MB / 278 MB | — | para comparar |

| Medida | Vezes | Mediana | p95 | Máximo | Orçamento | Situação |
|---|---|---|---|---|---|---|
| Aplicar o perfil | 1 | 326 ms | — | 326 ms | < 10 s | dentro |
| Abrir o overlay | 10 | 101 ms | 291 ms | 291 ms | < 150 ms | 9 de 10 dentro (98 a 105 ms); 1 de 291 ms |

Na sessão toda: threads 23 em média (máximo 33), identificadores 892 (máximo 1931), alocação do .NET cerca de 106 KB/s
(pico 1,6 MB/s), memória do coletor do .NET 18 a 19 MB. O `app.log` não teve aviso nem erro no período.

## Para onde vai a memória (2026-12-19, PC do autor, 2560x1440)

Medidor temporário com as janelas reais do app, depois da 1ª sessão simulada (janela principal, cortina e 6 aberturas do
overlay). Duas rodadas por formato, com diferença de até 2 MB.

| Formato do programa | Recém-aberto | Depois da sessão | Arquivo no disco | ZIP |
|---|---|---|---|---|
| Publicado com compactação (até a `v0.2.0-preview.5`) | 155 MB | 305 MB | 72 MB | 67 MB |
| Publicado sem compactação | 61 MB | 212 MB | 167 MB | 66 MB |

- Não são a causa: a janela principal escondida (fechá-la libera cerca de 4 MB), o overlay (nenhuma das 40 janelas ficou
  viva) e a troca de resolução (no `app.log`, a memória não sobe com ela).
- O `app.log` do app real chega a 500 a 600 MB; a diferença para o medidor está explicada abaixo.

### O app real, por tipo de memória (2026-12-19)

`v0.2.0-preview.5` (compactada), aberta havia 14 horas e com muitas sessões, comparada ao medidor depois de 8 sessões
simuladas. Memória residente, lida de fora do processo, página por página.

| Tipo | App real | Medidor compactado | Medidor sem compactação |
|---|---|---|---|
| Cópias dos programas em memória (duas por arquivo, com a compactação) | 190 MB | 130 MB | cerca de 35 MB |
| Memória privada (o coletor do .NET reserva 35 MB no app real) | 138 MB | 84 MB | 84 MB |
| Driver de vídeo | 86 MB | 33 MB | 33 MB |
| Arquivos do Windows, código gerado e outros | 129 MB | 73 MB | 73 MB |
| **Total** | **543 MB** | **320 MB** | **225 MB** |

- O app real carrega mais arquivos que o medidor (102 contra 66), e a compactação cobrava em dobro por cada um. Sem ela,
  a estimativa para o app real é de cerca de 400 MB; **falta confirmar** na próxima preview.
- Não cresce por sessão: no medidor, 227 MB depois de 1 sessão e 225 MB depois de 8.
- Ajustes do .NET testados no medidor (216 MB sem nenhum): `TieredPGO` desligado tira de 9 a 15 MB, sem piorar a abertura
  nem os quadros do overlay; coletor econômico, sem segundo plano ou com geração 0 menor: de 0 a 11 MB.
- Sem explicação: por que o driver de vídeo guarda 86 MB no app real e 33 MB no medidor.

### App real sem compactação (2026-12-20, `v0.2.0-preview.6`)

Bloco JR1 do teste no tablet (2 transmissões, 1 jogo), memória lida a cada 10 s: 216 MB recém-aberto, pico de 342 MB
(privada 396 MB) e **281 MB** parado no fim (privada 277 MB). Não é a mesma condição dos 440 a 524 MB da
`v0.2.0-preview.5` (14 horas aberta, muitas sessões): falta a leitura depois de um dia de uso.
