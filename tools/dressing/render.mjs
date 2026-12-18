// Renders the set-dressing preview views to PNGs with the preinstalled Chromium.
// Usage: node tools/dressing/render.mjs <three dir> <legs.csv> <placements.json> <views.json> <out dir> [finale.json] [start.json] [lamp.json]
// Pass '-' for a file to leave it out.
// views.json: [{"name": "...", "eye": [x, y, z], "target": [x, y, z], "fov": 60}] in game coordinates.
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const [threeDir, legs, placements, viewsFile, outDir, finale, start, lamp] = process.argv.slice(2);
const repo = path.resolve(path.dirname(new URL(import.meta.url).pathname), '../..');
const routes = {
  '/three/': threeDir + '/',
  '/models/village/': path.join(repo, 'tools/village/models') + '/',
  '/models/arctic/': path.join(repo, 'tools/arctic/models') + '/',
  '/models/santa/': path.join(repo, 'tools/santa') + '/',
  '/effects/': path.join(repo, 'SantasWorkshop/arctic') + '/',
};
const server = http.createServer((req, res) => {
  const url = decodeURIComponent(req.url.split('?')[0]);
  let file = null;
  if (url === '/') file = path.join(repo, 'tools/dressing/preview.html');
  else if (url === '/data/legs.csv') file = legs;
  else if (url === '/data/placements.json') file = placements;
  else if (url === '/data/finale.json' && finale && finale !== '-') file = finale;
  else if (url === '/data/start.json' && start && start !== '-') file = start;
  else if (url === '/data/lamp.json' && lamp && lamp !== '-') file = lamp;
  else for (const [prefix, dir] of Object.entries(routes)) if (url.startsWith(prefix)) file = path.join(dir, url.slice(prefix.length));
  if (!file || !fs.existsSync(file)) { res.writeHead(404); res.end(); return; }
  const type = file.endsWith('.js') ? 'text/javascript' : file.endsWith('.html') ? 'text/html' : file.endsWith('.png') ? 'image/png' : 'application/octet-stream';
  res.writeHead(200, { 'Content-Type': type });
  fs.createReadStream(file).pipe(res);
}).listen(0);
const port = server.address().port;
const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
page.on('console', m => { if (m.type() === 'error') console.error(m.text()); });
page.on('pageerror', e => console.error(e));
await page.goto(`http://localhost:${port}/`);
await page.waitForFunction('window.ready === true', null, { timeout: 600000 });
fs.mkdirSync(outDir, { recursive: true });
for (const v of JSON.parse(fs.readFileSync(viewsFile, 'utf8'))) {
  if (v.sleigh !== undefined) await page.evaluate(i => window.sleighAt(i), v.sleigh);
  if (v.wall !== undefined) await page.evaluate(t => window.wallAt(t), v.wall);
  await page.evaluate(([e, t, f]) => window.view(e[0], e[1], e[2], t[0], t[1], t[2], f), [v.eye, v.target, v.fov || 60]);
  await page.screenshot({ path: path.join(outDir, v.name + '.png') });
  console.log('rendered', v.name);
}
await browser.close();
server.close();
