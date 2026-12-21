// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Drives the running demo app (samples/BlazorDemo) in headless Chrome over the DevTools protocol and prints
// PASS/FAIL lines (exit code 1 on failure). No downloads: an installed Chrome and Node's built-in WebSocket (Node 22+).
// Adapted from web-picker/test/run-chrome.mjs.
//
//   node tests/browser/run-chrome.mjs --url http://127.0.0.1:5123 --profile <new empty folder>
//        [--chrome <chrome path>] [--screenshot <out.png>] [--no-sandbox]
//
// Start the demo first, e.g.  dotnet run --project samples/BlazorDemo --urls http://127.0.0.1:5123

import { spawn } from 'node:child_process';
import { mkdir } from 'node:fs/promises';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const args = process.argv.slice(2);
const opt = (name, fallback) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : fallback; };
const flag = (name) => args.includes(name);
const chrome = opt('--chrome', process.platform === 'win32'
  ? 'C:/Program Files/Google/Chrome/Application/chrome.exe'
  : (process.platform === 'darwin' ? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome' : 'google-chrome'));
const base = opt('--url', 'http://127.0.0.1:5123').replace(/\/$/, '');
const profile = opt('--profile');
const screenshot = opt('--screenshot');
if (!profile) { console.error('--profile <new empty folder> is required'); process.exit(2); }

let pass = 0, fail = 0;
function check(name, ok, detail = '') {
  if (ok) { pass++; console.log(`PASS ${name}`); } else { fail++; console.log(`FAIL ${name}${detail ? `  -- ${detail}` : ''}`); }
}
function eq(name, actual, expected) { check(name, actual === expected, `expected <${expected}>, got <${actual}>`); }

function cdp(wsUrl) {
  const ws = new WebSocket(wsUrl);
  let id = 0;
  const pending = new Map();
  ws.addEventListener('message', (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) {
      const { ok, fail: no } = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.error) no(new Error(msg.error.message)); else ok(msg.result);
    } else if (msg.method === 'Runtime.exceptionThrown') {
      const d = msg.params.exceptionDetails;
      console.log(`page error: ${d.exception && d.exception.description ? d.exception.description : d.text}`);
    } else if (msg.method === 'Log.entryAdded' && msg.params.entry.level === 'error') {
      console.log(`page log: ${msg.params.entry.text} ${msg.params.entry.url || ''}`);
    }
  });
  const ready = new Promise((ok, no) => { ws.addEventListener('open', ok); ws.addEventListener('error', no); });
  const send = (method, params = {}, sessionId) => new Promise((ok, no) => {
    const m = { id: ++id, method, params };
    if (sessionId) m.sessionId = sessionId;
    pending.set(m.id, { ok, fail: no });
    ws.send(JSON.stringify(m));
  });
  return { ready, send, close: () => ws.close() };
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const KEYS = {
  ArrowLeft: 37, ArrowUp: 38, ArrowRight: 39, ArrowDown: 40, PageUp: 33, PageDown: 34, Home: 36, End: 35,
  Enter: 13, Escape: 27, Tab: 9, ' ': 32,
};

async function main() {
  await mkdir(profile, { recursive: true });
  const chromeArgs = ['--headless=new', '--disable-gpu', `--user-data-dir=${profile}`, '--remote-debugging-port=0',
    '--no-first-run', '--no-default-browser-check', '--disable-extensions', 'about:blank'];
  if (flag('--no-sandbox')) chromeArgs.splice(3, 0, '--no-sandbox');
  const child = spawn(chrome, chromeArgs, { stdio: 'ignore' });
  child.on('error', (e) => { console.error(`cannot start Chrome: ${e.message}`); process.exit(2); });
  console.log(`chrome pid: ${child.pid}`);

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
  try {
    const { targetId } = await c.send('Target.createTarget', { url: 'about:blank' });
    const { sessionId: s } = await c.send('Target.attachToTarget', { targetId, flatten: true });
    await c.send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false }, s);
    await c.send('Page.enable', {}, s);
    await c.send('Runtime.enable', {}, s);
    await c.send('Log.enable', {}, s);

    const js = async (expression) => {
      const r = await c.send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true }, s);
      if (r.exceptionDetails) throw new Error(`${expression}: ${r.exceptionDetails.exception ? r.exceptionDetails.exception.description : r.exceptionDetails.text}`);
      return r.result ? r.result.value : undefined;
    };
    const waitFor = async (expression, ms = 8000) => {
      const end = Date.now() + ms;
      let v;
      while (Date.now() < end) {
        v = await js(expression).catch(() => undefined);
        if (v) return v;
        await sleep(50);
      }
      return v;
    };
    const text = (sel) => js(`(document.querySelector(${JSON.stringify(sel)})||{}).textContent`);
    const click = (sel) => js(`(() => { const e = document.querySelector(${JSON.stringify(sel)}); if (!e) throw new Error('no ' + ${JSON.stringify(sel)}); e.click(); return true; })()`);
    const key = async (k, modifiers = 0) => {
      const code = KEYS[k];
      const common = { key: k, code: k === ' ' ? 'Space' : k, windowsVirtualKeyCode: code, nativeVirtualKeyCode: code, modifiers };
      await c.send('Input.dispatchKeyEvent', { type: 'rawKeyDown', ...common }, s);
      if (k === 'Enter' || k === ' ') await c.send('Input.dispatchKeyEvent', { type: 'char', text: k === 'Enter' ? '\r' : ' ', ...common }, s);
      await c.send('Input.dispatchKeyEvent', { type: 'keyUp', ...common }, s);
      await sleep(150);
    };
    const type = async (sel, value) => {
      await js(`(() => { const e = document.querySelector(${JSON.stringify(sel)}); e.focus(); e.select(); return true; })()`);
      await c.send('Input.insertText', { text: value }, s);
      await js(`document.querySelector(${JSON.stringify(sel)}).blur()`);
      await sleep(250);
    };
    const active = () => js(`(() => { const a = document.activeElement; return a ? (a.dataset.iso || a.id || a.className) : ''; })()`);
    const title = (scope) => text(`${scope} .np-title-text`);
    const load = async (path) => {
      await c.send('Page.navigate', { url: `${base}${path}` }, s);
      await sleep(300);
    };

    // ---------------------------------------------------------------- static rendering
    await load('/static');
    await waitFor("document.querySelector('#static-picker input')");
    eq('static SSR: field shows the value', await js("document.querySelector('#static-picker input').value"), '15 Baisakh 2082');
    eq('static SSR: calendar title', await title('#static-calendar'), 'वैशाख २०८२');
    check('static SSR: selected day', await js("!!document.querySelector('#static-calendar .np-day.np-selected[data-iso=\"2082-01-15\"]')"));

    // ---------------------------------------------------------------- interactive page
    await load('/');
    check('interactive circuit ready', !!(await waitFor("document.getElementById('ready')", 20000)));
    eq('stylesheet loaded (calendar radius)', await js("getComputedStyle(document.querySelector('#cal-en .np-calendar')).borderTopLeftRadius"), '12px');
    eq('inline en title', await title('#cal-en'), 'Baisakh 2082');
    eq('2082 Baisakh 1 in column 2 (Monday)', await js("[...document.querySelectorAll('#cal-en .np-day')].findIndex(d => d.dataset.iso === '2082-01-01')"), 1);

    await click('#cal-en .np-day[data-iso="2082-01-20"]');
    await waitFor("document.querySelector('#cal-en-out').textContent.startsWith('2082-01-20')");
    check('click a day sets the value', (await text('#cal-en-out')).startsWith('2082-01-20'));
    check('clicked day selected', await js("document.querySelector('#cal-en .np-day[data-iso=\"2082-01-20\"]').classList.contains('np-selected')"));

    await click('#cal-en .np-next');
    await waitFor("document.querySelector('#cal-en .np-title-text').textContent === 'Jestha 2082'");
    eq('next month', await title('#cal-en'), 'Jestha 2082');
    check('MonthChanged reached the page', (await text('#cal-en-out')).includes('2082-02'));
    await click('#cal-en .np-prev');
    await waitFor("document.querySelector('#cal-en .np-title-text').textContent === 'Baisakh 2082'");
    eq('previous month', await title('#cal-en'), 'Baisakh 2082');

    // keyboard
    await js("document.querySelector('#cal-en .np-day[tabindex=\"0\"]').focus()");
    eq('focused day = selected day', await active(), '2082-01-20');
    const y0 = await js('window.scrollY');
    await key('ArrowRight');
    eq('ArrowRight moves focus', await active(), '2082-01-21');
    await key('ArrowDown');
    eq('ArrowDown moves a week', await active(), '2082-01-28');
    eq('arrow keys do not scroll the page', await js('window.scrollY'), y0);
    await key('PageDown');
    eq('PageDown next month', await title('#cal-en'), 'Jestha 2082');
    eq('PageDown keeps the day', await active(), '2082-02-28');
    await key('PageUp', 8);
    eq('Shift+PageUp previous year', await title('#cal-en'), 'Jestha 2081');
    await key('PageDown', 8);
    await key('Home');
    eq('Home = start of week (Sunday)', await js("document.activeElement.getAttribute('aria-label').split(',')[0]"), 'Sunday');
    await key('Enter');
    await sleep(200);
    check('Enter selects the focused day', (await text('#cal-en-out')).startsWith(await active()));
    check('focused day has accessible name', /^(Sunday|Monday|Tuesday|Wednesday|Thursday|Friday|Saturday), \d+ \w+ \d{4}/.test(await js("document.activeElement.getAttribute('aria-label')")));

    // month / year quick navigation
    await click('#cal-en .np-title');
    await waitFor("document.querySelector('#cal-en .np-month-grid')");
    eq('title opens month list', await js("document.querySelectorAll('#cal-en .np-month').length"), 12);
    await click('#cal-en .np-month[data-value="6"]');
    await waitFor("document.querySelector('#cal-en .np-title-text').textContent === 'Asoj 2082'");
    eq('choose month', await title('#cal-en'), 'Asoj 2082');
    await click('#cal-en .np-title');
    await waitFor("document.querySelector('#cal-en .np-month-grid')");
    await click('#cal-en .np-title');
    await waitFor("document.querySelector('#cal-en .np-year-grid')");
    await click('#cal-en .np-year[data-value="2085"]');
    await waitFor("document.querySelector('#cal-en .np-month-grid') && document.querySelector('#cal-en .np-title-text').textContent === '2085'");
    await click('#cal-en .np-month[data-value="1"]');
    await waitFor("document.querySelector('#cal-en .np-title-text').textContent === 'Baisakh 2085'");
    eq('choose year then month', await title('#cal-en'), 'Baisakh 2085');
    await click('#cal-en .np-today-btn');
    await waitFor("document.querySelector('#cal-en-out').textContent.startsWith('2082-01-03')");
    check('Today button', (await text('#cal-en-out')).startsWith('2082-01-03'));
    await click('#cal-en .np-clear-btn');
    await waitFor("document.querySelector('#cal-en-out').textContent.startsWith('none')");
    check('Clear button', (await text('#cal-en-out')).startsWith('none'));

    // limits, disabled days, decorations (Nepali)
    eq('ne title', await title('#cal-ne'), 'वैशाख २०८२');
    check('AD title', (await text('#cal-ne .np-ad-title')) === 'अप्रिल–मे २०२५');
    check('before MinDate disabled', await js("document.querySelector('#cal-ne .np-day[data-iso=\"2082-01-04\"]').getAttribute('aria-disabled') === 'true'"));
    await click('#cal-ne .np-day[data-iso="2082-01-20"]');
    await click('#cal-ne .np-day[data-iso="2082-01-04"]');
    await sleep(300);
    eq('disabled days cannot be chosen', await text('#cal-ne-out'), '2082-01-10');
    check('prev disabled at MinDate month', await js("document.querySelector('#cal-ne .np-prev').disabled"));
    eq('holiday tooltip in accessible name', await js("document.querySelector('#cal-ne .np-day[data-iso=\"2082-01-11\"]').getAttribute('aria-label')"), 'बिहीबार, ११ वैशाख २०८२, Festival');
    eq('dark theme class', await js("document.querySelector('#cal-hi').classList.contains('np-dark')"), true);
    eq('hi weekday header (Monday first)', await js("document.querySelector('#cal-hi .np-weekday').textContent"), 'सोम');

    // EditForm: required, typed invalid text, typed valid text, popup
    await click('#submit');
    await waitFor("document.querySelector('#s-form .validation-message')");
    eq('required message', await text('#s-form .validation-message'), 'Date of birth is required');
    await type('#dob', '2082-13-40');
    const msgs = "[...document.querySelectorAll('#s-form .validation-message')].map(e => e.textContent)";
    await waitFor(`${msgs}.includes('Enter a valid date, for example 2082-01-15')`);
    check('typed invalid date message', (await js(msgs)).includes('Enter a valid date, for example 2082-01-15'), JSON.stringify(await js(msgs)));
    eq('aria-invalid', await js("document.querySelector('#dob').getAttribute('aria-invalid')"), 'true');
    check('invalid CSS class', await js("document.querySelector('#dob').classList.contains('invalid')"));
    await type('#dob', '2082-02-05');
    await waitFor("document.querySelector('#form-out').textContent.startsWith('value: 2082-02-05')");
    check('typed valid date', (await text('#form-out')).startsWith('value: 2082-02-05 · AD: 2025-05-19'));
    eq('field shows display format', await js("document.querySelector('#dob').value"), '5 Jestha 2082');
    check('message cleared', !(await js("document.querySelector('#s-form .validation-message')")));
    await type('#dob', '२०८२-०२-०७');
    await waitFor("document.querySelector('#form-out').textContent.startsWith('value: 2082-02-07')");
    check('typed Devanagari digits', (await text('#form-out')).startsWith('value: 2082-02-07'));

    await click('#s-form .np-toggle');
    await waitFor("document.querySelector('#s-form .np-popup')");
    check('popup opens', !!(await js("document.querySelector('#s-form .np-popup')")));
    await waitFor("document.activeElement && document.activeElement.dataset.iso === '2082-02-07'");
    eq('focus moves into the popup', await active(), '2082-02-07');
    eq('combobox expanded', await js("document.querySelector('#dob').getAttribute('aria-expanded')"), 'true');
    await key('ArrowRight');
    await key('Enter');
    await waitFor("!document.querySelector('#s-form .np-popup')");
    check('popup closes after choosing', !(await js("document.querySelector('#s-form .np-popup')")));
    check('keyboard choice in popup', (await text('#form-out')).startsWith('value: 2082-02-08'));
    await waitFor("document.activeElement && document.activeElement.id === 'dob'");
    eq('focus returns to the field', await active(), 'dob');
    await key('ArrowDown');
    await waitFor("document.querySelector('#s-form .np-popup')");
    check('ArrowDown opens the popup', !!(await js("document.querySelector('#s-form .np-popup')")));
    await waitFor("document.activeElement && document.activeElement.dataset.iso");
    await key('Escape');
    await waitFor("!document.querySelector('#s-form .np-popup')");
    check('Escape closes the popup', !(await js("document.querySelector('#s-form .np-popup')")));
    await click('#s-form .np-toggle');
    await waitFor("document.querySelector('#s-form .np-popup')");
    await click('#s-form .np-backdrop');
    await waitFor("!document.querySelector('#s-form .np-popup')");
    check('click outside closes the popup', !(await js("document.querySelector('#s-form .np-popup')")));
    check('OnOpen/OnClose counted', (await text('#form-out')).endsWith('open/close: 3/3'));
    await click('#submit');
    await waitFor("document.querySelector('#form-out').textContent.includes('submitted: 2082-02-08')");
    check('valid submit', (await text('#form-out')).includes('submitted: 2082-02-08'));

    // range picker
    await click('#s-range .np-toggle');
    await waitFor("document.querySelector('#s-range .np-popup .np-day')");
    await click('#s-range .np-day[data-iso="2082-01-15"]');
    await sleep(300);
    check('range popup stays open after the start', !!(await js("document.querySelector('#s-range .np-popup')")));
    await click('#s-range .np-day[data-iso="2082-01-10"]');
    await waitFor("document.querySelector('#range-out').textContent === '2082-01-10 / 2082-01-15'");
    eq('range chosen (swapped)', await text('#range-out'), '2082-01-10 / 2082-01-15');
    check('range popup closes', !(await js("document.querySelector('#s-range .np-popup')")));
    eq('range field text', await js("document.querySelector('#range').value"), '10 Baisakh 2082 – 15 Baisakh 2082');
    await type('#range', '2082-03-01 - 2082-03-09');
    await waitFor("document.querySelector('#range-out').textContent === '2082-03-01 / 2082-03-09'");
    eq('typed range', await text('#range-out'), '2082-03-01 / 2082-03-09');

    // themed picker; keep its popup open for the screenshot
    await click('#s-themed .np-toggle');
    await waitFor("document.querySelector('#s-themed .np-popup .np-day')");
    eq('custom theme variable', await js("getComputedStyle(document.querySelector('#s-themed .np-root')).getPropertyValue('--np-primary').trim()"), '#8a1538');
    const box = await js("(() => { const r = document.querySelector('#s-themed .np-popup').getBoundingClientRect(); return [r.left, r.right, r.top, r.bottom].map(Math.round).join(','); })()");
    check('popup inside the viewport', box.split(',').map(Number).every((v, i) => (i % 2 === 0 ? v >= 0 : v <= (i === 1 ? 1280 : 100000))), box);
    await click('#s-themed .np-day[data-iso="2082-01-12"]');
    await waitFor("document.querySelector('#themed-out').textContent === '2082-01-12'");
    eq('ne picker value', await text('#themed-out'), '2082-01-12');
    eq('ne picker field text', await js("document.querySelector('#themed').value"), '१२ वैशाख २०८२');

    if (screenshot) {
      await click('#s-themed .np-toggle');
      await waitFor("document.querySelector('#s-themed .np-popup .np-day')");
      await js('window.scrollTo(0, 0)');
      const h = await js('Math.ceil(Math.max(document.documentElement.scrollHeight, document.body.scrollHeight))');
      await c.send('Emulation.setDeviceMetricsOverride', { width: 1280, height: Math.min(Math.max(h, 900), 3000), deviceScaleFactor: 1, mobile: false }, s);
      await sleep(600);
      const shot = await c.send('Page.captureScreenshot', { format: 'png' }, s);
      writeFileSync(screenshot, Buffer.from(shot.data, 'base64'));
      console.log(`screenshot: ${screenshot}`);
    }
  } catch (e) {
    fail++;
    console.log(`FAIL exception: ${e && e.stack ? e.stack : e}`);
  } finally {
    await c.send('Browser.close').catch(() => {});
    c.close();
  }
  console.log(`PASS: ${pass} FAIL: ${fail}`);
  process.exit(fail === 0 ? 0 : 1);
}

main().catch((e) => { console.error(e); process.exit(2); });
