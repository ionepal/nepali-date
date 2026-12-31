# Nepali date picker for iOS and macOS (SwiftUI and UIKit)

[![ionepal Nepali date pickers](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/overview.png)](https://ionepal.com/nepali-date-picker)

*The ionepal pickers on web, Flutter, WPF and Blazor. This package follows the same design.*

Swift Package: `https://github.com/ionepal/nepali-date`, product `IoNepalNepaliDatePicker`

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

A ready-made Bikram Sambat (BS) date picker: an inline calendar, a compact field that opens the calendar, a
sheet, and UIKit wrappers. Built on the `IoNepalNepaliDate` library of the same package. English, Nepali
and Hindi; Devanagari digits; light and dark mode; VoiceOver and Dynamic Type.

ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. See https://ionepal.com/surya-dhruva.

## Install

**Xcode:** File → Add Package Dependencies… → `https://github.com/ionepal/nepali-date` → "Up to Next Major
Version" from `1.0.1` → add the **`IoNepalNepaliDatePicker`** library to your app target.

**Package.swift:**

```swift
dependencies: [
    .package(url: "https://github.com/ionepal/nepali-date", from: "1.0.1"),
],
targets: [
    .target(name: "MyApp", dependencies: [
        .product(name: "IoNepalNepaliDatePicker", package: "nepali-date"),
        .product(name: "IoNepalNepaliDate", package: "nepali-date"),   // NepaliDate itself
    ]),
]
```

The SwiftUI views and the UIKit wrappers need **iOS 14 or macOS 11** (the core library still supports iOS 12).
The UIKit wrappers are for iOS (and Mac Catalyst). The UI-free `NepaliDatePickerModel` works on every
platform, Linux included. Nothing is fetched from the network and no fonts are bundled.

```swift
import IoNepalNepaliDate
import IoNepalNepaliDatePicker
```

## SwiftUI

```swift
struct BookingForm: View {
    @State private var date: NepaliDate? = nil
    @State private var from: NepaliDate? = nil
    @State private var to: NepaliDate? = nil
    @State private var showSheet = false

    var body: some View {
        Form {
            // a field that opens the calendar (popover on iPad/Mac, sheet on iPhone) with Cancel / OK
            NepaliDatePicker(selection: $date)

            // the same, also accepting typed dates: 2082-01-15, 2082/1/15, २०८२-०१-१५
            NepaliDatePicker(selection: $date, allowsTextInput: true)

            // a range field ("start – end")
            NepaliDatePicker(rangeStart: $from, rangeEnd: $to,
                             configuration: .init(language: .en, showAdDates: true))

            // an inline calendar, always visible
            NepaliCalendarView(selection: $date, configuration: .init(language: .en, firstDayOfWeek: 1))

            // an inline range calendar
            NepaliCalendarView(rangeStart: $from, rangeEnd: $to)

            // any button can present the calendar in a sheet
            Button("Choose a date") { showSheet = true }
                .nepaliDatePickerSheet(isPresented: $showSheet, selection: $date)
        }
        .nepaliDatePickerStyle(NepaliDatePickerStyle(accentColor: .red))
    }
}
```

Settings can be given as a `NepaliDatePickerConfiguration` (shown above) or chained on the view, before any
SwiftUI modifier such as `.padding()`:

```swift
NepaliCalendarView(selection: $date)
    .pickerLanguage(.en)
    .firstDayOfWeek(1)
    .weekendDays([0, 6])
    .dateLimits(min: try? NepaliDate(year: 2080, month: 1, day: 1), max: NepaliDate.today())
    .isDateDisabled { $0.weekday == 6 }
    .dayDecorator { date in
        date.month == 1 && date.day == 1
            ? NepaliDayDecoration(label: "नयाँ वर्ष", dotColor: .red, tooltip: "Nepali New Year", isHoliday: true)
            : nil
    }
    .showAdDates()
    .footerButtons(today: true, clear: true)
    .padding()
```

Callbacks: the bindings carry `change` / `rangeChange`; `onMonthChange: (year, month)` on both views;
`onOpen` / `onClose` on `NepaliDatePicker`; `onDismiss` on the sheet modifiers. Every value is a
`NepaliDate`; its AD date is `date.ad` (or `date.toDate()` for a Foundation `Date`).

Sheets: `nepaliDatePickerSheet(isPresented:selection:configuration:onMonthChange:onDismiss:)` and
`nepaliDateRangePickerSheet(isPresented:rangeStart:rangeEnd:…)`. In the dialogs the choice is a draft until
OK; Cancel leaves the bindings unchanged. OK with only a range start chosen gives a one-day range.

## UIKit

```swift
import UIKit
import SwiftUI            // for Color in the style
import IoNepalNepaliDate
import IoNepalNepaliDatePicker

final class FormViewController: UIViewController, NepaliDatePickerViewControllerDelegate {
    var date: NepaliDate?

    // present with Cancel / OK: a popover from the button on iPad, a sheet on iPhone
    @objc func chooseDate(_ sender: UIButton) {
        presentNepaliDatePicker(value: date, configuration: .init(language: .en), sourceView: sender) { [weak self] chosen in
            self?.date = chosen
        }
    }

    // or build the controller yourself
    func showRangePicker() {
        let picker = NepaliDatePickerViewController(mode: .range, configuration: .init(language: .ne))
        picker.delegate = self
        picker.style = NepaliDatePickerStyle(accentColor: Color(UIColor.systemIndigo))
        present(picker, animated: true)        // OK and Cancel dismiss it (dismissesOnFinish)
    }

    func nepaliDatePickerDidConfirm(_ picker: NepaliDatePickerViewController) {
        print(picker.rangeStart as Any, picker.rangeEnd as Any)
    }
}
```

An inline calendar in a UIKit layout:

```swift
let calendar = NepaliDatePickerView(configuration: .init(language: .en, showAdDates: true))
calendar.onChange = { date in print(date?.description ?? "none") }
calendar.onMonthChange = { year, month in print(year, month) }
stackView.addArrangedSubview(calendar)   // sizes its own height; give it a width
```

| UIKit type | What it is |
|---|---|
| `NepaliDatePickerViewController` | `UIViewController` hosting the calendar (`UIHostingController` inside). `mode`, `value`, `rangeStart`, `rangeEnd`, `configuration`, `style`, `showsDialogButtons`, `dismissesOnFinish`; closures `onChange`, `onRangeChange`, `onMonthChange`, `onConfirm`, `onCancel`; `delegate` (`NepaliDatePickerViewControllerDelegate`, every method optional). Embed it as a child with `showsDialogButtons: false`. |
| `NepaliDatePickerView` | `UIView` with the inline calendar. Same properties and closures (no Cancel / OK); `delegate` (`NepaliDatePickerViewDelegate`). |
| `presentNepaliDatePicker(value:configuration:style:sourceView:completion:)`, `presentNepaliDateRangePicker(…)` | `UIViewController` helpers: present with Cancel / OK; `completion` gets the result after OK. |

Setting `value` / `rangeStart` / `rangeEnd` from code does not call the callbacks; taps do.

## Settings (`NepaliDatePickerConfiguration`)

| Setting | Default | Chainable on the views | Meaning |
|---|---|---|---|
| mode | single | (`selection:` or `rangeStart:rangeEnd:` initializer; `mode:` in UIKit) | One date, or a range (end ≥ start) |
| `language` | `.ne` | `.pickerLanguage(_:)` | `.en`, `.ne` or `.hi`: month and weekday names, buttons, accessibility names |
| `devanagariDigits` | `nil` (= `true` for ne/hi, `false` for en) | `.devanagariDigits(_:)` | Digits in the grid, title and field |
| `firstDayOfWeek` | `0` (Sunday) | `.firstDayOfWeek(_:)` | 0–6 |
| `weekendDays` | `[6]` (Saturday) | `.weekendDays(_:)` | Days coloured as holidays |
| `minDate`, `maxDate` | library limits | `.dateLimits(min:max:)` | Limits; navigation stops there |
| `isDateDisabled` | none | `.isDateDisabled { }` | `(NepaliDate) -> Bool`: `true` = cannot be chosen |
| `dayDecorator` | none | `.dayDecorator { }` | `(NepaliDate) -> NepaliDayDecoration?`: `label`, `dotColor`, `tooltip`, `isHoliday`, `textColor` |
| `showAdDates` | `false` | `.showAdDates(_:)` | AD day numbers in cells, AD months in the title ("Apr–May 2025") |
| `showOtherMonths` | `true` | `.showOtherMonths(_:)` | Leading/trailing days of neighbouring months (faded, selectable) |
| `showTodayButton`, `showClearButton` | `true`, `false` | `.footerButtons(today:clear:)` | Footer buttons (dialogs add Cancel / OK) |
| `displayFormat` | `"d MMMM yyyy"` | `.displayFormat(_:)` (field) | Library format pattern of the field |
| `placeholder` | per language | `.pickerPlaceholder(_:)` (field) | "Select date" / "मिति छान्नुहोस्" / "तिथि चुनें" |
| `disabled` | `false` | `.pickerDisabled(_:)` | Dimmed, nothing can change |
| `readOnly` | `false` | `.readOnly(_:)` | Shown and browsable, nothing can be chosen (the field does not open) |
| `strings` | per language | `.pickerStrings(_:)` | Other button / accessibility texts: copy `NepaliDatePickerStrings.forLanguage(.en)` and change fields |

`NepaliDayDecoration.dotColor` / `textColor` are `NepaliDecorationColor` values (`.red`, `.orange`, `.green`,
`.blue`, `.purple`, `NepaliDecorationColor(hex: "#C8102E")`, or `red:green:blue:alpha:`); `.color` gives the
SwiftUI `Color`.

Behaviour: the calendar opens on the month of the value (or range start), else of today clamped to the
limits. Tap the title to choose a month, again to choose a year. In range mode the first tap sets the start,
the second the end (an earlier day swaps them), a third starts a new range. Disabled and out-of-limit days
cannot be chosen. Typed text (field with `allowsTextInput: true`) accepts `yyyy-MM-dd`, `yyyy/MM/dd` and
`yyyy.MM.dd` with ASCII or Devanagari digits; other text, dates outside the limits and disabled dates are
refused with a message in the chosen language.

## Theming (`NepaliDatePickerStyle`)

Apply with `.nepaliDatePickerStyle(_:)` on any ancestor view (or `style` in UIKit). Every colour left `nil` in
the initializer is derived from `accentColor` (default: the app's accent colour) and the system colours, so
the default follows light and dark mode. Fixed presets: `.light()` and `.dark()` (each takes an
`accentColor:`).

| Property | Default | Used for |
|---|---|---|
| `primaryColor` | accent colour | Selected day, today ring, buttons, arrows |
| `onPrimaryColor` | white | Text on `primaryColor` |
| `backgroundColor` | system background | Calendar and field |
| `surfaceColor` | secondary system background | Header |
| `textColor` | label | Day numbers, title |
| `mutedTextColor` | secondary label | Other months, AD numbers, weekday headers |
| `weekendColor` | system red | Weekends and holidays (also the error outline of the field) |
| `disabledColor` | tertiary label | Days that cannot be chosen |
| `rangeColor` | `primaryColor` at 18 % | Days inside a range |
| `todayBorderColor` | `primaryColor` | Ring around today |
| `borderColor`, `borderWidth` | separator, `0` | Outline of the calendar (the field always has one) |
| `borderRadius` | `12` | Corners of the calendar, field and day highlight |
| `cellSize` | `44` | Height of a day cell and minimum touch target, in points |
| `fontFamily`, `fontSize` | system font, `16` | Text (use a font your app bundles that has Devanagari) |
| `titleFont`, `dayFont`, `weekdayFont`, `smallFont`, `buttonFont` | derived | Fonts used as they are |
| `elevation`, `shadowColor` | `0`, black 18 % | Shadow of the calendar |

```swift
NepaliCalendarView(selection: $date)
    .nepaliDatePickerStyle(NepaliDatePickerStyle(
        primaryColor: Color(red: 0.78, green: 0.06, blue: 0.18),
        rangeColor: Color(red: 0.78, green: 0.06, blue: 0.18).opacity(0.15),
        borderRadius: 8,
        borderWidth: 1,
        cellSize: 48,
        elevation: 4))

NepaliDatePicker(selection: $date).nepaliDatePickerStyle(.dark())
```

`style.dayAppearance(for:)` returns the colours a day cell is drawn with, if you build your own cells on top of
`NepaliDatePickerModel`.

## Accessibility

Every day is a button with a name such as "Monday, 1 Baisakh 2082" / "सोमबार, १ वैशाख २०८२" /
"सोमवार, १ वैशाख २०८२" (digits follow `devanagariDigits`), plus "today", "selected", "start of range",
"in range", the decoration label and "unavailable" where they apply; the selected day has the *selected*
trait. Arrows, title and footer buttons have names and hints in the chosen language. Touch targets are at
least 44 × 44 pt, and sizes and fonts grow with Dynamic Type.

## Without a user interface: `NepaliDatePickerModel`

All calendar logic is in `NepaliDatePickerModel` (Foundation only): `weeks` (6 × 7 cells, `nil` = hidden),
`weekdayHeaders`, `title`, `adTitle`, `select(_:)`, `selectToday()`, `clear()`, `showPreviousMonth()`,
`showNextMonth()`, `showMonth(year:month:)`, `canShowPreviousMonth`…, `parseInput(_:)` /
`commitInput(_:)`, `displayText`, `placeholder`, `accessibilityLabel(for:)`. Use it for a custom calendar
UI, or in tests.

```swift
var model = NepaliDatePickerModel(configuration: .init(language: .en), mode: .range)
model.select(try NepaliDate(year: 2082, month: 1, day: 10))
model.select(try NepaliDate(year: 2082, month: 1, day: 5))   // earlier: start and end swap
model.displayText                                           // "5 Baisakh 2082 – 10 Baisakh 2082"
model.parseInput("२०८२/०१/१५")                               // .date(2082-01-15)
```

## Licence

Free to use, including in commercial apps. Modified copies may not be published. See [LICENSE](../LICENSE)
for the full terms.

For banks and institutions: https://ionepal.com/for-banks
