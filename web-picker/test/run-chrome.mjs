// Runs test/picker.test.html in headless Chrome and prints the PASS/FAIL counts (exit code 1 on failure).
// No downloads: uses an installed Chrome, Node's built-in WebSocket (Node 22+) and the DevTools protocol.
// The libraries folder is served on 127.0.0.1 (random free port) by this script, so ES modules and the import
// map load exactly as on a web server. Chrome is closed with Browser.close at the end.
//
//   node test/run-chrome.mjs [--profile <new empty folder>] [--chrome <chrome path>] [--screenshot <out.png>]
//        [--file]        load the page over file:// instead (adds --allow-file-access-from-files)
//        [--no-sandbox]  pass --no-sandbox to Chrome (CI containers running as root)
//
// Without --profile a temporary profile folder is created and deleted afterwards; a given --profile is left
// in place for the caller to delete.

import { spawn } from 'node:child_process';
import { createServer } from 'node:http';
import { readFile, stat, mkdir, mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve, extname, dirname, sep } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const librariesRoot = resolve(here, '..', '..');
const args = process.argv.slice(2);
const opt = (name, fallback) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : fallback; };
const flag = (name) => args.includes(name);
const chrome = opt('--chrome', process.platform === 'win32'
  ? 'C:/Program Files/Google/Chrome/Application/chrome.exe'
  : (process.platform === 'darwin' ? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome' : 'google-chrome'));
const givenProfile = opt('--profile');
const screenshot = opt('--screenshot');
const useFile = flag('--file');

const TYPES = { '.html': 'text/html; charset=utf-8', '.mjs': 'text/javascript; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.json': 'application/json', '.png': 'image/png', '.svg': 'image/svg+xml' };

function serve() {
  return new Promise((ok) => {
    const server = createServer(async (req, res) => {
      try {
        const path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
        const file = resolve(librariesRoot, `.${path}`);
        if (!file.startsWith(librariesRoot + sep)) { res.writeHead(403).end(); return; }
        const s = await stat(file);
        if (!s.isFile()) { res.writeHead(404).end(); return; }
        res.writeHead(200, { 'content-type': TYPES[extname(file)] || 'application/octet-stream', 'cache-control': 'no-store' });
        res.end(await readFile(file));
      } catch { res.writeHead(404).end(); }
    });
    server.listen(0, '127.0.0.1', () => ok(server));
  });
}

function cdp(wsUrl) {
  const ws = new WebSocket(wsUrl);
  let id = 0;
  const pending = new Map();
  ws.addEventListener('message', (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) {
      const { ok, fail } = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.error) fail(new Error(msg.error.message)); else ok(msg.result);
    } else if (msg.method === 'Runtime.exceptionThrown') {
      const d = msg.params.exceptionDetails;
      console.log(`page error: ${d.exception && d.exception.description ? d.exception.description : d.text}`);
    } else if (msg.method === 'Log.entryAdded' && msg.params.entry.level === 'error') {
      console.log(`page log: ${msg.params.entry.text} ${msg.params.entry.url || ''}`);
    }
  });
  const ready = new Promise((ok, fail) => { ws.addEventListener('open', ok); ws.addEventListener('error', fail); });
  const send = (method, params = {}, sessionId) => new Promise((ok, fail) => {
    const m = { id: ++id, method, params };
    if (sessionId) m.sessionId = sessionId;
    pending.set(m.id, { ok, fail });
    ws.send(JSON.stringify(m));
  });
  return { ready, send, close: () => ws.close() };
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function main() {
  const profile = givenProfile || await mkdtemp(join(tmpdir(), 'np-picker-chrome-'));
  await mkdir(profile, { recursive: true });
  const server = useFile ? null : await serve();
  const base = server ? `http://127.0.0.1:${server.address().port}` : null;
  const pageUrl = (rel) => (base ? `${base}/${rel}` : pathToFileURL(join(librariesRoot, rel)).href);

  const chromeArgs = ['--headless=new', '--disable-gpu', `--user-data-dir=${profile}`, '--remote-debugging-port=0',
    '--no-first-run', '--no-default-browser-check', '--disable-extensions', 'about:blank'];
  if (useFile) chromeArgs.splice(3, 0, '--allow-file-access-from-files');
  if (flag('--no-sandbox')) chromeArgs.splice(3, 0, '--no-sandbox');
  const child = spawn(chrome, chromeArgs, { stdio: 'ignore' });
  child.on('error', (e) => { console.error(`cannot start Chrome: ${e.message}`); process.exit(2); });

  const portFile = join(profile, 'DevToolsActivePort');
  let wsUrl = null;
  for (let i = 0; i < 300 && !wsUrl; i++) {
    if (existsSync(portFile)) {
      const [port, path] = readFileSync(portFile, 'utf8').split(/\r?\n/);
      if (port && path) wsUrl = `ws://127.0.0.1:${port}${path}`;
    }
    if (!wsUrl) await sleep(100);
  }
  if (!wsUrl) { console.error('Chrome did not open the DevTools port'); process.exit(2); }

  const c = cdp(wsUrl);
  await c.ready;
  let exitCode = 0;
  try {
    const open = async (url, width = 1280, height = 900) => {
      const { targetId } = await c.send('Target.createTarget', { url: 'about:blank' });
      const { sessionId } = await c.send('Target.attachToTarget', { targetId, flatten: true });
      await c.send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false }, sessionId);
      await c.send('Page.enable', {}, sessionId);
      await c.send('Runtime.enable', {}, sessionId);
      await c.send('Log.enable', {}, sessionId);
      await c.send('Page.navigate', { url }, sessionId);
      return sessionId;
    };
    const evaluate = async (sessionId, expression) => {
      const r = await c.send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true }, sessionId);
      return r.result ? r.result.value : undefined;
    };

    const testUrl = pageUrl('web-picker/test/picker.test.html');
    console.log(`page: ${testUrl}`);
    const s = await open(testUrl);
    let summary = '';
    for (let i = 0; i < 300; i++) {
      summary = await evaluate(s, "document.getElementById('summary') ? document.getElementById('summary').textContent : ''").catch(() => '');
      if (summary && summary.startsWith('PASS:')) break;
      await sleep(100);
    }
    const lines = await evaluate(s, "[...document.querySelectorAll('#results div')].map(d => d.textContent).join('\\n')");
    console.log(lines || '(no results: the page did not run; check the browser console)');
    console.log(summary || 'NO SUMMARY');
    if (!/FAIL: 0\b/.test(summary || '')) exitCode = 1;

    if (screenshot) {
      const d = await open(pageUrl('web-picker/demo/index.html') + '#open', 1280, 900);
      await sleep(1500);
      const h = await evaluate(d, 'Math.ceil(document.documentElement.scrollHeight)');
      await c.send('Emulation.setDeviceMetricsOverride', { width: 1280, height: Math.min(h || 900, 4000), deviceScaleFactor: 1, mobile: false }, d);
      await sleep(500);
      const shot = await c.send('Page.captureScreenshot', { format: 'png' }, d);
      writeFileSync(screenshot, Buffer.from(shot.data, 'base64'));
      console.log(`screenshot: ${screenshot}`);
    }
  } finally {
    await c.send('Browser.close').catch(() => {});
    c.close();
    if (server) server.close();
  }
  if (!givenProfile) {
    await sleep(1500);
    await rm(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 500 }).catch(() => {});
  }
  process.exit(exitCode);
}

main().catch((e) => { console.error(e); process.exit(2); });
