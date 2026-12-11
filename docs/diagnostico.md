# Diagnóstico

Quando algo não funciona e a causa não é óbvia, o app gera **um arquivo de texto** com o que o app, o Sunshine, o
Playnite e o Windows registraram no mesmo intervalo: o **pacote de diagnóstico** (ADR 0038). Esse arquivo pode ser lido
por uma pessoa, pelo Claude ou por uma ferramenta externa. Serve para diagnosticar **antes** de gastar muito tempo e
muitos tokens tentando consertar às cegas.

O pacote chega na prévia seguinte à `v0.1.0-preview.20`. Até instalar essa prévia, use o "Relatório antigo", no fim
desta página.

## Ferramenta de diagnóstico externo

É o **Microsoft 365 Copilot** que você usa no chat: uma segunda opinião, como levar o carro a outro mecânico.

### Quando usar
- O Claude falhou **duas vezes** no mesmo problema, ou o `app.log` (o diário do app) não explica a causa.
- Ou quando o Claude ou você pedir.

### O que enviar
| O quê | Como gerar |
|---|---|
| Pacote de diagnóstico (`diagnostico-AAAAMMDD-HHMM.md`) | Ver "Como gerar o pacote", abaixo |
| Uma frase do problema | O que você fez, o que esperava e o que aconteceu (o pacote não pergunta isso) |
| `relatorio-progresso.log` (se o Claude pedir ou for útil) | Peça ao Claude; ele fica na pasta principal do projeto |
| `relatorio-sessao.md` | Ainda não existe: o app passa a gravá-lo no ciclo C2 |

### Antes de enviar
Abra o arquivo no Bloco de Notas e procure (Ctrl+F) o seu nome, o seu e-mail, o nome do PC e endereços de rede. Veja a
seção "Privacidade" abaixo. Se achar algo, apague aquele trecho e salve.

### Como trazer a resposta
1. No Copilot, cole o pedido da seção "Modelo de pedido para a ferramenta externa" e anexe os arquivos.
2. O Copilot termina com um bloco **texto para o Claude**. Copie só esse bloco e cole na conversa com o Claude.
3. Deu certo se o Claude responder citando as causas e conferindo cada uma no código. Nunca precisa de print.

## Como gerar o pacote

Três caminhos, o mesmo arquivo:

| Onde | O que fazer | Janela de tempo |
|---|---|---|
| Janela do app, tela **Log** | Escolha a janela e clique em **Gerar pacote de diagnóstico** | Última sessão, 1, 2 ou 24 horas |
| Ícone do app na bandeja (perto do relógio) | Botão direito › **Gerar pacote de diagnóstico** | Última sessão |
| Overlay, durante a transmissão | **Pacote de diagnóstico** › A | Última sessão |

O arquivo fica em `%LOCALAPPDATA%\SunshineHelper\diagnosticos`. Na tela **Log** há os botões **Abrir o arquivo** e
**Abrir a pasta**, e a lista **Ocultado neste pacote**. Nada é enviado pela internet.

Para quem usa linha de comando (é o que o Claude faz no PC): `SunshineHelper.exe --diagnose` gera o pacote da última
sessão; `--diagnose --horas N` (1 a 168) gera o das últimas N horas.

"Última sessão" vai de 2 minutos antes do início até 10 minutos depois do fim. Sem sessão nos últimos 7 dias, o app usa
as últimas 2 horas.

## O que o pacote tem

| Seção | Conteúdo |
|---|---|
| Cabeçalho | Versão do app e do Windows, data, fuso e janela coletada |
| 1 · Summary (resumo) | Erros e avisos por fonte e os 5 mais frequentes |
| 2 · Environment (ambiente) | Telas, GPU, controle, versões, algumas chaves do `sunshine.conf`, nomes e comandos do `apps.json`, modo e extensões do Playnite |
| 3 · Timeline (linha do tempo) | Todas as fontes em ordem de horário (até 300 linhas) |
| 4 · Excerpts (trechos) | Cada aviso ou erro com 5 linhas antes e depois |
| 5 · State (estado) | Sessão ou jogo pausado pendente, processos relevantes, últimos resultados de foco |
| 6 · Collection warnings | O que faltou ou foi cortado |

