# Nepali date for JavaScript: BS to AD converter and calendar

[![Nepali date for JavaScript: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-js.png)](https://ionepal.com/nepali-date-picker)

```sh
npm install @ionepal/nepali-date
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [web, React, Vue](https://www.npmjs.com/package/@ionepal/nepali-date-picker), [Angular](https://www.npmjs.com/package/@ionepal/ngx-nepali-date-picker).

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date library for JavaScript and TypeScript, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). Browser and Node 18+, ES module, no dependencies, types included.

```sh
npm install @ionepal/nepali-date
```

```js
import { NepaliDate } from '@ionepal/nepali-date';

const d = NepaliDate.fromAd(2025, 4, 14);        // 2082-01-01
NepaliDate.today();                              // today in Nepal (UTC + 5:45)
d.toAd();                                        // { year: 2025, month: 4, day: 14 }

// arithmetic, like an English date
d.plusDays(45);  d.minusWeeks(2);  d.plusMonths(1);  d.plusYears(20);
NepaliDate.of(2082, 3, 32).plusMonths(1);        // 2082-04-31: the day is kept or moved to the month's last day
d.lastDayOfMonth();  d.withDay(15);

// differences and ages
NepaliDate.of(2050, 5, 10).periodUntil(NepaliDate.of(2082, 9, 6));  // { years: 32, months: 3, days: 25 }
d.daysUntil(NepaliDate.of(2083, 1, 1));
d.isBefore(NepaliDate.today());

// Nepal fiscal year (1 Shrawan to the end of Asar)
NepaliDate.of(2082, 9, 6).fiscalYear;            // 2082
NepaliDate.of(2082, 9, 6).fiscalQuarter;         // 2
NepaliDate.of(2082, 9, 6).fiscalYearLabel('ne'); // "२०८२/८३"

// names, formatting and parsing in en / ne / hi
d.format('d MMMM yyyy, EEEE', 'ne');             // "१ वैशाख २०८२, सोमबार"
d.format('EEE dd/MM/yy');                        // "Mon 01/01/82"
NepaliDate.parse('२०८२/१/१');                    // 2082-01-01

// a month as weeks (Sunday first, null outside the month) for calendar screens
NepaliDate.monthGrid(2082, 1);
```

Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied.
Weekday numbers are 0 = Sunday … 6 = Saturday. Invalid dates and results outside BS 1000–5001 throw
`NepaliDateError`. Every function is defined in [SPEC.md](https://github.com/ionepal/nepali-date/blob/main/SPEC.md).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0. See
[ionepal.com/surya-dhruva](https://ionepal.com/surya-dhruva). The website, API, widget and every ionepal library
use the same table (`CALENDAR_RULE`, `DATA_VERSION`).

## Licence

Free to use, including in commercial software. Modified copies may not be published. See [LICENSE](LICENSE).
Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask).
