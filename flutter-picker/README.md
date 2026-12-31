<!-- ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE). -->
# Nepali date picker for Flutter

[![Nepali date picker for Flutter: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-flutter.png)](https://ionepal.com/nepali-date-picker)

```sh
flutter pub add ionepal_nepali_date_picker
```

```dart
final date = await showNepaliDatePicker(context: context, language: 'en');
print(date?.format('d MMMM yyyy', 'ne'));   // १५ वैशाख २०८३
print(date?.toAd());                         // (year: 2026, month: 4, day: 28)
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Ready-made Bikram Sambat (BS, Nepali) date pickers for Flutter: an inline calendar, a date dialog, a range
dialog and a form field, in English, Nepali and Hindi, with Devanagari or ASCII digits, fully themeable.
Works on Android, iOS, web and desktop (Windows, macOS, Linux); keyboard, mouse and touch.

Built on [`ionepal_nepali_date`](https://pub.dev/packages/ionepal_nepali_date): every value is a
`NepaliDate`, and the AD date is always available from it. Every date, past and future, follows
Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the Surya Siddhanta.
The same pickers exist for the web, Angular, Android, iOS and .NET with the same settings, so an app, a
website and a desktop program of the same bank look and behave alike. More: https://ionepal.com/for-banks

No dependencies besides Flutter and `ionepal_nepali_date`; the package fetches nothing from the network and
bundles no fonts (the system's Devanagari font is used). Note for Flutter **web**: the Flutter engine itself
loads missing glyphs (such as Devanagari) from Google's font CDN at run time; for a fully offline web app,
bundle a Devanagari font in your app and set it as `fontFamily` in the theme, or configure the engine's
`fontFallbackBaseUrl` to point at your own server.

## Install

```sh
flutter pub add ionepal_nepali_date_picker
```

```dart
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';
// also exports NepaliDate and the rest of package:ionepal_nepali_date
```

> **Note for contributors:** in this repository `pubspec.yaml` depends on the sibling package with
> `ionepal_nepali_date: { path: ../dart }` for local development. The published package depends on
> `ionepal_nepali_date: ^1.0.0`; CI swaps the line before `flutter pub publish`.

## Examples

### Inline calendar

```dart
NepaliDate? selected;

NepaliCalendarPicker(
  value: selected,
  onChanged: (date) => setState(() => selected = date),
)
```

```dart
// English, Monday first, AD dates, holidays marked, Saturdays disabled, limited to this year
NepaliCalendarPicker(
  language: 'en',
  firstDayOfWeek: 1,
  showAdDates: true,
  minDate: NepaliDate.today().firstDayOfYear(),
  maxDate: NepaliDate.today().lastDayOfYear(),
  isDateDisabled: (d) => d.weekday == 6, // 0 = Sunday … 6 = Saturday
  dayDecorator: (d) => holidays.containsKey(d)
      ? NepaliDayDecoration(label: holidays[d], tooltip: holidays[d], dotColor: Colors.green)
      : null,
  onChanged: (d) => print(d?.toAd()),
)
```

### Range

```dart
NepaliCalendarPicker(
  mode: NepaliPickerMode.range,
  rangeStart: from,
  rangeEnd: to,
  onRangeChanged: (start, end) => setState(() { from = start; to = end; }),
)
```

The first tap sets the start, the second the end (the two swap if the second day is earlier), a third
tap starts a new range. Days in between are shown with `rangeColor`.

### Dialogs

```dart
final NepaliDate? date = await showNepaliDatePicker(
  context: context,
  initialDate: NepaliDate.today(),
  language: 'en',
);

final NepaliDateRange? range = await showNepaliDateRangePicker(context: context);
if (range != null) print('${range.start} – ${range.end}, ${range.lengthInDays} days');

// as a bottom sheet on phones
await showNepaliDatePicker(context: context, useBottomSheet: true);
```

Both return `null` when the user cancels (Cancel, Escape, or a tap outside).

### Form field

```dart
Form(
  key: formKey,
  child: NepaliDateField(
    language: 'en',
    maxDate: NepaliDate.today(),
    decoration: const InputDecoration(labelText: 'Date of birth (BS)'),
    validator: (d) => d == null ? 'Required' : null,
    onSaved: (d) => birthDate = d,
  ),
)
```

The field shows the value with `displayFormat` and accepts typed dates: `2082-01-15`, `2082/1/15`,
`2082.01.15` and the same in Devanagari digits (`२०८२-०१-१५`). Text that is not a date, a date outside
`minDate`–`maxDate` or a date refused by `isDateDisabled` fails validation with a message in the chosen
language; then your own `validator` runs. The calendar button opens the dialog; with `allowTyping: false`
a tap on the field opens it.

## Settings

All settings are optional named parameters, the same on `NepaliCalendarPicker`, `showNepaliDatePicker`,
`showNepaliDateRangePicker` and `NepaliDateField` (where they apply).

| Parameter | Default | Meaning |
|---|---|---|
| `value` (`initialDate` in the dialog) | none | Selected date (single mode) |
| `mode` | `NepaliPickerMode.single` | `single` or `range` (inline picker; the range dialog is its own function) |
| `rangeStart`, `rangeEnd` (`initialRange` in the dialog) | none | Selected range; end ≥ start (swapped if not) |
| `language` | `'ne'` | `'en'`, `'ne'` or `'hi'`: month and weekday names, buttons, messages, accessibility labels |
| `devanagariDigits` | `true` for ne/hi, `false` for en | Digits in the grid, title and field |
| `firstDayOfWeek` | `0` (Sunday) | First column, 0–6 |
| `weekendDays` | `[6]` (Saturday) | Days coloured as holidays |
| `minDate`, `maxDate` | `NepaliDate.min`, `NepaliDate.max` | Limits; navigation stops there |
| `isDateDisabled` | none | `bool Function(NepaliDate)`: days that cannot be chosen |
| `dayDecorator` | none | `NepaliDayDecoration? Function(NepaliDate)`: `label` (read by screen readers), `dotColor`, `textStyle`, `decoration`, `tooltip` |
| `showAdDates` | `false` | AD day numbers in the cells and AD months in the title (e.g. "Apr–May 2025") |
| `showOtherMonths` | `true` | Leading/trailing days of the neighbouring months, faded and selectable |
| `showTodayButton` | `true` | Today button: shows and selects today |
| `showClearButton` | `false` | Clear button |
| `displayFormat` (field) | `'d MMMM yyyy'` | Library format pattern of the field's text |
| `placeholder` (field) | language-specific (`YYYY-MM-DD`, `वर्ष-महिना-गते`, `वर्ष-माह-दिन`) | Field hint |
| `disabled` | `false` | Faded, nothing can be used |
| `readOnly` | `false` | Picker: months can be browsed, the selection cannot change. Field: no typing and no dialog |
| `allowTyping` (field) | `true` | `false`: the field opens the dialog on tap |
| `theme` | from the app (see Theming) | `NepaliDatePickerThemeData` |
| `strings` | built-in for `language` | `NepaliPickerStrings`: replace any word |
| `currentDate` | `NepaliDate.today()` (today in Nepal) | The day marked as today |
| `autofocus` (picker) | `false` | Focus the grid for keyboard use |
| `decorated` (picker) | `true` | Draw the picker's own background, outline and shadow |
| `footerActions` (picker) | none | Extra widgets at the right of the footer |
| `helpText` (dialogs) | "Select date" / "Select dates" in the language | Dialog heading |
| `useBottomSheet` (dialogs, field) | `false` | Bottom sheet instead of a dialog |
| `barrierDismissible`, `useRootNavigator` (dialogs) | `true` | As in Flutter's `showDialog` |

Callbacks:

| Callback | Called |
|---|---|
| `onChanged(NepaliDate?)` | the selected date changed (picker: tap, keyboard, Today, Clear; field: typed, picked or cleared) |
| `onRangeChanged(NepaliDate? start, NepaliDate? end)` | the range changed (`end` is `null` after the first tap) |
| `onMonthChanged(int year, int month)` | another month is shown |
| `onOpen`, `onClose` (dialogs, field) | the dialog opened / closed |
| `validator`, `onSaved`, `autovalidateMode` (field) | as in `TextFormField`, with `NepaliDate?` values |

## Navigation, keyboard and accessibility

- Tap the title to choose a month (12-month grid); tap it again to choose a year (scrollable year grid).
- Keyboard (web and desktop): arrows move a day / a week, PageUp / PageDown a month, Shift+PageUp /
  Shift+PageDown a year, Home / End the start / end of the week, Enter or Space select, Escape closes a dialog.
- Every day has an accessible name such as "Monday, 1 Baisakh 2082" (or "सोमबार, १ वैशाख २०८२"), with
  "today", "selected", "unavailable" and the decorator's label added.
- Day cells are 44 × 44 logical pixels by default (the minimum touch target); buttons are at least 44.

## Theming

`NepaliDatePickerThemeData` holds every visual property:

| Property | Used for |
|---|---|
| `primaryColor` | selected day, range ends, today ring, buttons |
| `onPrimaryColor` | text on the selected day |
| `backgroundColor` | picker and dialog background |
| `surfaceColor` | header (title and month buttons) |
| `textColor` | day numbers, title |
| `mutedTextColor` | other months' days, AD numbers, weekday headers |
| `weekendColor` | weekend days and their headers |
| `disabledColor` | days that cannot be chosen, disabled buttons |
| `rangeColor` | days inside a range |
| `todayBorderColor` | ring around today |
| `borderColor` | outline of the picker and dialog |
| `borderRadius` | corners of the picker and dialog |
| `dayBorderRadius` | corners of a day highlight (default: a circle) |
| `cellSize` | day cell size (default 44) |
| `fontFamily`, `fontSize` | text (day numbers at `fontSize`, the rest relative to it) |
| `elevation`, `shadowColor` | shadow (inline default 0, dialog default 6) |

It is resolved in this order: the `theme` parameter, then a `NepaliDatePickerThemeData` registered as a
`ThemeExtension` in your app's `ThemeData`, then defaults from the app's `ColorScheme` (so light and dark
app themes work without any setting).

```dart
MaterialApp(
  theme: ThemeData(
    colorScheme: ColorScheme.fromSeed(seedColor: Colors.indigo),
    extensions: const [NepaliDatePickerThemeData(weekendColor: Colors.red, borderRadius: 8)],
  ),
  darkTheme: ThemeData(
    brightness: Brightness.dark,
    extensions: [NepaliDatePickerThemeData.dark()],
  ),
);

// one picker only
NepaliCalendarPicker(theme: NepaliDatePickerThemeData.light().copyWith(cellSize: 48, fontFamily: 'Mukta'));
```

Presets: `NepaliDatePickerThemeData.light()`, `.dark()`, `.fromColorScheme(scheme)`. The class supports
`copyWith`, `merge` and `lerp` (so theme animations work).

## Languages

`en`, `ne` and `hi` are built in (`NepaliPickerStrings.en`, `.ne`, `.hi`). To change words, pass your own
`NepaliPickerStrings` as `strings`.

## Example app

`example/lib/main.dart` shows several configured pickers, the dialogs and a validated form field:

```sh
cd example
flutter run -d chrome   # or windows, android, ios …
```

## Licence

Free to use, including commercially; modified copies may not be published. See [LICENSE](LICENSE).
In your app's licences or about page, mention "ionepal Nepali Date by Jyotis Patro (ionepal.com)".
