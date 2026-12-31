# Nepali Date: date pickers and BS to AD converter for every language

[![Nepali date pickers for web, Flutter, WPF and Blazor](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/overview.png)](https://ionepal.com/nepali-date-picker)

[![Choosing a Nepali date in the popup calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/choose-a-date.gif)](https://ionepal.com/nepali-date-picker)

Bikram Sambat (Nepali) dates for .NET, JavaScript, Flutter, Java, Kotlin, Python, PHP, Swift, Go, Rust and SQL.

| | |
|---|---|
| ![BS to AD date converter](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-converter.png) | ![Nepal fiscal year and quarters](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-fiscal.png) |
| ![Age in Nepali years, months and days](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-age.png) | ![Monthly due dates in Nepali months](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-dues.png) |
| ![Nepali date in English, Nepali and Hindi](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-languages.png) | ![Nepali year calendar for BS 2083](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/function-year.png) |

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date libraries by **Jyotis Patro** ([ionepal.com](https://ionepal.com/for-banks)),
the same calendar as the Jyotis Patro website, API and widget, in every major language.

- **BS 1000 to 5001** (AD 943 to 4945). Every date, past and future, follows **Surya-Dhruva 1.0**
  (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the Surya Siddhanta. The table is
  frozen: no date will ever change under version 1.0. [Read the standard](https://ionepal.com/surya-dhruva).
- **A real date type**, like the English date classes: add days, weeks, months and years; differences and
  ages; compare; first and last day of the month; Nepal fiscal year and quarter; month calendar grids for
  calendar screens; formatting and parsing in English, Nepali and Hindi, with Devanagari digits.
- **The same answers everywhere.** All libraries embed one generated table and must pass the same
  [conformance tests](conformance/vectors.json) on every release.
- No dependencies. Works offline.

| Language | Install | Folder |
|---|---|---|
| .NET / C# (Visual Studio; .NET Framework 4.6.2+ and .NET Core 3 to .NET 10) | `dotnet add package IoNepal.NepaliDate` | [dotnet](dotnet) |
| Java / Kotlin (Android Studio) | `implementation("com.ionepal:nepali-date:1.0.1")` | [java](java) |
| Dart / Flutter | `flutter pub add ionepal_nepali_date` | [dart](dart) |
| Swift (iOS, Xcode) | Swift Package: `https://github.com/ionepal/nepali-date` | [swift](swift) |
| JavaScript / TypeScript | `npm install @ionepal/nepali-date` | [js](js) |
| Python | `pip install ionepal-nepali-date` | [python](python) |
| PHP | `composer require ionepal/nepali-date` | [php](php) |
| Go | `go get github.com/ionepal/nepali-date/go` | [go](go) |
| Rust | `cargo add ionepal-nepali-date` | [rust](rust) |
| SQL Server, PostgreSQL, MySQL | run the install script | [sql](sql) |

## Ready-made date pickers

Customisable calendar pickers (inline or field + popup, single date or range, English/Nepali/Hindi, Devanagari
digits, holidays, limits, light/dark themes and your own colours, keyboard and screen-reader support). The common
design is in [PICKER-SPEC.md](PICKER-SPEC.md).

| Platform | Install | Folder |
|---|---|---|
| Any web page, React, Vue (Web Component) | `npm install @ionepal/nepali-date-picker` | [web-picker](web-picker) |
| Angular 17–20 | `npm install @ionepal/ngx-nepali-date-picker` | [angular-picker](angular-picker) |
| Flutter (Android, iOS, web, desktop) | `flutter pub add ionepal_nepali_date_picker` | [flutter-picker](flutter-picker) |
| Android (Views and Jetpack Compose) | `implementation("com.ionepal:nepali-date-picker:1.0.1")` | [android-picker](android-picker) |
| iOS / macOS (SwiftUI and UIKit) | Swift Package product `IoNepalNepaliDatePicker` | [swift](swift/PICKER-README.md) |
| Windows Forms (.NET Framework 4.7.2+, .NET 8+) | `dotnet add package IoNepal.NepaliDate.WinForms` | [dotnet-desktop](dotnet-desktop) |
| WPF (.NET Framework 4.7.2+, .NET 8+) | `dotnet add package IoNepal.NepaliDate.Wpf` | [dotnet-desktop](dotnet-desktop) |
| Blazor (Server, WebAssembly, .NET 8+ web apps) | `dotnet add package IoNepal.NepaliDate.Blazor` | [dotnet-blazor](dotnet-blazor) |
| .NET MAUI (Android, iOS, Mac, Windows) | `dotnet add package IoNepal.NepaliDate.Maui` | [dotnet-maui](dotnet-maui) |

```js
import { NepaliDate } from '@ionepal/nepali-date';

const d = NepaliDate.fromAd(2025, 4, 14);       // 2082-01-01
d.format('d MMMM yyyy, EEEE', 'ne');            // "१ वैशाख २०८२, सोमबार"
d.plusMonths(1).toString();                     // "2082-02-01"
d.fiscalYearLabel();                            // "2081/82"
NepaliDate.parse('२०८२/१/१').toAd();             // { year: 2025, month: 4, day: 14 }
```

The behaviour of every function is defined in [SPEC.md](SPEC.md).

## Updates

Under Surya-Dhruva 1.0 no date ever changes, so you never need a data update to stay correct. New versions
(bug fixes, new functions) are released for all languages together; update with your usual package manager.
Each library reports `DATA_VERSION` and `CALENDAR_RULE` so your system can record which table it used.

## Licence

Free to use, including in commercial software and apps. Modified copies may not be published: the Nepali
calendar must follow one rule everywhere. See [LICENSE](LICENSE). To report an error or ask for another
language, write to [ionepal.com/ask](https://ionepal.com/ask).
