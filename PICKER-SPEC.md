# ionepal Nepali Date Picker — specification

Ready-made Bikram Sambat date pickers built on the ionepal Nepali Date library of each platform. Every picker
offers the same features and the same settings (named in each platform's style), so an app, a website and a
desktop program of the same bank look and behave alike.

| Platform | Package | Built on |
|---|---|---|
| Web (any framework, plain HTML, React, Vue) | npm `@ionepal/nepali-date-picker` — Web Component `<nepali-date-picker>` | `@ionepal/nepali-date` |
| Angular | npm `@ionepal/ngx-nepali-date-picker` — standalone component, `ControlValueAccessor` (works with `ngModel` and reactive forms) | `@ionepal/nepali-date` |
| Flutter | pub.dev `ionepal_nepali_date_picker` | `ionepal_nepali_date` |
| Android (Kotlin/Java) | Maven `com.ionepal:nepali-date-picker` — a classic `View` + dialog, and a Jetpack Compose `NepaliDatePicker` | `com.ionepal:nepali-date` |
| iOS (Swift) | Swift package product `IoNepalNepaliDatePicker` — SwiftUI view + UIKit wrapper | `IoNepalNepaliDate` |
| .NET desktop | NuGet `IoNepal.NepaliDate.WinForms` and `IoNepal.NepaliDate.Wpf` (.NET Framework 4.6.2+ and .NET 8) | `IoNepal.NepaliDate` |

## 1. What it shows
- A month view: a title with the month name and year, previous/next month buttons, weekday headers, and a
  6-row grid of days (days of other months shown faded and selectable only if `showOtherMonths`).
- Quick navigation: tap the title to choose a month (12-month grid), then a year (scrollable year grid).
- Today is marked; the selected day (or range) is highlighted; disabled days are faded and cannot be chosen.
- Optional small AD day number in each cell (`showAdDates`), and the AD month range in the title
  (e.g. "Apr–May 2025") when `showAdDates` is on.
- Optional footer buttons: Today, Clear, and (in dialogs) Cancel / OK.

## 2. Two forms
- **Inline calendar** (always visible).
- **Input field + popup** (web/Angular: text field with a calendar popup; mobile: a field that opens a dialog /
  bottom sheet; desktop: a drop-down control like the built-in DateTimePicker/DatePicker). The field shows the
  value with `displayFormat` and also accepts typed dates (`yyyy-MM-dd`, `yyyy/MM/dd`, Devanagari digits).

## 3. Settings (all optional)
| Setting | Default | Meaning |
|---|---|---|
| `value` | none | Selected date (single mode) |
| `mode` | `single` | `single` or `range` (start and end; end ≥ start) |
| `rangeStart`, `rangeEnd` | none | Selected range (range mode) |
| `language` | `ne` | `en`, `ne` or `hi`: month and weekday names, buttons, accessibility labels |
| `devanagariDigits` | `true` for ne/hi, `false` for en | Digits in the grid, title and field |
| `firstDayOfWeek` | `0` (Sunday) | 0–6 |
| `weekendDays` | `[6]` (Saturday) | Days coloured as holidays |
| `minDate`, `maxDate` | library MIN/MAX | Limits; navigation stops there |
| `isDateDisabled` | none | Callback `(NepaliDate) → bool` |
| `dayDecorator` | none | Callback `(NepaliDate) → { label?, dotColor?, cssClass?/style?, tooltip? }` for holidays and events |
| `showAdDates` | `false` | AD day numbers in cells and AD months in the title |
| `showOtherMonths` | `true` | Show leading/trailing days of neighbouring months |
| `showTodayButton`, `showClearButton` | `true`, `false` | Footer buttons |
| `displayFormat` | `d MMMM yyyy` | Library format pattern for the field |
| `placeholder` | language-specific | Field placeholder |
| `disabled`, `readOnly` | `false` | |
| `theme` | built-in light theme | See §4 |

Events / callbacks: `change(value)` (single) or `rangeChange(start, end)`, `monthChange(year, month)`,
`open`, `close`. Every value is the library's `NepaliDate`; the AD equivalent is available from it.

## 4. Theme (customisation)
Every visual property can be changed: `primaryColor` (selection, today ring, buttons), `onPrimaryColor`,
`backgroundColor`, `surfaceColor` (header), `textColor`, `mutedTextColor` (other months, AD numbers),
`weekendColor`, `disabledColor`, `rangeColor` (days inside a range), `todayBorderColor`, `borderColor`,
`borderRadius`, `cellSize`, `fontFamily`, `fontSize`, `elevation/shadow`. A dark theme preset is provided.
- Web Component: CSS custom properties (`--np-primary`, `--np-bg`, …) and `::part()` selectors for every
  element (`header`, `title`, `nav-button`, `weekday`, `day`, `day-selected`, `day-today`, `footer`, …).
- Angular: the same CSS variables plus `@Input()`s; works with Angular Material themes via CSS variables.
- Flutter: `NepaliDatePickerThemeData` (also read from an app-wide `ThemeExtension`), defaulting from the
  app's `ColorScheme`.
- Android: XML attributes / a `NepaliDatePicker` theme style for Views; a `NepaliDatePickerColors` object for
  Compose, defaulting from `MaterialTheme`.
- iOS: `NepaliDatePickerStyle` value (colours, fonts, radius), defaulting from the accent colour.
- .NET: properties on the control (WinForms) and styles/templates with brush resources (WPF).

## 5. Behaviour rules
- Opening shows the month of the value, else of `today()` clamped to `[minDate, maxDate]`.
- Range mode: first tap sets the start, second sets the end (if before the start, the two swap); a third tap
  starts a new range. Days between are shown with `rangeColor`.
- A disabled or out-of-limit day cannot be chosen by click, tap or keyboard.
- Keyboard (web, Angular, desktop): arrows move a day/week, PageUp/PageDown a month, Shift+PageUp/PageDown a
  year, Home/End start/end of week, Enter/Space select, Escape close.
- Accessibility: each day has an accessible name such as "Monday, 1 Baisakh 2082" in the chosen language;
  grid semantics (`role="grid"` on web); 44×44 pt minimum touch targets on mobile by default.
- Right-to-left is not needed (all three languages are left-to-right).
- Nothing is fetched from the network; no fonts are bundled (system fonts with Devanagari support are used).

## 6. Tests
Each picker has tests for: the grid of a known month (2082 Baisakh starts on Monday) with each
`firstDayOfWeek`, navigation across year ends, min/max limits, disabled days, range selection order,
typed-input parsing, language and digits, and that theme settings reach the rendered output.
