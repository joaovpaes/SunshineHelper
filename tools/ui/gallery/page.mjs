// Design system gallery: one page with every component of web/sunrise.css (UX1, ADR 0048).
// data-align marks a row whose icons, glyphs, keys and chips must be centred with its text;
// data-text marks the line to compare with when the row has more than one block of text.
import { readFileSync } from 'node:fs';

const skill = new URL('../../../.claude/skills/sunrise-ds/', import.meta.url);
const css = ['tokens/tokens.css', 'web/sunrise.css'].map((file) => readFileSync(new URL(file, skill), 'utf8'));

const icon = (extra = '') => `<svg class="i ${extra}" viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8"/><path d="M8 12h8"/></svg>`;
const pad = (name, extra = '') => `<span class="pad ${extra}" role="img" aria-label="botão ${name}">${name}</span>`;
const chip = (kind, text) => `<span class="chip ${kind}" data-align>${icon()}<span>${text}</span></span>`;
const button = (kind, text, inner = icon()) => `<button class="btn ${kind}" data-align>${inner}<span>${text}</span></button>`;
const toggle = (on, label) => `<button class="toggle" role="switch" aria-checked="${on}" aria-label="${label}"></button>`;

const row = (state, title, detail, actions) => `
<div class="row" data-align><span class="status-ico ${state}">${icon()}</span>
  <div><div class="t">${title}</div><div class="d">${detail}</div></div>
  <div class="r">${actions}</div></div>`;

const overlayItem = (title, detail, extra = '') => `
<button class="oi ${extra}" data-align><span class="ico">${icon('lg')}</span>
  <span><span class="t" style="display:block">${title}</span><span class="d" style="display:block">${detail}</span></span></button>`;

const tv = (extra, inner) => `<div class="tv ${extra}">${inner}</div>`;

