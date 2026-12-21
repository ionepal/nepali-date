// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// The shared conformance checks (../../conformance/vectors.json), mirroring
// libraries/js/test/conformance.test.mjs. Pure Dart (no dart:io), so the same checks run on the
// Dart VM (test/conformance_test.dart) and compiled to JavaScript (test/web/conformance_web.dart).

import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

/// Counts of one conformance run.
class ConformanceResult {
  /// Checks per group.
  final Map<String, int> counts = {};

  /// Failed checks per group.
  final Map<String, int> failedCounts = {};

  /// The first failure messages (at most 50).
  final List<String> failures = [];

  /// Total checks.
  int get total => counts.values.fold(0, (a, b) => a + b);

  /// Total failures.
  int get failed => failedCounts.values.fold(0, (a, b) => a + b);

  /// A printable summary.
  String summary() {
    final sb = StringBuffer();
    for (final g in counts.keys) {
      sb.writeln('  ${g.padRight(16)} ${counts[g].toString().padLeft(6)} checks, ${failedCounts[g] ?? 0} failed');
    }
    sb.write('TOTAL $total checks, $failed failed');
    return sb.toString();
  }
}

/// Runs every vector; never throws.
ConformanceResult runConformance(Map<String, dynamic> v) {
  final r = ConformanceResult();
  var group = '';

  void check(bool ok, String what) {
    r.counts[group] = (r.counts[group] ?? 0) + 1;
    if (!ok) {
      r.failedCounts[group] = (r.failedCounts[group] ?? 0) + 1;
      if (r.failures.length < 50) r.failures.add('[$group] $what');
    }
  }

  void eq(Object? actual, Object? expected, String what) =>
      check(actual == expected, '$what: expected <$expected>, got <$actual>');

  void same(Object? Function() f, Object? expected, String what) {
    try {
      eq(f(), expected, what);
    } catch (e) {
      check(false, '$what: threw $e');
    }
  }

  void fails(Object? Function() f, String what) {
    try {
      final got = f();
      check(false, '$what: expected NepaliDateError, got <$got>');
    } on NepaliDateError {
      check(true, what);
    } catch (e) {
      check(false, '$what: expected NepaliDateError, threw ${e.runtimeType}: $e');
    }
  }

  String listStr(Object? o) => o is List ? '[${o.map(listStr).join(',')}]' : '$o';
  String iso(AdDate a) =>
      '${a.year.toString().padLeft(4, '0')}-${a.month.toString().padLeft(2, '0')}-${a.day.toString().padLeft(2, '0')}';
  NepaliDate p(Object? s) => NepaliDate.parse(s as String);
  List<dynamic> list(String key) => v[key] as List<dynamic>;

  // data and names
  group = 'data/names';
  eq(dataVersion, v['version'], 'dataVersion');
  eq(firstYear, v['firstYear'], 'firstYear');
  eq(lastYear, v['lastYear'], 'lastYear');
  // `rule` is checked when the vectors carry it; fields this library does not expose are ignored.
  if (v.containsKey('rule')) eq(calendarRule, v['rule'], 'calendarRule');
  eq(NepaliDate.min.toString(), v['min'], 'min');
  eq(NepaliDate.max.toString(), v['max'], 'max');
  final names = v['names'] as Map<String, dynamic>;
  for (final (key, mine) in [
    ('months', monthNames),
    ('weekdays', weekdayNames),
    ('weekdaysShort', weekdayShortNames),
  ]) {
    final want = names[key] as Map<String, dynamic>;
    eq(mine.keys.join(','), want.keys.join(','), '$key languages');
    for (final lang in want.keys) {
      eq(listStr(mine[lang]), listStr(want[lang]), '$key[$lang]');
    }
  }

  // every year start
  group = 'year starts';
  final starts = list('yearStartJdn');
  final first = v['firstYear'] as int;
  for (var i = 0; i < starts.length; i++) {
    if (i < starts.length - 1) {
      same(() => NepaliDate(first + i, 1, 1).toJdn(), starts[i], 'start of ${first + i}');
    } else {
      eq(NepaliDate.max.toJdn() + 1, starts[i], 'end of table');
    }
  }

  // conversions
  group = 'conversions';
  for (final c in list('conversions').cast<Map<String, dynamic>>()) {
    final bs = c['bs'] as String, ad = c['ad'] as String;
    final parts = ad.split('-').map(int.parse).toList();
    try {
      final d = p(bs);
      eq(d.toJdn(), c['jdn'], '$bs toJdn');
      eq(iso(d.toAd()), ad, '$bs toAd');
      same(() => NepaliDate.fromAd(parts[0], parts[1], parts[2]).toString(), bs, '$ad fromAd');
      same(() => NepaliDate.fromJdn(c['jdn'] as int).toString(), bs, '${c['jdn']} fromJdn');
      eq(d.weekday, c['weekday'], '$bs weekday');
      eq(d.dayOfYear, c['dayOfYear'], '$bs dayOfYear');
      eq(d.lengthOfMonth(), c['lengthOfMonth'], '$bs lengthOfMonth');
      eq(d.lengthOfYear(), c['lengthOfYear'], '$bs lengthOfYear');
      // the native DateTime round trip keeps the same physical day
      same(() => NepaliDate.fromDateTime(d.toDateTime()), d, '$bs DateTime round trip');
    } catch (e) {
      check(false, '$bs threw $e');
    }
  }
  for (final bad in list('invalidBs').cast<List<dynamic>>()) {
    final y = bad[0] as int, m = bad[1] as int, d = bad[2] as int;
    eq(NepaliDate.isValid(y, m, d), false, 'isValid $bad');
    fails(() => NepaliDate(y, m, d), 'of $bad');
  }
  for (final bad in list('invalidAd').cast<List<dynamic>>()) {
    fails(() => NepaliDate.fromAd(bad[0] as int, bad[1] as int, bad[2] as int), 'fromAd $bad');
  }

  // arithmetic
  group = 'arithmetic';
  void run(String key, NepaliDate Function(NepaliDate d, int n) f) {
    for (final a in list(key).cast<Map<String, dynamic>>()) {
      final what = '$key ${a['date']} ${a['n']}';
      if (a['error'] == true) {
        fails(() => f(p(a['date']), a['n'] as int), what);
      } else {
        same(() => f(p(a['date']), a['n'] as int).toString(), a['result'], what);
      }
    }
  }

  run('plusDays', (d, n) => d.plusDays(n));
  run('plusMonths', (d, n) => d.plusMonths(n));
  run('plusYears', (d, n) => d.plusYears(n));
  run('withMonth', (d, n) => d.withMonth(n));
  run('withYear', (d, n) => d.withYear(n));

  // periods
  group = 'periods';
  for (final a in list('period').cast<Map<String, dynamic>>()) {
    final what = 'period ${a['from']} -> ${a['to']}';
    same(() {
      final x = p(a['from']), y = p(a['to']), q = x.periodUntil(y);
      return [q.years, q.months, q.days, x.daysUntil(y), x.monthsUntil(y), x.yearsUntil(y)].join(',');
    }, [a['years'], a['months'], a['days'], a['daysUntil'], a['monthsUntil'], a['yearsUntil']].join(','), what);
  }

  // fiscal year
  group = 'fiscal';
  for (final a in list('fiscal').cast<Map<String, dynamic>>()) {
    if (a.containsKey('fiscalYearStart')) {
      final fy = a['fiscalYearStart'] as int;
      same(() => NepaliDate.fiscalYearStart(fy).toString(), a['start'], 'fiscalYearStart $fy');
      same(() => NepaliDate.fiscalYearEnd(fy).toString(), a['end'], 'fiscalYearEnd $fy');
      continue;
    }
    same(() {
      final d = p(a['date']);
      return [d.fiscalYear, d.fiscalQuarter, d.fiscalYearLabel('en'), d.fiscalYearLabel('ne')].join('|');
    }, [a['fiscalYear'], a['fiscalQuarter'], a['labelEn'], a['labelNe']].join('|'), 'fiscal ${a['date']}');
  }

  // format and parse
  group = 'format';
  for (final a in list('format').cast<Map<String, dynamic>>()) {
    final what = 'format ${a['date']} "${a['pattern']}" ${a['lang']}';
    if (a['error'] == true) {
      fails(() => p(a['date']).format(a['pattern'] as String, a['lang'] as String), what);
    } else {
      same(() => p(a['date']).format(a['pattern'] as String, a['lang'] as String), a['result'], what);
    }
  }
  group = 'parse';
  for (final a in list('parse').cast<Map<String, dynamic>>()) {
    final text = a['text'] as String;
    if (a['error'] == true) {
      fails(() => NepaliDate.parse(text), 'parse "$text"');
      eq(NepaliDate.tryParse(text), null, 'tryParse "$text"');
    } else {
      same(() => NepaliDate.parse(text).toString(), a['result'], 'parse "$text"');
    }
  }

  // month grid
  group = 'month grid';
  for (final a in list('monthGrid').cast<Map<String, dynamic>>()) {
    same(
        () => listStr(NepaliDate.monthGrid(a['year'] as int, a['month'] as int)
            .map((w) => w.map((c) => c == null ? 0 : c.day).toList())
            .toList()),
        listStr(a['weeks']),
        'monthGrid ${a['year']}-${a['month']}');
  }

  return r;
}
