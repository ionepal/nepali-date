# Nepali date for .NET: BS to AD converter and calendar

[![Nepali date for .NET: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-dotnet.png)](https://ionepal.com/nepali-date-picker)

```sh
dotnet add package IoNepal.NepaliDate
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [WinForms](https://www.nuget.org/packages/IoNepal.NepaliDate.WinForms), [WPF](https://www.nuget.org/packages/IoNepal.NepaliDate.Wpf), [Blazor](https://www.nuget.org/packages/IoNepal.NepaliDate.Blazor), [MAUI](https://www.nuget.org/packages/IoNepal.NepaliDate.Maui).

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date library for .NET, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). No dependencies. Works with **.NET Framework 4.6.2 to 4.8.1**
(WinForms, WPF, ASP.NET and core-banking applications), .NET Core 3+, .NET 5–10, Mono, Xamarin and Unity; on .NET 8+
it adds `DateOnly` and `ISpanFormattable`. Every build is tested against the same conformance vectors, including on
the .NET Framework 4.8 runtime.

```sh
dotnet add package IoNepal.NepaliDate
```

```csharp
using IoNepal.NepaliDate;

var d = NepaliDate.FromAd(2025, 4, 14);            // 2082-01-01
var today = NepaliDate.Today();                     // today in Nepal (UTC + 5:45)
var (y, m, dd) = d.ToAd();                          // (2025, 4, 14)
DateOnly ad = d.ToDateOnly();                       // .NET 8+; also ToDateTime(), FromAd(DateOnly/DateTime)

// arithmetic, like an English date
d.PlusDays(45);  d.MinusWeeks(2);  d.PlusMonths(1);  d.PlusYears(20);
var next = d + 30;  int gap = next - d;             // operators: + / - days, date - date = days
d.LastDayOfMonth();  d.WithDay(15);                 // a missing day moves to the month's last day in PlusMonths

// differences and ages
NepaliDate.Of(2050, 5, 10).PeriodUntil(NepaliDate.Of(2082, 9, 6));  // NepaliPeriod { Years = 32, Months = 3, Days = 25 }
d.DaysUntil(NepaliDate.Of(2083, 1, 1));
bool past = d < NepaliDate.Today();

// Nepal fiscal year (1 Shrawan to the end of Asar)
var x = NepaliDate.Of(2082, 9, 6);
int fy = x.FiscalYear;                              // 2082
int q = x.FiscalQuarter;                            // 2
x.FiscalYearLabel("ne");                            // "२०८२/८३"

// names, formatting and parsing in en / ne / hi
d.Format("d MMMM yyyy, EEEE", "ne");                // "१ वैशाख २०८२, सोमबार"
d.Format("EEE dd/MM/yy");                           // "Mon 01/01/82"
NepaliDate.Parse("२०८२/१/१");                       // 2082-01-01
bool ok = NepaliDate.TryParse("2082-13-01", out var parsed);   // false

// a month as weeks (Sunday first, null outside the month) for calendar screens
NepaliDate?[][] weeks = NepaliDate.MonthGrid(2082, 1);
```

Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied.
Weekday numbers are 0 = Sunday … 6 = Saturday (also available as `DayOfWeek`). Invalid dates and results
outside BS 1000–5001 throw `NepaliDateException` (an `ArgumentOutOfRangeException`). `default(NepaliDate)` is
`NepaliDate.MinValue` (BS 1000-01-01). Short helpers (`AdToBs`, `BsToAd`, `DaysInMonth`, `ToDevanagari`, name
lists, `DataVersion`, `CalendarRule`) are in the static class `BsCalendar`. Every function is defined in
[SPEC.md](https://github.com/ionepal/nepali-date/blob/main/SPEC.md).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0. See
https://ionepal.com/surya-dhruva. The library covers BS 1000 to BS 5001; the website, API, widget and every
ionepal library use the same table (`BsCalendar.DataVersion`, `BsCalendar.CalendarRule`).

## Licence

Free to use, including in commercial software. Modified copies may not be published. See the LICENSE file in
the package. Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask).
