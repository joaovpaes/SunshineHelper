// Checks of the project page (SITE1, ADR 0072): both languages, both themes and four widths, with axe-core, no sideways
// scroll, a visible focus on every link, and the theme button and the device picker working without any script.
// Usage: node site.mjs [--save]            check (--save also writes the pictures to out/)
//        node site.mjs --cover             write again the pictures the social networks show (site/assets/capa-*.png)
//        node site.mjs --webp in.png out.webp height    a screen of the app for the page, cut at that height
import { createServer } from 'node:http';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { extname, join, normalize, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import AxeBuilder from '@axe-core/playwright';
import { chromium } from 'playwright';

const ROOT = fileURLToPath(new URL('../../../site/', import.meta.url));
const OUT = fileURLToPath(new URL('./out/', import.meta.url));
const TYPES = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.svg': 'image/svg+xml', '.webp': 'image/webp', '.png': 'image/png', '.ico': 'image/x-icon' };
const PAGES = [['pt', ''], ['en', 'en/']];
const WIDTHS = [1280, 1150, 820, 360];

const server = createServer((request, response) => {
  let path = normalize(join(ROOT, decodeURIComponent(new URL(request.url, 'http://x').pathname)));
  if (path.endsWith(sep)) path += 'index.html';
  try {
    if (!path.startsWith(ROOT)) throw new Error('outside');
    const body = readFileSync(path);
    response.writeHead(200, { 'Content-Type': TYPES[extname(path)] ?? 'application/octet-stream' }).end(body);
  } catch {
    response.writeHead(404).end();
  }
});
await new Promise((ready) => server.listen(0, '127.0.0.1', ready));
const base = `http://127.0.0.1:${server.address().port}/`;
const browser = await chromium.launch();

async function check(language, path, theme, width) {
  const errors = [];
  const context = await browser.newContext({ viewport: { width, height: 800 }, colorScheme: theme, reducedMotion: 'reduce' });
  const page = await context.newPage();
  page.on('console', (message) => { if (message.type() === 'error') errors.push(`console: ${message.text()}`); });
  page.on('response', (response) => { if (!response.ok()) errors.push(`${response.status()}: ${response.url()}`); });
  page.on('request', (request) => { if (!request.url().startsWith(base)) errors.push(`pedido para fora: ${request.url()}`); });
  await page.goto(base + path, { waitUntil: 'networkidle' });
  await page.evaluate(() => document.querySelectorAll('details').forEach((d) => { d.open = true; }));

  const axe = await new AxeBuilder({ page }).analyze();
  for (const violation of axe.violations) errors.push(`axe ${violation.id}: ${violation.nodes.map((n) => n.target.join(' ')).slice(0, 3).join(' | ')}`);

  const wide = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
  if (wide > 0) errors.push(`a página passa ${wide} px da largura`);

  const unfocused = await page.evaluate(() => [...document.querySelectorAll('a:not(.pular), summary')].filter((element) => {
    if (!element.checkVisibility()) return false;
    element.focus({ focusVisible: true });
    const style = getComputedStyle(element);
    return style.outlineStyle === 'none' || parseFloat(style.outlineWidth) < 3 || style.outlineColor === 'rgba(0, 0, 0, 0)';
  }).map((element) => element.textContent.trim().slice(0, 30)));
  for (const name of unfocused) errors.push(`foco sem contorno: ${name}`);

  // The theme button turns the page to the other theme, and back.
  const background = () => page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--color-bg').trim());
  const colors = theme === 'dark' ? ['#0F0F10', '#F2F2F2', '#0F0F10'] : ['#F2F2F2', '#0F0F10', '#F2F2F2'];
  for (const [press, expected] of colors.entries()) {
    if (press > 0) await page.locator('.tema').click();
    if (await background() !== expected) errors.push(`botão de tema, toque ${press}: fundo ${await background()}, esperado ${expected}`);
  }

  // The picture is to scale: 3840 pixels are the full width.
  const full = (await page.locator('.escala').boundingBox()).width;
  for (const [id, pixels] of [['ap-celular', 1920], ['ap-portatil', 1280], ['ap-nenhum', 2560], ['ap-tv', 3840]]) {
    await page.locator(`label[for=${id}]`).click();
    await page.waitForTimeout(50);
    const { width: drawn } = await page.locator('.tela').boundingBox();
    if (Math.abs(drawn - (full * pixels) / 3840) > 1) errors.push(`${id}: a tela mede ${Math.round(drawn)} px`);
    const label = (await page.locator('.tela b:visible').allTextContents()).join();
    if (!label.startsWith(`${pixels} ×`)) errors.push(`${id}: a tela mostra "${label}"`);
  }

  if (process.argv.includes('--save')) {
    mkdirSync(OUT, { recursive: true });
    await page.evaluate(() => { document.activeElement?.blur(); document.querySelectorAll('details').forEach((d, i) => { d.open = i === 0; }); });
    await page.locator('.foto img').scrollIntoViewIfNeeded();
    await page.locator('.foto img').evaluate((image) => image.decode());
    await page.evaluate(() => scrollTo(0, 0));
    await page.screenshot({ path: join(OUT, `site-${language}-${theme}-${width}.png`), fullPage: true });
  }
  await context.close();
  return errors.map((error) => `${language} ${theme} ${width}: ${error}`);
}

async function cover(language, path) {
  const context = await browser.newContext({ viewport: { width: 1200, height: 630 }, colorScheme: 'dark', reducedMotion: 'reduce', bypassCSP: true });
  const page = await context.newPage();
  await page.goto(base + path, { waitUntil: 'networkidle' });
  await page.addStyleTag({ content: '.topo nav,.idiomas,.tema,.itens,.dica,main>:not(.palco),.rodape{display:none!important}.palco{min-height:557px!important}' });
  await page.screenshot({ path: join(ROOT, 'assets', `capa-${language}.png`) });
  await context.close();
}

async function webp(from, to, height) {
  const page = await browser.newPage();
  const data = await page.evaluate(async ({ source, cut }) => {
    const image = new Image();
    image.src = source;
    await image.decode();
    const canvas = Object.assign(document.createElement('canvas'), { width: image.width, height: cut });
    canvas.getContext('2d').drawImage(image, 0, 0);
    return canvas.toDataURL('image/webp', 0.9);
  }, { source: `data:image/png;base64,${readFileSync(from, 'base64')}`, cut: Number(height) });
  writeFileSync(to, Buffer.from(data.split(',')[1], 'base64'));
}

let errors = [];
const at = process.argv.indexOf('--webp');
if (at > 0) {
  await webp(...process.argv.slice(at + 1, at + 4));
} else if (process.argv.includes('--cover')) {
  for (const [language, path] of PAGES) await cover(language, path);
} else {
  // One per width at a time: each combination has its own window.
  for (const [language, path] of PAGES) {
    for (const theme of ['dark', 'light']) {
      errors = errors.concat(...await Promise.all(WIDTHS.map((width) => check(language, path, theme, width))));
    }
  }
  console.log(errors.length ? errors.join('\n') : `página do projeto: ${PAGES.length * 2 * WIDTHS.length} combinações certas`);
}
await browser.close();
server.close();
process.exitCode = errors.length ? 1 : 0;
