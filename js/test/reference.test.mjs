// Independent checks of the reference library: hand-worked examples from SPEC.md and rules that must always hold.
// (conformance.test.mjs then checks it against the shared vectors, which every language uses.)
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { NepaliDate, NepaliDateError, adToBs, bsToAd, daysInMonth, toDevanagari, toAsciiDigits } from '../src/index.mjs';

const D = (s) => NepaliDate.parse(s);

test('examples from the specification', () => {
  const d = NepaliDate.of(2082, 1, 1);
  assert.equal(d.toJdn(), 2460780);
  assert.deepEqual(d.toAd(), { year: 2025, month: 4, day: 14 });
  assert.equal(d.weekday, 1); // Monday
  assert.equal(d.format('d MMMM yyyy, EEEE', 'ne'), '१ वैशाख २०८२, सोमबार');
  assert.equal(d.format('EEE dd/MM/yy'), 'Mon 01/01/82');
  assert.equal(d.format("d 'o''clock' ''"), "1 o'clock '");
  assert.deepEqual(adToBs(2025, 4, 14), { year: 2082, month: 1, day: 1 });
  assert.deepEqual(bsToAd(2082, 1, 1), { year: 2025, month: 4, day: 14 });
  assert.equal(D('2082-04-01').fiscalYear, 2082);
  assert.equal(D('2083-03-15').fiscalYear, 2082);
  assert.equal(D('2083-03-15').fiscalQuarter, 4);
  assert.equal(D('2082-04-01').fiscalQuarter, 1);
  assert.equal(D('2082-07-01').fiscalQuarter, 2);
  assert.equal(D('2082-10-01').fiscalQuarter, 3);
  assert.equal(D('2082-05-01').fiscalYearLabel(), '2082/83');
  assert.equal(D('2082-05-01').fiscalYearLabel('ne'), '२०८२/८३');
  assert.equal(D('2099-05-01').fiscalYearLabel(), '2099/00');
  assert.equal(NepaliDate.fiscalYearStart(2082).toString(), '2082-04-01');
  assert.equal(NepaliDate.fiscalYearEnd(2082).toString(), `2083-03-${daysInMonth(2083, 3)}`);
  assert.equal(NepaliDate.parse('२०८२/१/१').toString(), '2082-01-01');
  assert.equal(toAsciiDigits(toDevanagari('2082-01-31')), '2082-01-31');
});

test('month arithmetic clamps to the last day', () => {
  // find a 32-day month followed by a shorter one
  let y = 2000, m = 1;
  while (!(daysInMonth(y, m) === 32 && daysInMonth(y, m + 1) < 32)) { m++; if (m === 12) { m = 1; y++; } }
  const d = NepaliDate.of(y, m, 32);
  assert.equal(d.plusMonths(1).toString(), NepaliDate.of(y, m + 1, daysInMonth(y, m + 1)).toString());
  assert.equal(d.plusMonths(1).minusMonths(1).day, daysInMonth(y, m + 1)); // not back to 32: same as java.time
  assert.equal(NepaliDate.of(2082, 12, 15).plusMonths(1).toString(), '2083-01-15');
  assert.equal(NepaliDate.of(2082, 1, 15).minusMonths(1).toString(), '2081-12-15');
  assert.equal(NepaliDate.of(2082, 1, 15).plusMonths(-13).toString(), '2080-12-15');
  assert.equal(NepaliDate.of(2082, 1, 15).plusYears(10).toString(), '2092-01-15');
});