Os títulos do arquivo são em inglês. Ele não passa de 200 KB. Uma fonte ausente não impede a geração: aparece na seção 6.

**Ainda não entra:** aparelho, perfil e duração no resumo; itens do painel de saúde; configurações do app
trechos da Steam e de monitor virtual; um `.zip` com os logs inteiros.

**Configurações do app (E44):** a seção 5 (Estado) traz o `settings.json`, uma linha por chave, com o valor de
qualquer chave de aparência secreta (token, senha, rikey…) já trocado por `<redacted>`.

## Privacidade

O texto inteiro é limpo antes de ser gravado:

- endereços IP e MAC;
- chaves de pareamento do Sunshine (`rikey`, `uniqueid`, `rikeyid`), senhas e tokens;
- e-mails;
- o número da sua conta Steam (aparece nos registros do Playnite);
- o nome da conta do Windows e o nome do PC.

O app **nunca** lê o `sunshine_state.json` nem credenciais.

**O que não é ocultado:** nomes de aparelhos, perfis, jogos e programas, e outros textos que outros programas escrevam
nos próprios registros. Por isso, **leia o arquivo antes de compartilhar**. O pacote real nunca entra no repositório.

## Relatório antigo

Continua no app, tela **Geral** › **Relatório de diagnóstico** (arquivo `sunshinehelper-diagnostic-*.txt`). Cobre só o
app: a descrição que você digitar, o `settings.json`, as últimas 400 linhas do `app.log` e as últimas 1500 do log do
Sunshine. Use quando a prévia instalada ainda não tiver o pacote, ou quando o Claude precisar das configurações do app.

## Modelo de pedido para a ferramenta externa

A ferramenta externa lê só o código-fonte baixado (não o histórico do git). Cole o texto abaixo e anexe
o relatório e a pasta do código:

```text
Você vai diagnosticar um problema do SunshineHelper (app WPF, C# 14, .NET 10, Windows).
Você tem: o código-fonte desta versão (pasta anexada) e o pacote de diagnóstico (arquivo anexado) e a descrição do problema.
Você NÃO tem o histórico do git e NÃO pode executar o app.

Leia primeiro: CLAUDE.md, docs/historico/fase1-plano.md e docs/adr/.

Tarefa:
1. Resuma o problema em uma frase, com base na descrição.
2. No pacote, leia "1 · Summary", depois "3 · Timeline" e "4 · Excerpts". Ligue o que a fonte "app" mostra
   (áreas "orchestrator", "display", "hdr", "channel", "monitor", "overlay") ao código responsável. Cite arquivo e método.
3. Liste até 3 causas prováveis, da mais para a menos provável, e para cada uma diga que linha do pacote
   a sustenta e que linha a enfraqueceria.
4. Proponha a menor correção para a causa mais provável (arquivos e o que muda), sem refatorar o resto.
5. Diga o que falta saber e que teste manual no PC do autor responderia isso.

Regras: não invente comportamento do Sunshine ou do Moonlight; se não está no pacote nem no código,
diga que não sabe. Responda em português, com frases curtas.
Termine com um bloco chamado "texto para o Claude": resumo, causas, arquivos e o próximo teste, sem dados pessoais.
```

Depois, cole a resposta na conversa com o Claude, que confere contra o código e abre o PR pequeno.

## Quando o Claude deve recomendar o pacote

Está no `CLAUDE.md`: quando um problema não se resolve em duas tentativas, ou o `app.log` não explica a causa, o Claude
recomenda gerar o pacote e usar a ferramenta externa antes de tentar uma terceira correção. Como o Claude lê o pacote:
skill `sh-diagnostico`.
