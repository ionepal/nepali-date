// Runs the shared conformance vectors (../../conformance/vectors.json) that every ionepal library must pass.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { NepaliDate, NepaliDateError, DATA_VERSION, CALENDAR_RULE, FIRST_YEAR, LAST_YEAR, MONTH_NAMES, WEEKDAY_NAMES, WEEKDAY_SHORT_NAMES } from '../src/index.mjs';

const V = JSON.parse(readFileSync(new URL('../../conformance/vectors.json', import.meta.url), 'utf8'));
const P = (s) => NepaliDate.parse(s);
const iso = (o) => `${String(o.year).padStart(4, '0')}-${String(o.month).padStart(2, '0')}-${String(o.day).padStart(2, '0')}`;
const fails = (f) => assert.throws(f, NepaliDateError);
const run = (list, f) => { for (const v of list) { if (v.error) fails(() => f(P(v.date), v.n)); else assert.equal(f(P(v.date), v.n).toString(), v.result, JSON.stringify(v)); } };

test('data and names', () => {
  assert.equal(DATA_VERSION, V.version);
  assert.equal(CALENDAR_RULE, V.rule);
  assert.deepEqual([FIRST_YEAR, LAST_YEAR], [V.firstYear, V.lastYear]);
  assert.equal(NepaliDate.MIN.toString(), V.min);
  assert.equal(NepaliDate.MAX.toString(), V.max);
  assert.deepEqual(MONTH_NAMES, V.names.months);
  assert.deepEqual(WEEKDAY_NAMES, V.names.weekdays);
  assert.deepEqual(WEEKDAY_SHORT_NAMES, V.names.weekdaysShort);
});
test('every year start', () => {
  V.yearStartJdn.forEach((j, i) => { if (i < V.yearStartJdn.length - 1) assert.equal(NepaliDate.of(V.firstYear + i, 1, 1).toJdn(), j); else assert.equal(NepaliDate.MAX.toJdn() + 1, j); });
});
test('conversions', () => {
  for (const v of V.conversions) {
    const d = P(v.bs), [y, m, dd] = v.ad.split('-').map(Number);
    assert.equal(d.toJdn(), v.jdn); assert.equal(iso(d.toAd()), v.ad); assert.equal(NepaliDate.fromAd(y, m, dd).toString(), v.bs);
    assert.equal(NepaliDate.fromJdn(v.jdn).toString(), v.bs);
    assert.deepEqual([d.weekday, d.dayOfYear, d.lengthOfMonth(), d.lengthOfYear()], [v.weekday, v.dayOfYear, v.lengthOfMonth, v.lengthOfYear]);
  }
  for (const [y, m, d] of V.invalidBs) { assert.equal(NepaliDate.isValid(y, m, d), false); fails(() => NepaliDate.of(y, m, d)); }
  for (const [y, m, d] of V.invalidAd) fails(() => NepaliDate.fromAd(y, m, d));
});
test('arithmetic', () => {
  run(V.plusDays, (d, n) => d.plusDays(n));
  run(V.plusMonths, (d, n) => d.plusMonths(n));
  run(V.plusYears, (d, n) => d.plusYears(n));
  run(V.withMonth, (d, n) => d.withMonth(n));
  run(V.withYear, (d, n) => d.withYear(n));
});
test('periods', () => {
  for (const v of V.period) {
    const a = P(v.from), b = P(v.to), p = a.periodUntil(b);
    assert.deepEqual([p.years, p.months, p.days, a.daysUntil(b), a.monthsUntil(b), a.yearsUntil(b)], [v.years, v.months, v.days, v.daysUntil, v.monthsUntil, v.yearsUntil], JSON.stringify(v));
  }
});
test('fiscal year', () => {
  for (const v of V.fiscal) {
    if ('fiscalYearStart' in v) { assert.equal(NepaliDate.fiscalYearStart(v.fiscalYearStart).toString(), v.start); assert.equal(NepaliDate.fiscalYearEnd(v.fiscalYearStart).toString(), v.end); continue; }
    const d = P(v.date);
    assert.deepEqual([d.fiscalYear, d.fiscalQuarter, d.fiscalYearLabel('en'), d.fiscalYearLabel('ne')], [v.fiscalYear, v.fiscalQuarter, v.labelEn, v.labelNe]);
  }
});
test('format and parse', () => {
  for (const v of V.format) { if (v.error) fails(() => P(v.date).format(v.pattern, v.lang)); else assert.equal(P(v.date).format(v.pattern, v.lang), v.result, JSON.stringify(v)); }
  for (const v of V.parse) { if (v.error) fails(() => NepaliDate.parse(v.text)); else assert.equal(NepaliDate.parse(v.text).toString(), v.result); }
});
test('month grid', () => {
  for (const v of V.monthGrid) assert.deepEqual(NepaliDate.monthGrid(v.year, v.month).map((w) => w.map((c) => (c ? c.day : 0))), v.weeks);
});