test('rules that always hold (random dates)', () => {
  let seed = 7;
  const rnd = (a, b) => { seed = (seed * 1103515245 + 12345) % 2147483648; return a + Math.floor((seed / 2147483648) * (b - a + 1)); };
  const lo = NepaliDate.of(1500, 1, 1).toJdn(), hi = NepaliDate.of(4500, 1, 1).toJdn();
  for (let i = 0; i < 20000; i++) {
    const a = NepaliDate.fromJdn(rnd(lo, hi)), n = rnd(-5000, 5000);
    // round trips
    assert.equal(NepaliDate.fromJdn(a.toJdn()).toString(), a.toString());
    assert.equal(NepaliDate.parse(a.toString()).toString(), a.toString());
    const ad = a.toAd(); assert.equal(NepaliDate.fromAd(ad.year, ad.month, ad.day).toString(), a.toString());
    assert.equal(NepaliDate.fromAd(a.toNative()).toString(), a.toString());
    // days
    const b = a.plusDays(n);
    assert.equal(a.daysUntil(b), n);
    assert.equal(b.minusDays(n).toString(), a.toString());
    assert.equal(Math.sign(a.compareTo(b)), Math.sign(0 - n));
    // the next day is the same month day+1, or the 1st of the next month
    const next = a.plusDays(1);
    if (a.day < a.lengthOfMonth()) assert.deepEqual([next.year, next.month, next.day], [a.year, a.month, a.day + 1]);
    else assert.equal(next.day, 1);
    // months
    const k = rnd(-500, 500), c = a.plusMonths(k);
    assert.equal((c.year * 12 + c.month) - (a.year * 12 + a.month), k);
    assert.equal(c.day, Math.min(a.day, c.lengthOfMonth()));
    // period: from + months + days gives the end, the parts have the same sign, and |months| < 12
    const p = a.periodUntil(b), total = p.years * 12 + p.months;
    if (n >= 0) {
      assert.equal(a.plusMonths(total).plusDays(p.days).toString(), b.toString());
      assert.ok(p.years >= 0 && p.months >= 0 && p.months < 12 && p.days >= 0);
      assert.ok(!a.plusMonths(total + 1).isBefore(b)); // the largest whole number of months (clamping can land exactly on b, as in java.time)
    } else {
      const q = b.periodUntil(a);
      assert.deepEqual([p.years, p.months, p.days], [0 - q.years, 0 - q.months, 0 - q.days]);
    }
    // day of year and weekday
    assert.equal(a.firstDayOfYear().plusDays(a.dayOfYear - 1).toString(), a.toString());
    assert.equal(a.plusDays(7).weekday, a.weekday);
    assert.equal(a.plusDays(1).weekday, (a.weekday + 1) % 7);
  }
});

test('month grid', () => {
  const g = NepaliDate.monthGrid(2082, 1);
  assert.equal(g[0].findIndex((c) => c), NepaliDate.of(2082, 1, 1).weekday);
  assert.equal(g.flat().filter(Boolean).length, daysInMonth(2082, 1));
  assert.ok(g.every((w) => w.length === 7) && g.length >= 5 && g.length <= 6);
});

test('errors', () => {
  for (const f of [() => NepaliDate.of(2082, 1, 33), () => NepaliDate.of(999, 1, 1), () => NepaliDate.MAX.plusDays(1), () => NepaliDate.MIN.minusDays(1),
    () => NepaliDate.fromAd(2025, 2, 29), () => NepaliDate.parse('2082-1-1-1'), () => NepaliDate.of(2082, 1, 1).format('h'), () => NepaliDate.of(2082, 1, 1).monthName('fr'),
    () => NepaliDate.of(2082, 1, 1).plusDays(1.5)]) assert.throws(f, NepaliDateError);
});

test('today is the date in Nepal (UTC + 5:45)', () => {
  // 2025-04-13 18:14:59 UTC = 23:59:59 in Nepal, still 31 Chaitra 2081; one second later it is 1 Baisakh 2082
  assert.equal(NepaliDate.today(Date.UTC(2025, 3, 13, 18, 14, 59)).toString(), '2081-12-31');
  assert.equal(NepaliDate.today(Date.UTC(2025, 3, 13, 18, 15, 0)).toString(), '2082-01-01');
});
