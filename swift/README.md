# ionepal Nepali Date for Swift (iOS, macOS, tvOS, watchOS)

Bikram Sambat (BS) dates for Swift: conversion to and from AD, date arithmetic, Nepal's fiscal year,
month calendars and formatting in English, Nepali and Hindi. No dependencies besides Foundation.

ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

## Install

**Xcode:** File → Add Package Dependencies… → enter `https://github.com/ionepal/nepali-date` → choose
"Up to Next Major Version" from `1.0.0` → add the `IoNepalNepaliDate` library to your target.

**Package.swift:**

```swift
dependencies: [
    .package(url: "https://github.com/ionepal/nepali-date", from: "1.0.0"),
],
targets: [
    .target(name: "MyApp", dependencies: [
        .product(name: "IoNepalNepaliDate", package: "nepali-date"),
    ]),
]
```

Requires Swift 5.7 or later; iOS 12, macOS 10.13, tvOS 12, watchOS 4 or later.

## Examples

```swift
import IoNepalNepaliDate

let today = NepaliDate.today()                        // today in Nepal (UTC + 5:45)

let newYear = try NepaliDate(year: 2082, month: 1, day: 1)
newYear.ad.description                                // "2025-04-14"
try NepaliDate(adYear: 2025, month: 4, day: 14)       // 2082-01-01
try NepaliDate.parse("२०८२-०१-०१")                     // ASCII or Devanagari digits; - / or .
NepaliDate.isValid(year: 2082, month: 1, day: 32)     // true or false, never throws

try newYear.format("d MMMM yyyy, EEEE")               // "1 Baisakh 2082, Monday"
try newYear.format("d MMMM yyyy, EEEE", .ne)          // "१ वैशाख २०८२, सोमबार"
newYear.monthName(.hi)                                // "वैशाख"

try newYear.plusDays(30)
try newYear.plusMonths(1)    // a day that does not exist in the new month becomes its last day
try newYear.with(year: 2090)
newYear.lastDayOfMonth

let birthday = try NepaliDate(year: 2050, month: 5, day: 10)
let age = birthday.periodUntil(today)                 // years, months, days, counted like an age
birthday.daysUntil(today)

newYear.fiscalYear                                    // 2081 (the fiscal year starts on 1 Shrawan)
newYear.fiscalQuarter                                 // 4
newYear.fiscalYearLabel(.ne)                          // "२०८१/८२"
try NepaliDate.fiscalYearStart(2090)                  // 2090-04-01
try NepaliDate.fiscalYearEnd(2090)                    // last day of Asar 2091

let weeks = try NepaliDate.monthGrid(year: 2082, month: 1)   // [[NepaliDate?]], Sunday first

// Foundation dates, converted by day count (the default time zone is Nepal, UTC + 5:45)
let fromDate = try NepaliDate(date: Date())
let midnight = newYear.toDate()

// JSON: NepaliDate is Codable as "yyyy-MM-dd"
let json = try JSONEncoder().encode([newYear])         // ["2082-01-01"]
```

Every function that can fail throws `NepaliDateError` (`.invalidDate`, `.outOfRange`, `.invalidPattern`,
`.invalidText`), for example for 32 Baisakh in a 31-day year or a date outside BS 1000–5001.

Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied
(`''` is one quote); any other letter is an error.

Short functions are in `BsCalendar`: `adToBs`, `bsToAd`, `daysInMonth`, `daysInYear`, `isValidBs`,
`toDevanagari`, `toAsciiDigits`, `monthNames`, `weekdayNames`, `dataVersion`, `calendarRule`.

### Weekday

`weekday` is `0` = Sunday (आइतबार) … `6` = Saturday (शनिबार). Foundation's `Calendar` numbers weekdays
`1` = Sunday … `7` = Saturday, so `Calendar.component(.weekday, …)` equals `weekday + 1`.

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.

The library covers BS 1000 to BS 5001. `BsCalendar.calendarRule` is `"Surya-Dhruva 1.0"`, and
`BsCalendar.dataVersion` names the built-in table.

Every ionepal library (JavaScript, .NET, Java/Kotlin, Dart, Swift, Python, PHP, Go, Rust, SQL) gives the
same results; they all pass the same conformance tests.

## Licence

Free to use, including in commercial apps. Modified copies may not be published. See [LICENSE](../LICENSE)
for the full terms.

For banks and institutions: https://ionepal.com/for-banks

## Date picker

A ready-made SwiftUI and UIKit date picker is in the same package (product `IoNepalNepaliDatePicker`). See [PICKER-README.md](PICKER-README.md).
