// L1 gallery checks (UX1, ADR 0048): alignment, accessibility (axe-core), visible focus and targets,
// in both themes. Usage: npm test (add -- --save to also write the pages to out/ for a look).
import { mkdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import AxeBuilder from '@axe-core/playwright';
import { chromium } from 'playwright';
import { galleryPage } from './page.mjs';

const MAX_OFFSET = 2;
// references/components.md; every other focusable element needs the WCAG 2.5.8 minimum of 24 x 24.
const TARGETS = [['.btn.sm', 36], ['.btn', 44], ['.nav', 44], ['.oi', 48], ['.ovl-tabs .tab', 48], ['.icon-btn', 36]];

function misaligned(maxOffset) {
  const ITEMS = 'svg.i, .pad, .kbd, .chip, .badge, .dot, .status-ico, .toggle, .check, .ico, .mon, .spin, .step .n';
  const errors = [];
  const center = (rect) => (rect.top + rect.bottom) / 2;
  const textRect = (root) => {
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let top = Infinity;
    let bottom = -Infinity;
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      // Text inside an icon box (glyph letter, step number) belongs to the item, not to the line.
      const owner = node.parentElement.closest(ITEMS);
      if (!node.textContent.trim() || (owner && owner !== root && root.contains(owner))) continue;
      const range = document.createRange();
      range.selectNodeContents(node);
      for (const rect of range.getClientRects()) {
        top = Math.min(top, rect.top);
        bottom = Math.max(bottom, rect.bottom);
      }
    }
    return top < bottom ? { top, bottom } : null;
  };
  for (const row of document.querySelectorAll('[data-align]')) {
    const text = textRect(row.querySelector('[data-text]') ?? row);
    if (!text) continue;
    for (const item of row.querySelectorAll(ITEMS)) {
      // Only the items of this row: nested rows and items inside other items are checked on their own.
      const nested = item.parentElement.closest(`${ITEMS}, [data-align]`);
      if (nested && nested !== row && row.contains(nested)) continue;
      const offset = Math.abs(center(item.getBoundingClientRect()) - center(text));
      if (offset > maxOffset) {
        errors.push(`alinhamento: .${item.getAttribute('class').replaceAll(' ', '.')} em "${row.textContent.trim().slice(0, 30)}" fora ${offset.toFixed(1)} px`);
      }
    }
  }
  return { rows: document.querySelectorAll('[data-align]').length, errors };
}

function smallTargets(targets) {
  const errors = [];
  for (const element of document.querySelectorAll('button, [tabindex]')) {
    const { width, height } = element.getBoundingClientRect();
    const rule = targets.find(([selector]) => element.matches(selector));
    const minimum = rule ? rule[1] : 24;
    if (height < minimum - 0.5 || width < 24) {
      errors.push(`alvo: .${element.className.replaceAll(' ', '.')} "${(element.getAttribute('aria-label') ?? element.textContent).trim().slice(0, 30)}" mede ${Math.round(width)} × ${Math.round(height)} px, mínimo ${minimum}`);
    }
  }
  return errors;
}

// Defect of the design system accepted until E18 (decision of 2026-12-05, PR #180): the pressed
// segmented option replaces the focus ring with its shadow. It fails here once it is fixed.
const KNOWN_NO_RING = '.segctl button[aria-pressed="true"]';

// Runs in the page: does the element that has the keyboard focus show the solid 3 px ring?
function focusState(knownSelector) {
  const element = document.activeElement;
  if (!element || element === document.body) return null;
  const style = getComputedStyle(element);
  const ring = getComputedStyle(document.documentElement).getPropertyValue('--color-focus').trim();
  const probe = document.createElement('i');
  probe.style.color = ring;
  document.body.append(probe);
  const color = getComputedStyle(probe).color;
  probe.remove();
  const outline = style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) >= 3 && style.outlineColor === color;
  const shadow = style.boxShadow.includes(`${color} 0px 0px 0px 3px`);
  const index = [...document.querySelectorAll('button, [tabindex]')].indexOf(element);
  const name = element.className ? `.${element.className.replaceAll(' ', '.')}` : `${element.parentElement.className} > ${element.tagName.toLowerCase()}`;
  const known = !!knownSelector && element.matches(knownSelector);
  return { index, known, visible: outline || shadow, name: `${name} "${element.textContent.trim().slice(0, 30)}"` };
}

async function checkFocus(page, knownSelector) {
  const total = await page.locator('button, [tabindex]').count();
  const seen = new Set();
  const errors = [];
  for (let press = 0; press < total + 5 && seen.size < total; press++) {
    await page.keyboard.press('Tab');
    const state = await page.evaluate(focusState, knownSelector);
    if (!state || seen.has(state.index)) continue;
    seen.add(state.index);
    if (state.known && state.visible) errors.push(`foco: exceção sem uso: ${state.name}`);
    else if (!state.known && !state.visible) errors.push(`foco: ${state.name} sem contorno de 3 px`);
  }
  if (seen.size < total) errors.push(`foco: só ${seen.size} de ${total} controles alcançados com Tab`);
  return errors;
}

// A check that cannot fail proves nothing: each one must catch a page broken on purpose.
async function selfTest(context) {
  const page = await context.newPage();
  await page.setContent(`<!doctype html><html lang="pt-BR"><title>t</title><style>:root{--color-focus:#000}
    .chip{display:inline-block;position:relative;top:9px}button{width:10px;height:10px;outline:none;border:0}</style>
    <p data-align><span class="chip">a</span><span>texto</span></p><button></button>`);
  const caught = [
    (await page.evaluate(misaligned, MAX_OFFSET)).errors,
    await page.evaluate(smallTargets, TARGETS),
    await checkFocus(page),
    (await new AxeBuilder({ page }).analyze()).violations,
  ];
  await page.close();
  return caught.every((errors) => errors.length > 0);
}

const save = process.argv.includes('--save');
const browser = await chromium.launch();
let failures = 0;
try {
  const context = await browser.newContext();
  // AxeBuilder needs a page that belongs to an explicit context.
  if (!await selfTest(context)) {
    console.log('::error::galeria: o autoteste não pegou a página quebrada de propósito');
    failures++;
  }
  await context.close();
  for (const theme of ['dark', 'light']) {
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 }, reducedMotion: 'reduce' });
    const page = await context.newPage();
    const html = galleryPage(theme);
    await page.setContent(html, { waitUntil: 'load' });
    if (save) {
      mkdirSync(new URL('out/', import.meta.url), { recursive: true });
      writeFileSync(new URL(`out/galeria-${theme}.html`, import.meta.url), html);
      await page.screenshot({ path: fileURLToPath(new URL(`out/galeria-${theme}.png`, import.meta.url)), fullPage: true });
    }
    const alignment = await page.evaluate(misaligned, MAX_OFFSET);
    const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
    const errors = [
      ...alignment.errors,
      ...axe.violations.flatMap((v) => v.nodes.map((n) => `axe: ${v.id} em ${n.target.join(' ')}: ${(n.any[0] ?? n.all[0] ?? n.none[0])?.message ?? v.help}`)),
      ...await page.evaluate(smallTargets, TARGETS),
      ...await checkFocus(page, KNOWN_NO_RING),
    ];
    console.log(`L1 galeria (${theme}): ${alignment.rows} linhas alinhadas conferidas, ${errors.length} problema(s) (1 exceção de foco até o E18)`);
    for (const error of errors) console.log(`::error::${theme} · ${error.replaceAll('\n', ' ').slice(0, 180)}`);
    failures += errors.length;
    await context.close();
  }
} finally {
  await browser.close();
}
process.exit(failures ? 1 : 0);
