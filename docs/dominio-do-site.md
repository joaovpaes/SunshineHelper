# Domínio da página: gamestreaminghelper.com.br

Como o endereço da página do projeto foi ligado ao GitHub (SITE2, ADR 0072). Serve para fazer, conferir e refazer.

**A ideia:** o domínio é o nome; o DNS é a agenda que diz em qual computador esse nome mora. A agenda fica no **registro.br**; a página, no
**GitHub**.

## O que fica na agenda (DNS do registro.br)

| Tipo | Nome | Valor | Para quê |
|---|---|---|---|
| TXT | `_github-pages-challenge-joaovpaes` | o código que o GitHub mostra | Prova que o domínio é do João. **Nunca apagar** |
| A | (vazio) | `185.199.108.153` | Leva à página |
| A | (vazio) | `185.199.109.153` | Reserva |
| A | (vazio) | `185.199.110.153` | Reserva |
| A | (vazio) | `185.199.111.153` | Reserva |
| CNAME | `www` | `joaovpaes.github.io` | Quem digita `www.` cai na mesma página |

- O registro `v=spf1 -all`, que o registro.br já criou, fica: ele diz que o domínio não manda e-mail.
- Nunca criar um registro com `*` no nome: deixa outra pessoa usar um pedaço do domínio, mesmo verificado.

## Passo a passo do João

Os nomes dos botões do registro.br vêm de guias de outros sites e podem estar um pouco diferentes.

### Parte 1 · GitHub: pedir o código
1. Abrir <https://github.com/settings/pages> (configurações da **conta**, não do repositório).
2. Clicar em **Add a domain**, escrever `gamestreaminghelper.com.br` e clicar em **Add domain**.
3. Deixar essa aba aberta. Deu certo se aparecer um nome que começa com `_github-pages-challenge-` e um código.

### Parte 2 · registro.br: preencher a agenda
1. Em outra aba, entrar em <https://registro.br> e clicar em `gamestreaminghelper.com.br`.
2. Na parte **DNS**, abrir **Configurar zona DNS**. Se ela não aparecer: **Configurar endereçamento** › **Modo avançado** › confirmar. Se o site
   pedir para esperar, voltar depois do prazo que ele mostrar.
3. Clicar em **Nova entrada** e criar as 6 linhas da tabela acima, uma por vez. No TXT, colar o código do GitHub.
4. Clicar em **Salvar alterações**. Deu certo se as 6 linhas continuarem na lista.

### Parte 3 · GitHub: confirmar
1. Avisar o Claude, que confere a agenda de fora (pode levar de minutos a 24 horas).
2. Com o "pode verificar" dele, voltar à aba do GitHub e clicar em **Verify**. Se a aba foi fechada: a mesma página, **⋯** ao lado do domínio ›
   **Continue verifying**.
3. Deu certo se o domínio aparecer como **Verified**.

## O que o Claude faz depois (com o PR mesclado, o domínio verificado e o "pode publicar")
1. Ligar o Pages e pôr o domínio (não há arquivo `CNAME`: o GitHub o ignora quando quem publica é um fluxo):
   `gh api -X POST repos/joaovpaes/GameStreamingHelper/pages -f build_type=workflow` e
   `gh api -X PUT repos/joaovpaes/GameStreamingHelper/pages -f cname=gamestreaminghelper.com.br`.
2. Publicar: `gh workflow run site.yml`.
3. Exigir o cadeado (HTTPS) quando o certificado sair, em até 24 horas: o mesmo `PUT`, com `-F https_enforced=true`.
4. Conferir o endereço com e sem `www`, com `http` e `https`, o inglês em `/en/`, o `robots.txt` e o `sitemap.xml`.
5. Pôr o endereço no README e no campo de site do repositório.

## Cuidados
- **Renovar todo ano** no registro.br: vence em 2028-01-02. Vencido, outra pessoa pode comprar o nome.
- Vai desligar a página? Primeiro apagar os registros A e CNAME; só depois desligar o Pages.
- Endereços do GitHub conferidos em 2027-01-02, na
  [documentação do Pages](https://docs.github.com/en/pages/configuring-a-custom-domain-for-your-github-pages-site/managing-a-custom-domain-for-your-github-pages-site)
  e em `gh api meta --jq .pages`.
