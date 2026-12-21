# ionepal Nepali Date for Go

Bikram Sambat (BS, Nepali) dates for Go: conversion to and from AD, date arithmetic, the Nepal fiscal
year, month grids for calendar screens, and formatting in English, Nepali and Hindi. Standard library
only, no dependencies.

```
go get github.com/ionepal/nepali-date/go
```

```go
import nepalidate "github.com/ionepal/nepali-date/go"
```

The import path ends in `/go`; the package name is `nepalidate`.

## Where the dates come from

The package covers **BS 1000 Baisakh 1 to the last day of BS 5001 Chaitra**. Every date, past and future,
follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the
Surya Siddhanta. The table is frozen: no date will ever change under version 1.0. See
https://ionepal.com/surya-dhruva. The constants `CalendarRule` and `DataVersion` name the rule and the
version of the embedded table.

## Documentation

Because the licence is not a standard open-source licence, pkg.go.dev does not display the documentation
of this package. This README and the runnable examples in `example_test.go` are the documentation; every
exported name also has a doc comment, readable with `go doc` (for example
`go doc github.com/ionepal/nepali-date/go Date.PlusMonths`).

## Examples

```go
d, err := nepalidate.New(2082, 1, 1)
if err != nil {
	return err
}
fmt.Println(d)                // 2082-01-01
fmt.Println(d.AD())           // 2025 4 14
fmt.Println(d.Weekday())      // Monday
s, _ := d.Format("d MMMM yyyy, EEEE", nepalidate.Nepali)
fmt.Println(s)                // १ वैशाख २०८२, सोमबार

today := nepalidate.Today()   // today in Nepal (UTC + 5:45)
a, _ := nepalidate.FromAD(2025, 4, 14)   // 2082-01-01
p, _ := nepalidate.Parse("२०८२/१/१")      // 2082-01-01
```

### Arithmetic

Every operation that can leave the supported range returns `(Date, error)`.

```go
d := nepalidate.MustNew(2081, 2, 32)  // 32 Jestha
next, _ := d.PlusMonths(1)            // 2081-03-31: Asar has 31 days, so the day is clamped
later, _ := d.PlusDays(100)           // 2081-06-06
_, err := d.PlusYears(5000)           // errors.Is(err, nepalidate.ErrOutOfRange) == true

birth := nepalidate.MustNew(2050, 5, 15)
p := birth.PeriodUntil(nepalidate.MustNew(2082, 1, 10))  // {Years:31 Months:7 Days:26}
```

Also: `MinusDays`, `PlusWeeks`, `MinusWeeks`, `MinusMonths`, `MinusYears`, `WithDay`, `WithMonth`,
`WithYear`, `FirstDayOfMonth`, `LastDayOfMonth`, `FirstDayOfYear`, `LastDayOfYear`, `Compare`, `Before`,
`After`, `Equal`, `DaysUntil`, `MonthsUntil`, `YearsUntil`.

### Nepal fiscal year (1 Shrawan – last day of Asar)

```go
d := nepalidate.MustNew(2082, 1, 1)
d.FiscalYear()                          // 2081
d.FiscalQuarter()                       // 4 (Baisakh–Asar)
d.FiscalYearLabel(nepalidate.Nepali)    // "२०८१/८२"
start, _ := nepalidate.FiscalYearStart(2082)  // 2082-04-01
end, _ := nepalidate.FiscalYearEnd(2082)      // 2083-03-32
```

### Month grid for calendar screens

```go
weeks, _ := nepalidate.MonthGrid(2082, 1)  // [][7]*nepalidate.Date, Sunday first
for _, week := range weeks {
	for _, cell := range week {
		if cell == nil { /* empty cell before the 1st or after the last day */ }
	}
}
```

### Formatting

| Token | Meaning |
|---|---|
| `yyyy` | year, at least 4 digits |
| `yy` | last two digits of the year |
| `MMMM` | month name |
| `MM` / `M` | month, 2 digits / as is |
| `dd` / `d` | day, 2 digits / as is |
| `EEEE` / `EEE` | weekday name / short weekday name |

Text in single quotes is copied as it is (`''` is one quote). Any other ASCII letter is an error
(`ErrInvalidPattern`). With `nepalidate.Nepali` and `nepalidate.Hindi` the numbers are written in
Devanagari digits. `Lang` is a string type, so `d.Format("yyyy", "ne")` also works; the zero value `""`
means English. `MonthName`, `WeekdayName`, `FiscalYearLabel`, `MonthNames`, `WeekdayNames` and
`WeekdayShortNames` panic on a language other than en, ne, hi or "": use `ParseLang` for user input.

### JSON and text

`Date` implements `encoding.TextMarshaler` and `encoding.TextUnmarshaler`, so it reads and writes
`"2082-01-01"` in JSON. `String()` gives the same ISO form.

### time.Time

`FromTime(t)` takes the calendar day of `t` in its own location; `d.Time(loc)` gives midnight of the same
day. They count days in the proleptic Gregorian calendar of `time.Time`, so the same physical day is kept.
`FromAD`, `AD`, `ADToBS` and `BSToAD` use the Gregorian calendar from 1582-10-15 and the Julian calendar
before it, as printed calendars do; before 1582 the two forms label the same day differently.

## Notes

- `Date` is a small comparable value. The zero value is `MinDate()`, BS 1000-01-01.
- `Weekday()` returns `time.Weekday`: 0 = Sunday … 6 = Saturday.
- All errors wrap one of `ErrOutOfRange`, `ErrInvalidDate`, `ErrInvalidPattern`, `ErrInvalidText`; test
  them with `errors.Is`.
- Short functions: `ADToBS`, `BSToAD`, `DaysInMonth`, `DaysInYear`, `IsValid`, `ToDevanagari`,
  `ToASCIIDigits`.
- Requires Go 1.18 or later. Tests: `go test ./...` (the conformance test reads
  `../conformance/vectors.json` from the repository).

## Licence

Free to use, including in commercial software; modified copies may not be published. See
[LICENSE](LICENSE). To report an error or ask for a change, write to Jyotis Patro at https://ionepal.com/ask.

More information: https://ionepal.com/for-banks
