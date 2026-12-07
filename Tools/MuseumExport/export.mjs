import { createServer } from 'node:http';
import { mkdtemp, cp, mkdir, readFile, writeFile, rm } from 'node:fs/promises';
import { join, resolve, dirname, extname, sep } from 'node:path';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { spawn, execFileSync } from 'node:child_process';

const here = dirname(fileURLToPath(import.meta.url));
const verify = process.argv.includes('--verify');
const source = resolve(process.argv.slice(2).find(arg => !arg.startsWith('--')) ?? 'D:/t3s5/grafkom/project-eas');
const output = resolve(here, '../../Assets/MuseumGenerated');
const evidence = resolve(here, '../../Library/MuseumComparisons');
const workParent = resolve(process.env.MUSEUM_EXPORT_TEMP ?? tmpdir());
const work = await mkdtemp(join(workParent, 'museum-export-'));
const site = join(work, 'site');
const types = { '.html':'text/html', '.js':'text/javascript', '.mjs':'text/javascript', '.wasm':'application/wasm', '.jpg':'image/jpeg', '.png':'image/png' };
let browser;
let server;
async function writeChanged(path, bytes) {
  if ((await readFile(path).catch(() => null))?.equals(bytes)) return;
  await writeFile(path, bytes);
}
try {
  await cp(source, site, { recursive: true, filter: path => !['.git', 'node_modules'].includes(path.split(sep).at(-1)) });
  await mkdir(join(site, 'three'));
  execFileSync('tar.exe', ['-xzf', join(here, 'three-runtime.tgz'), '--strip-components=1', '-C', join(site, 'three')]);
  const models = join(site, 'scene/models.js');
  await writeFile(models, (await readFile(models, 'utf8')).replace('https://cdn.jsdelivr.net/npm/three@0.170.0/examples/jsm/libs/draco/gltf/', '/three/examples/jsm/libs/draco/gltf/'));
  const quiz = join(site, 'ui/mapQuiz.js');
  await writeFile(quiz, (await readFile(quiz, 'utf8')).replace('const LABELS =', 'export const LABELS ='));
  await cp(join(here, 'export-page.mjs'), join(site, 'export-page.mjs'));
  await writeFile(join(site, 'export.html'), '<!doctype html><meta charset=utf-8><script type=importmap>{"imports":{"three":"/three/build/three.module.js","three/addons/":"/three/examples/jsm/"}}</script><body>Exporting…<script type=module src="/export-page.mjs"></script>');
  const index = join(site, 'index.html');
  await writeFile(index, (await readFile(index, 'utf8')).replaceAll('https://cdn.jsdelivr.net/npm/three@0.170.0/', '/three/'));
  const main = join(site, 'main.js');
  if (verify) {
    await cp(join(here, 'verify-web.mjs'), join(site, 'verify-web.mjs'));
    await cp(join(evidence, 'visit-route.json'),join(site, 'visit-route.json'));
    await writeFile(main, (await readFile(main, 'utf8')).concat(
      '\nimport { verifyWeb } from "./verify-web.mjs";\nawait verifyWeb({ renderer, camera, controls, clock, progress, dialog, talkToCashier, inspect, quiz, completion, secret, secretStone, openSecret, roomTracker, onRoomEntered, exhibits, startInspect, pauseMenu, loop });\n'));
  }
  await mkdir(output, { recursive: true });
  await mkdir(evidence, { recursive: true });
  let done;
  const finished = new Promise((resolve, reject) => { done = { resolve, reject }; });
  server = createServer(async (req,res) => {
    try {
      const url = new URL(req.url, 'http://localhost');
      if (req.method === 'POST' && url.pathname.startsWith('/result/')) {
        const file = url.pathname.slice(8);
        if (!/^[a-zA-Z0-9-]+\.(png|glb|json|txt)$/.test(file)) throw Error('Invalid export name');
        const parts = [];
        for await (const part of req) parts.push(part);
        const bytes = Buffer.concat(parts);
        if (file === 'error.txt') done.reject(Error(bytes.toString()));
        else if (file === 'done.txt') done.resolve();
        else {
          const folder = file.startsWith('web-') ? evidence : output;
          await writeChanged(join(folder, file), bytes);
          console.log(file, bytes.length);
        }
        res.end('ok');
        return;
      }
      const file = resolve(site, '.' + decodeURIComponent(url.pathname));
      if (!file.startsWith(site + sep)) throw Error('Outside export workspace');
      res.setHeader('Content-Type', types[extname(file)] ?? 'application/octet-stream');
      res.end(await readFile(file));
    } catch (error) {
      res.statusCode = 404;
      res.end(error.message);
    }
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const port = server.address().port;
  const edge = process.env.MUSEUM_EDGE ?? 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
  browser = spawn(edge, ['--headless=new',
    '--enable-unsafe-swiftshader', '--use-angle=swiftshader', '--no-first-run',
    '--disable-background-networking', '--window-size=1600,900',
    '--user-data-dir=' + join(work, 'profile'), 'http://127.0.0.1:' + port + (verify?'/index.html':'/export.html')], { windowsHide:true, stdio:'ignore' });
  browser.on('error', done.reject);
  const timer = setTimeout(() => done.reject(Error('Browser export timed out')), 150000);
  try { await finished; } finally { clearTimeout(timer); }
  if (!verify) await cp(join(source, 'assets/audio'), join(output, 'Audio'), { recursive:true, filter:async (input,destination) => {
    if (extname(input)!=='.mp3') return true;
    const old = await readFile(destination).catch(() => null);
    return !old?.equals(await readFile(input));
  } });
  if (!verify) await writeChanged(join(output, 'tugas.png'),await readFile(join(source, 'assets/easter-egg/tugas.png')));
} finally {
  browser?.kill();
  server?.close();
  if (dirname(work) === workParent)
    await rm(work, { recursive:true, force:true, maxRetries:5, retryDelay:250 }).catch(error => console.warn(error.message));
}

