// A tiny in-page test runner (no framework download). Tests run one after another; results and the
// PASS/FAIL counts are written into the page (#summary, #results) so a headless browser can dump them.

const tests = [];
export function test(name, fn) { tests.push({ name, fn }); }

export class AssertionError extends Error {}
export function ok(cond, msg = 'expected true') { if (!cond) throw new AssertionError(msg); }
export function eq(actual, expected, msg = '') {
  const a = JSON.stringify(actual), e = JSON.stringify(expected);
  if (a !== e) throw new AssertionError(`${msg ? `${msg}: ` : ''}expected ${e}, got ${a}`);
}

export async function run() {
  const results = document.getElementById('results');
  const summary = document.getElementById('summary');
  let pass = 0, fail = 0;
  for (const t of tests) {
    const line = document.createElement('div');
    try {
      await t.fn();
      pass++;
      line.className = 'pass';
      line.textContent = `PASS  ${t.name}`;
    } catch (err) {
      fail++;
      line.className = 'fail';
      line.textContent = `FAIL  ${t.name} :: ${err && err.message ? err.message : err}`;
    }
    results.append(line);
    document.getElementById('sandbox').replaceChildren();
  }
  summary.textContent = `PASS: ${pass} FAIL: ${fail} TOTAL: ${tests.length}`;
  summary.className = fail ? 'fail' : 'pass';
  document.title = `${fail ? 'FAIL' : 'PASS'} ${pass}/${tests.length}`;
  return { pass, fail };
}
