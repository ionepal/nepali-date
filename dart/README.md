<!-- ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE). -->
# Nepali date for Dart and Flutter: BS to AD converter and calendar

[![Nepali date for Dart: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-dart.png)](https://ionepal.com/nepali-date-picker)

```sh
dart pub add ionepal_nepali_date
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [Flutter](https://pub.dev/packages/ionepal_nepali_date_picker).

Using this in your bank or app? Tell us: info@ionepal.com

Bikram Sambat (BS, Nepali) dates for Dart and Flutter: AD ⇄ BS conversion, date arithmetic, Nepal fiscal
year, month grids for calendar screens, and formatting in English, Nepali and Hindi. Pure Dart with no
dependencies, so it works in Flutter on Android, iOS, web and desktop, and in server-side Dart.

It is the Dart edition of the ionepal Nepali Date libraries: every language edition embeds the same month
table and passes the same conformance tests, so a date gives the same answer in your app, your server and
your database. More: https://ionepal.com/for-banks

## Install

```sh
dart pub add ionepal_nepali_date
# or, in a Flutter app
flutter pub add ionepal_nepali_date
```

```dart
import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';
```

## Examples

```dart
// AD -> BS and back
final d = NepaliDate.fromAd(2025, 4, 14);          // 2082-01-01
final ad = d.toAd();                               // (year: 2025, month: 4, day: 14)
NepaliDate.fromDateTime(DateTime.now());           // from a DateTime's calendar date
d.toDateTime();                                    // DateTime.utc(2025, 4, 14)
NepaliDate.today();                                // today in Nepal (UTC + 5:45)

// Create and parse
NepaliDate(2082, 3, 32);                           // throws NepaliDateError if the day does not exist
NepaliDate.isValid(2082, 1, 32);                   // false
NepaliDate.parse('2082/1/1');                      // also 2082-01-01, 2082.01.01, २०८२-०१-०१
NepaliDate.tryParse('not a date');                 // null

// Formatting
d.format('EEEE, d MMMM yyyy');                     // Monday, 1 Baisakh 2082
d.format('d MMMM yyyy, EEEE', 'ne');               // १ वैशाख २०८२, सोमबार
d.format("yyyy 'साल' M", NepaliLang.hi);           // २०८२ साल १
d.monthName('ne');                                 // वैशाख

// Arithmetic (a day that does not exist in the new month becomes its last day)
NepaliDate(2082, 3, 32).plusMonths(1);             // 2082-04-31
d.plusDays(30); d.minusWeeks(2); d.plusYears(1); d.withMonth(12); d.lastDayOfMonth();

// Comparing and differences
final birth = NepaliDate(2050, 5, 15);
birth < d;                                         // true
birth.daysUntil(d);
final age = birth.periodUntil(d);                  // NepaliPeriod(years: 31, months: 7, days: 17)

// Nepal fiscal year (1 Shrawan – end of Asar)
d.fiscalYear;                                      // 2081
d.fiscalQuarter;                                   // 4
d.fiscalYearLabel();                               // 2081/82  ('ne': २०८१/८२)
NepaliDate.fiscalYearStart(2082);                  // 2082-04-01
NepaliDate.fiscalYearEnd(2082);                    // last day of Asar 2083

// A month for a calendar screen: weeks of 7, Sunday first, null outside the month
final List<List<NepaliDate?>> weeks = NepaliDate.monthGrid(2082, 1);

// Short functions
adToBs(2025, 4, 14);   // (year: 2082, month: 1, day: 1)
bsToAd(2082, 1, 1);    // (year: 2025, month: 4, day: 14)
daysInMonth(2082, 3);  // 32
```

Format tokens: `yyyy` year, `yy` last two digits of the year, `MMMM` month name, `MM` / `M` month, `dd` / `d`
day, `EEEE` weekday name, `EEE` short weekday. Text in single quotes is copied (`''` is one quote); any other
ASCII letter is an error. For `ne` and `hi` the numbers are written in Devanagari digits. Languages are the
strings `'en'` (default), `'ne'` and `'hi'` (or the constants `NepaliLang.en`, `NepaliLang.ne`,
`NepaliLang.hi`).

Errors: every invalid date, out-of-range result, unknown language or bad pattern throws `NepaliDateError`
(a subclass of `ArgumentError`).

## Weekday numbering

`NepaliDate.weekday` is **0 = Sunday (आइतबार) … 6 = Saturday (शनिबार)**, the same in every ionepal library.
This is **not** Dart's `DateTime.weekday`, which is 1 = Monday … 7 = Sunday. To convert:

```dart
final dartWeekday = d.weekday == 0 ? DateTime.sunday : d.weekday;
```

## AD dates before 1582

`fromAd(y, m, d)` and `toAd()` use the Gregorian calendar from 1582-10-15 and the Julian calendar before it
(the historical convention). `DateTime` always uses the proleptic Gregorian calendar, so `fromDateTime` and
`toDateTime` keep the same physical day, but before 1582 their year-month-day labels differ from `toAd()`.

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.

The library embeds one table: the number of days of every month from BS 1000 Baisakh to BS 5001 Chaitra
(`NepaliDate.min` … `NepaliDate.max`). `calendarRule` (`'Surya-Dhruva 1.0'`) names the rule and
`dataVersion` the table release.

## Web (Flutter web, dart2js)

All arithmetic stays within 2^53, so the library gives identical results when compiled to JavaScript. The
conformance tests are run both on the Dart VM and compiled with `dart compile js`.

## Tests

```sh
dart run test/conformance_test.dart          # Dart VM, shared conformance vectors
dart compile js -O2 -o .dart_tool/conformance_web.js test/web/conformance_web.dart
node test/web/run_node.cjs                   # the same checks, compiled to JavaScript
```

The tests read `../conformance/vectors.json` from the ionepal Nepali Date repository.

## Licence

Free to use, including in commercial apps and services. Modified copies, and ports of it, may not be
published. Programs using it only need to credit "ionepal Nepali Date by Jyotis Patro (ionepal.com)" where
they list the software they use. See [LICENSE](LICENSE) for the full terms. To report an error or ask for a
change, write to https://ionepal.com/ask.

(Because this is not an OSI-approved licence, pub.dev may give the package a lower score; that is expected.)
