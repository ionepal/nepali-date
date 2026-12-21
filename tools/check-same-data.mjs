// Checks that every language's generated data file carries exactly the month table in data/bs-months.json
// (the frozen Surya-Dhruva 1.0 table). Run from the repository root: node tools/check-same-data.mjs
import { readFileSync } from 'node:fs';

const D = JSON.parse(readFileSync('data/bs-months.json', 'utf8'));
const FILES = ['js/src/data.mjs', 'dotnet/src/IoNepal.NepaliDate/Data.g.cs', 'java/src/main/java/com/ionepal/nepalidate/Data.java',
  'dart/lib/src/data.dart', 'swift/Sources/IoNepalNepaliDate/Data.swift', 'python/src/ionepal_nepali_date/_data.py',
  'php/src/Data.php', 'go/data.go', 'rust/src/data.rs'];
let bad = 0;
for (const f of FILES) {
  const text = readFileSync(f, 'utf8');
  const table = (text.match(/[0-3]{10,}/g) ?? []).join(''); // the table is the only long run of digits 0-3
  const ok = table === D.months && text.includes(String(D.anchorJdn)) && text.includes(D.version);
  console.log(ok ? 'same' : 'DIFFERENT', f);
  if (!ok) bad++;
}
// SQL: rebuild the table from the rows (bs_year, bs_month, days, start_jdn)
for (const f of ['sql/sqlserver/install.sql', 'sql/postgresql/install.sql', 'sql/mysql/install.sql']) {
  const rows = [...readFileSync(f, 'utf8').matchAll(/\((\d{4}),\s*(\d{1,2}),\s*(\d\d),\s*(\d{7})\)/g)].map((m) => m.slice(1).map(Number));
  let table = '', jdn = D.anchorJdn, ok = rows.length === D.months.length;
  for (const [y, m, days, start] of rows) { table += String(days - 29); if (start !== jdn) ok = false; jdn += days; }
  ok = ok && table === D.months;
  console.log(ok ? 'same' : 'DIFFERENT', f, `(${rows.length} rows)`);
  if (!ok) bad++;
}
console.log(bad ? `${bad} file(s) differ` : `all files carry the ${D.rule} table, data ${D.version}`);
process.exit(bad ? 1 : 0);