const sections = {
  'Botões': `<div class="demo">${button('primary', 'Aplicar')}${button('secondary', 'Cancelar')}${button('ghost', 'Ver mais')}
    ${button('danger', 'Excluir')}${button('secondary sm', 'Editar')}${button('primary', 'Restaurar', `<span class="glyphs">${pad('A', 'a')}</span>`)}
    <button class="icon-btn" aria-label="Fechar">${icon()}</button></div>`,

  'Chips, badge e ponto': `<div class="demo">${chip('', 'Neutro')}${chip('ok', 'Ativo')}${chip('warn', 'Atenção')}${chip('danger', 'Erro')}
    ${chip('info', 'Transmitindo')}${chip('frozen', 'Congelado')}${chip('accent', 'Atual')}<span class="badge">3</span><span class="dot"></span></div>`,

  'Cards e tiles': `<div class="grid g3">
    <div class="card"><div class="card-head" data-align><span class="status-ico ok">${icon()}</span>
      <div><h3 data-text>Perfil da TV</h3><p class="sub">1080p com HDR</p></div>${button('secondary sm act', 'Editar')}</div>
      <p>Aplicado quando a TV conecta.</p><div class="foot">${button('primary', 'Aplicar')}</div></div>
    <div class="tile"><span class="ico info">${icon('lg')}</span><span class="lbl">Resolução</span><span class="val">3840 × 2160</span><span class="hint">Do aparelho</span></div>
    <div class="hero"><div><h2>Pronto</h2><p>O PC está como você deixou.</p></div></div></div>`,

  'Lista': `<div class="card"><div class="list">
    ${row('ok', 'Sunshine', 'Em execução', chip('ok', 'Certo'))}
    ${row('warn', 'RTSS', 'Precisa de permissão', button('secondary sm', 'Permitir'))}
    ${row('mute', 'Overlay pelo controle', 'View e Menu', toggle(true, 'Overlay pelo controle'))}
    ${row('info', 'Pausar o jogo', 'Opcional', toggle(false, 'Pausar o jogo'))}</div></div>`,

  'Navegação, segmentado, campo e perfil': `<div class="grid g3">
    <nav class="side" aria-label="Exemplo"><button class="nav" aria-current="page" data-align>${icon()}<span class="lbl">Início</span></button>
      <button class="nav" data-align>${icon()}<span class="lbl">Perfis</span><span class="badge">2</span></button></nav>
    <div><div class="segctl" role="group" aria-label="Resolução"><button aria-pressed="true">Seguir o cliente</button><button aria-pressed="false">Fixar</button></div>
      <div class="field"><label for="name">Nome</label><button class="select" id="name" data-align><span>Sala</span>${icon()}</button></div></div>
    <button class="prof" aria-pressed="true"><span class="top" data-align><span class="mon tv"><span class="n">1</span></span><span>TV da sala</span></span>
      <span class="d">Tela principal</span><span class="chips">${chip('accent', 'Padrão')}</span></button></div>`,

  'Callout e log': `<div class="callout" data-align="top">${icon('lg')}<div><b data-text>Informação</b><p>O Windows volta sozinho ao reiniciar.</p></div></div>
    <div class="callout warn" data-align="top">${icon('lg')}<div><b data-text>Atenção</b><p>O jogo continua aberto.</p></div></div>
    <div class="log" tabindex="0" role="log" aria-label="Log"><div class="l"><span class="tm">21:04</span><span class="lv-i">INFO</span><span class="ar">Tela</span><span>Perfil aplicado</span></div>
      <div class="l"><span class="tm">21:05</span><span class="lv-w">WARN</span><span class="ar">RTSS</span><span>Sem permissão</span></div>
      <div class="l"><span class="tm">21:06</span><span class="lv-e">ERRO</span><span class="ar">HDR</span><span>Falha ao ligar</span></div></div>`,

  'Glifos e teclas': `<div class="demo"><p data-align><span class="glyphs">${pad('A', 'a sm')}${pad('B', 'b sm')}${pad('X', 'x sm')}${pad('Y', 'y sm')}</span> <span>para escolher</span></p>
    <p data-align><span class="kbd">Esc</span> <span>para sair</span></p>
    <span class="combo" data-align>${pad('LB', 'bump')}<span class="plus">+</span>${pad('RB', 'bump')}<span class="note">segure</span></span>
    ${pad('A', 'a lg')}${pad('LS', 'n stick')}</div>`,

  'Assistente': `<div class="wiz"><div class="steps">
    <div class="step done" data-align><span class="n">1</span><span>Detectar</span><span class="bar"></span></div>
    <div class="step cur" data-align><span class="n">2</span><span>Propor</span><span class="bar"></span></div>
    <div class="step" data-align><span class="n">3</span><span>Aplicar</span><span class="bar"></span></div></div>
    <div class="wiz-body"><h2>Antes e depois</h2><p class="lead">Confira o que muda.</p><div class="grp">Tela</div>
      <div class="diff" data-align><span class="check">${icon()}</span><span>HDR</span><span class="from">desligado</span><span>→</span><span class="to">ligado</span></div>
      <div class="comp" data-align><span class="check lock">${icon()}</span><span class="status-ico info">${icon()}</span>
        <div><div class="t">Playnite</div><div class="d">Biblioteca de jogos</div></div><div class="tags">${chip('info', 'Obrigatório')}</div></div>
      <div class="progress" role="progressbar" aria-label="Progresso" aria-valuenow="40" aria-valuemin="0" aria-valuemax="100"><i style="width:40%"></i></div>
      <span class="spin" role="status" aria-label="Carregando"></span></div>
    <div class="wiz-foot">${button('secondary', 'Voltar')}<span class="spacer"></span>${button('primary', 'Continuar')}</div></div>`,

  'Overlay': tv('open', `<div class="ovl"><div class="ovl-tabs" data-align>${pad('LB', 'bump')}<div class="tabs" role="tablist" aria-label="Abas">
      <button class="tab" role="tab" aria-selected="true" aria-label="Início">${icon('lg')}</button>
      <button class="tab" role="tab" aria-selected="false" aria-label="Perfis">${icon('lg')}</button></div>${pad('RB', 'bump')}</div>
    <div class="ovl-head"><div class="st" data-align><span class="dot"></span><span>Transmitindo</span></div><h2>Jogo de exemplo</h2></div>
    <div class="ovl-body" tabindex="0" role="group" aria-label="Ações">${overlayItem('Voltar ao jogo', 'Fecha o overlay', 'f')}
      ${overlayItem('Fechar o jogo', 'Pede confirmação', 'danger')}</div>
    <div class="ovl-foot"><span data-align>${pad('A', 'a sm')}<span>Escolher</span></span><span data-align>${pad('B', 'b sm')}<span>Voltar</span></span></div></div>`),

  'Modal e aviso': tv('', `<div class="modal-bg on"><div class="modal" role="dialog" aria-label="Restaurar"><h3>Restaurar o PC?</h3><p>As telas voltam ao que eram.</p>
      <div class="acts">${button('secondary', 'Cancelar')}${button('primary', 'Restaurar')}</div></div></div>`) +
    tv('', `<div class="toast on"><div class="top" data-align>${icon('lg')}<b>Segure o combo</b></div>
      <div class="progress" role="progressbar" aria-label="Progresso" aria-valuenow="60" aria-valuemin="0" aria-valuemax="100"><i style="width:60%"></i></div>
      <div class="hint" data-align><span class="glyphs">${pad('LS', 'n sm')}${pad('RS', 'n sm')}</span><span>solte para cancelar</span></div></div>`),

  'Cortina de transição': tv('', `<div class="curtain on"><div class="curtain-brand" data-align>${icon('lg')}<span>SunshineHelper</span></div>
    <div class="curtain-body"><div class="curtain-cover" style="background:var(--color-accent)">Jogo</div><div class="curtain-text">
      <div class="eyebrow" data-align>${icon()}<span>Playnite</span></div><h2>Iniciando o jogo</h2><p class="lead">Preparando a tela.</p>
      <div class="progress ind" role="progressbar" aria-label="Iniciando"><i></i></div>
      <ul class="curtain-steps"><li class="ok" data-align><span class="st">${icon()}</span><span>Tela pronta</span></li>
        <li class="run" data-align><span class="st"><span class="spin"></span></span><span>Abrindo o jogo</span></li></ul></div></div>
    <div class="curtain-attn on" data-align>${icon('lg')}<div><b>O launcher pede atenção</b><p>Responda para continuar.</p></div>
      <div class="acts"><span data-align>${pad('A', 'a sm')}<span>Ver</span></span><span data-align>${pad('B', 'b sm')}<span>Cancelar</span></span></div></div></div>`),
};

export function galleryPage(theme) {
  const body = Object.entries(sections).map(([title, html]) => `<section><h2 class="grp">${title}</h2>${html}</section>`).join('');
  return `<!doctype html><html lang="pt-BR" data-theme="${theme}"><head><meta charset="utf-8"><title>Galeria Sunrise DS</title>
<style>${css.join('\n')}
main{max-width:1240px;margin:0 auto;padding:var(--space-12)}section{display:flex;flex-direction:column;gap:var(--space-4);margin-bottom:var(--space-8)}
.demo{display:flex;flex-wrap:wrap;gap:var(--space-4);align-items:center}</style></head><body><main><h1>Sunrise DS · ${theme}</h1>${body}</main></body></html>`;
}
