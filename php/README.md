# Nepali date for PHP: BS to AD converter and calendar

[![Nepali date for PHP: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-php.png)](https://ionepal.com/nepali-date-picker)

```sh
composer require ionepal/nepali-date
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [a web picker for your PHP pages](https://www.npmjs.com/package/@ionepal/nepali-date-picker).

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date library for PHP, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). PHP 8.1+, no dependencies, no extensions beyond the PHP core.

```sh
composer require ionepal/nepali-date
```

```php
use IoNepal\NepaliDate\NepaliDate;
use IoNepal\NepaliDate\BsCalendar;

$d = NepaliDate::fromAd(2025, 4, 14);           // 2082-01-01
echo $d;                                        // "2082-01-01"
$d->year; $d->month; $d->day;                   // 2082, 1, 1 (readonly properties)
NepaliDate::today();                            // today in Nepal (UTC + 5:45)
$d->toAd();                                     // [2025, 4, 14]
$d->toDateTimeImmutable();                      // 2025-04-14 00:00:00 UTC
NepaliDate::fromDateTime(new DateTimeImmutable('2025-04-14'));   // 2082-01-01

// arithmetic, like an English date (every method returns a new date)
$d->plusDays(45); $d->minusWeeks(2); $d->plusMonths(1); $d->plusYears(20);
NepaliDate::of(2082, 3, 32)->plusMonths(1);     // 2082-04-31: the day is kept or moved to the month's last day
$d->lastDayOfMonth(); $d->withDay(15);

// differences and ages
$p = NepaliDate::of(2050, 5, 10)->periodUntil(NepaliDate::of(2082, 9, 6));
[$p->years, $p->months, $p->days];              // [32, 3, 25]
$d->daysUntil(NepaliDate::of(2083, 1, 1));      // 365
$d->isBefore(NepaliDate::today());

// Nepal fiscal year (1 Shrawan to the end of Asar)
NepaliDate::of(2082, 9, 6)->fiscalYear();        // 2082
NepaliDate::of(2082, 9, 6)->fiscalQuarter();     // 2
NepaliDate::of(2082, 9, 6)->fiscalYearLabel('ne');  // "२०८२/८३"

// names, formatting and parsing in en / ne / hi
$d->format('d MMMM yyyy, EEEE', 'ne');          // "१ वैशाख २०८२, सोमबार"
$d->format('EEE dd/MM/yy');                     // "Mon 01/01/82"
NepaliDate::parse('२०८२/१/१');                  // 2082-01-01
json_encode(['date' => $d]);                    // {"date":"2082-01-01"}

// a month as weeks (Sunday first, null outside the month) for calendar screens
NepaliDate::monthGrid(2082, 1);

// short functions
BsCalendar::adToBs(2025, 4, 14);                // [2082, 1, 1]
BsCalendar::bsToAd(2082, 1, 1);                 // [2025, 4, 14]
BsCalendar::daysInMonth(2082, 1);               // 31
```

Notes:

- **Weekday**: `$d->weekday()` is 0 = Sunday … 6 = Saturday (the same as PHP's `date('w')`, not `date('N')`).
- **AD dates**: `fromAd(y, m, d)` and `toAd()` use the Gregorian calendar from 1582-10-15 and the Julian calendar
  before it. `fromDateTime()` and `toDateTimeImmutable()` convert by day count (PHP's `DateTime` is proleptic
  Gregorian), so before 1582 the labels differ but the day is the same. `fromDateTime()` uses the date as shown
  in the object's own time zone; the time of day is ignored.
- `NepaliDate` is immutable; compare with `equals()`, `compareTo()`, `isBefore()`, `isAfter()`.
- Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied.
- Invalid dates and results outside BS 1000–5001 throw `NepaliDateException` (an `InvalidArgumentException`).
- Every function is defined in [SPEC.md](https://github.com/ionepal/nepali-date/blob/main/SPEC.md).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.
The website, API, widget and every ionepal library use the same table (`BsCalendar::CALENDAR_RULE`,
`BsCalendar::DATA_VERSION`).

## Licence

Free to use, including in commercial software. Modified copies may not be published. See [LICENSE](LICENSE).
Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask). More: [ionepal.com/for-banks](https://ionepal.com/for-banks).
