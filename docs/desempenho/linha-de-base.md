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

## Durante uma sessão

Pendente: roteiro [pf0-linha-de-base.md](../testes/pf0-linha-de-base.md). Orçamento com o overlay fechado: CPU média
< 0,5% (pico < 2%) e GPU 0%.
