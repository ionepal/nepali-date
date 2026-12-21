// Writes src/lib/np-date-picker.css from the Web Component's stylesheet, so both pickers share one design.
//   node scripts/sync-shared.mjs          write the file
//   node scripts/sync-shared.mjs --check  exit 1 if the file is out of date (for CI)
// The stylesheet is read from ../web-picker (this repository) or from the installed @ionepal/nepali-date-picker.
import { readFileSync, writeFileSync, existsSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const local = join(here, '..', '..', 'web-picker', 'src', 'styles.mjs');
const { PICKER_CSS } = existsSync(local)
  ? await import(pathToFileURL(local).href)
  : await import('@ionepal/nepali-date-picker/styles');

const target = join(here, '..', 'src', 'lib', 'np-date-picker.css');
const header = '/* Generated from @ionepal/nepali-date-picker src/styles.mjs by scripts/sync-shared.mjs. Do not edit. */\n';
const css = header + PICKER_CSS.trim() + '\n';

if (process.argv.includes('--check')) {
  const current = existsSync(target) ? readFileSync(target, 'utf8') : '';
  if (current !== css) { console.error('np-date-picker.css is out of date: run node scripts/sync-shared.mjs'); process.exit(1); }
  console.log('np-date-picker.css is up to date');
} else {
  mkdirSync(dirname(target), { recursive: true });
  writeFileSync(target, css);
  console.log(`wrote ${target}`);
}
