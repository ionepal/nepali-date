// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

void main() {
  // AD -> BS and back
  final newYear = NepaliDate.fromAd(2025, 4, 14);
  print(newYear); // 2082-01-01
  print(newYear.toAd()); // (day: 14, month: 4, year: 2025)

  // Formatting in English, Nepali and Hindi
  print(newYear.format('EEEE, d MMMM yyyy')); // Monday, 1 Baisakh 2082
  print(newYear.format('d MMMM yyyy, EEEE', 'ne')); // १ वैशाख २०८२, सोमबार
  print(newYear.format('d MMMM yyyy, EEEE', NepaliLang.hi)); // १ वैशाख २०८२, सोमवार

  // Weekday: 0 = Sunday ... 6 = Saturday (not DateTime.weekday's 1 = Monday ... 7 = Sunday)
  print(newYear.weekday); // 1 (Monday)

  // Arithmetic: the day is clamped to the end of a shorter month
  final d = NepaliDate(2082, 3, 32); // Asar 2082 has 32 days
  print(d.plusMonths(1)); // 2082-04-31 (Shrawan has 31 days)
  print(d.plusDays(100));

  // Age-style differences
  final birth = NepaliDate.parse('2050-05-15');
  final p = birth.periodUntil(newYear);
  print('${p.years} years, ${p.months} months, ${p.days} days');

  // Nepal fiscal year (1 Shrawan - end of Asar)
  print(newYear.fiscalYearLabel()); // 2081/82
  print(NepaliDate.fiscalYearStart(2082)); // 2082-04-01

  // Month grid for a calendar screen (Sunday first, null outside the month)
  for (final week in NepaliDate.monthGrid(2082, 1)) {
    print(week.map((c) => (c?.day.toString() ?? '').padLeft(3)).join());
  }

  // Today in Nepal, and the calendar rule every date follows
  final today = NepaliDate.today();
  print('$today ($calendarRule, data $dataVersion)');
}
