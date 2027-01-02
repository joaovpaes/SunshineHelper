# 0072. Página do projeto no GitHub Pages e doações pelo GitHub Sponsors

- Status: aceita (2027-01-02, pelo autor: plano de 4 PRs, só com o GitHub Sponsors)
- Data: 2027-01-02
- Pilares: P9 (comunidade), P10 (qualidade comprovada), P11 (privacidade), P12 (Sunrise DS)
- Plano: SITE1 a SITE4
- Relacionados: 0036 (esteira), 0040 (lançamento), 0047 (assinatura), 0060 (marca), 0065 (objetivo 3: chegar aos usuários)

## Contexto

Quem descobre o projeto cai no README, que é longo e feito para quem já conhece o assunto. O autor pediu, antes da `v0.3.0-rc.1`, uma página de
apresentação com domínio próprio (gamestreaminghelper.com.br), boa para os buscadores, com um vídeo, e um jeito de receber doações que não pareça
cobrança. O repositório é público, e o GitHub Pages hospeda a página sem custo.

## Decisão

1. **Página estática em `site/`**, em HTML e CSS escritos à mão: português na raiz e inglês em `/en/`, com a mesma estrutura. Os detalhes (baixar,
   instalar, problemas) levam às páginas que já existem no GitHub; a página não repete a wiki.
2. **Nenhum script, cookie, fonte ou recurso de fora.** Uma política de segurança na própria página faz o navegador recusar o que escapar. Não há
   contador de visitas.
3. **Aparência do Sunrise DS**, só com tokens, nos temas claro e escuro do sistema. Bahnschrift e Segoe UI não podem ser distribuídas: valem as do
   aparelho, com reserva. Um botão no topo troca o tema, sem script: a troca vale até sair da página. A abertura imita o overlay, sempre escuro como ele. Sem logotipo de outros projetos nem jogo comercial: a cena é desenho nosso.
4. **Só promete o que a versão estável faz.** O que é da próxima versão aparece com o número dela. A página vende pelas dores de quem transmite o PC
   e se compara ao Steam Remote Play, ao Parsec, ao NVIDIA GameStream e ao Sunshine com o Moonlight sozinhos, com fatos da documentação deles (conferidos em 2027-01-02: a
   Steam não dá suporte oficial a jogos de fora dela; o Sunshine muda resolução e HDR, mas a opção vem desligada; o Parsec não tem HDR; a NVIDIA encerrou o GameStream em 2023).
5. **Mesclar não publica.** O fluxo `site.yml` só roda à mão, na `main`, depois do "pode publicar" do autor, com permissão apenas para o Pages.
6. **Conferência na CI**, em todo PR: `tools/gerar_site.py` (links, idiomas, buscadores, peso, cor solta, nada de fora) e `tools/ui/gallery/site.mjs`
   (acessibilidade, foco, largura de celular e seletor de aparelhos, nos dois temas).
7. **Domínio próprio no SITE2.** Até lá, o endereço é o do GitHub Pages; ele passa a redirecionar para o domínio.
8. **Doações só pelo GitHub Sponsors** (SITE4), o meio oficial do GitHub. O texto diz que a doação ajuda o desenvolvimento e **não é obrigatória**;
   nenhum recurso depende dela. No app, um cartão no fim da tela Geral, que só abre o navegador com um clique: nunca aparece sozinho, nem durante a
   transmissão.

## Adendo (2027-01-02, só registro): como o domínio foi ligado (SITE2)

- O endereço oficial é `https://gamestreaminghelper.com.br/`, **sem `www`**; com `www`, o GitHub redireciona.
- O DNS fica no registro.br, e só o autor mexe nele. O domínio é **verificado na conta do GitHub** antes de o Pages ser ligado: sem isso, outra conta
  poderia publicar nele. Nada de registro com `*`.
- Só os 4 endereços IPv4 do GitHub e o `www`; o IPv6, opcional, ficou de fora para o autor ter menos registros a digitar.
- Sem arquivo `CNAME`: o GitHub o ignora quando quem publica é um fluxo. O domínio mora na configuração do Pages.
- Risco: o domínio vence todo ano; sem renovar, outra pessoa pode comprá-lo. Passo a passo e cuidados: `docs/dominio-do-site.md`.

## Alternativas consideradas

- **Buy Me a Coffee ou Ko-fi:** descartados pelo autor, que prefere o meio oficial do GitHub.
- **Gerador de site (Jekyll, Astro):** mais uma dependência para duas páginas.
- **Publicar a cada merge:** mais simples, mas tira do autor a decisão de publicar.
- **Mandar a pessoa direto para o idioma dela:** pediria script e atrapalha os buscadores; o `hreflang` já indica a página certa.

## Consequências

- Cada versão estável pede uma releitura da página (regra em `.claude/rules/site.md`).
- O GitHub, que hospeda a página, registra o IP de quem visita, por segurança. Não temos acesso a isso, e a página avisa.
- Sem contador, não se sabe quantas pessoas visitam; o sinal continua sendo downloads, estrelas e relatos.
- No endereço provisório, o `robots.txt` não vale (os buscadores só o leem na raiz do domínio); passa a valer no SITE2.

## Riscos aceitos

- A página fica desatualizada se uma versão mudar o que ela afirma: a conferência pega link quebrado, não promessa velha.
- A SignPath não fala de doações nos termos (conferido em 2027-01-02); reler antes do SS1.
