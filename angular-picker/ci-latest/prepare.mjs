// Prepares this throwaway workspace: copies the library into projects/ngx-nepali-date-picker and packs the two
// sibling packages (../../js, ../../web-picker) into vendor/ as tarballs (no network). Run before npm install.
import { cpSync, mkdirSync, rmSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const ci = dirname(fileURLToPath(import.meta.url));
const lib = join(ci, '..');
const target = join(ci, 'projects', 'ngx-nepali-date-picker');
execFileSync(process.execPath, [join(lib, 'scripts', 'sync-shared.mjs'), '--check'], { stdio: 'inherit' });
rmSync(target, { recursive: true, force: true });
mkdirSync(target, { recursive: true });
for (const f of ['src', 'package.json', 'ng-package.json', 'tsconfig.lib.json', 'tsconfig.lib.prod.json', 'tsconfig.spec.json', 'LICENSE', 'README.md']) {
  if (existsSync(join(lib, f))) cpSync(join(lib, f), join(target, f), { recursive: true });
}
const vendor = join(ci, 'vendor');
mkdirSync(vendor, { recursive: true });
for (const pkg of ['js', 'web-picker']) {
  const args = ['pack', join(lib, '..', pkg), '--pack-destination', vendor];
  if (process.platform === 'win32') execFileSync('cmd.exe', ['/d', '/s', '/c', 'npm', ...args], { stdio: 'inherit' });
  else execFileSync('npm', args, { stdio: 'inherit' });
}
console.log('workspace ready: npm install && npm run build && npm test');
