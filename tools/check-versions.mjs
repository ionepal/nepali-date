// Fails unless every package declares the same version, and (if given) it equals the release tag.
//   node tools/check-versions.mjs [1.2.3]
import { readFileSync } from 'node:fs';

const read = (f) => readFileSync(f, 'utf8');
const found = {
  'js/package.json': JSON.parse(read('js/package.json')).version,
  'dotnet-desktop WinForms (csproj)': /<Version>([^<]+)<\/Version>/.exec(read('dotnet-desktop/src/IoNepal.NepaliDate.WinForms/IoNepal.NepaliDate.WinForms.csproj'))?.[1],
  'dotnet-desktop Wpf (csproj)': /<Version>([^<]+)<\/Version>/.exec(read('dotnet-desktop/src/IoNepal.NepaliDate.Wpf/IoNepal.NepaliDate.Wpf.csproj'))?.[1],
  'dotnet-blazor (csproj)': /<Version>([^<]+)<\/Version>/.exec(read('dotnet-blazor/src/IoNepal.NepaliDate.Blazor/IoNepal.NepaliDate.Blazor.csproj'))?.[1],
  'dotnet (csproj)': /<Version>([^<]+)<\/Version>/.exec(read('dotnet/src/IoNepal.NepaliDate/IoNepal.NepaliDate.csproj'))?.[1],
  'java/build.gradle.kts': /^version = "([^"]+)"/m.exec(read('java/build.gradle.kts'))?.[1],
  'dart/pubspec.yaml': /^version: (\S+)/m.exec(read('dart/pubspec.yaml'))?.[1],
  'python/pyproject.toml': /^version = "([^"]+)"/m.exec(read('python/pyproject.toml'))?.[1],
  'rust/Cargo.toml': /^version = "([^"]+)"/m.exec(read('rust/Cargo.toml'))?.[1],
  'CHANGELOG.md': /^## (\d+\.\d+\.\d+)/m.exec(read('CHANGELOG.md'))?.[1],
};
const want = process.argv[2] ?? found['js/package.json'];
let bad = 0;
for (const [f, v] of Object.entries(found)) { const ok = v === want; if (!ok) bad++; console.log(ok ? 'ok  ' : 'DIFF', f, v); }
console.log(bad ? `${bad} version(s) differ from ${want}` : `all packages are ${want}`);
process.exit(bad ? 1 : 0);
