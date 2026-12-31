# Nepali date picker for Android (Views and Jetpack Compose)

[![ionepal Nepali date pickers](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/overview.png)](https://ionepal.com/nepali-date-picker)

*The ionepal pickers on web, Flutter, WPF and Blazor. This package follows the same design.*

```kotlin
implementation("com.ionepal:nepali-date-picker:1.0.1")
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Bikram Sambat (Nepali) date pickers for Android by **Jyotis Patro** ([ionepal.com](https://ionepal.com/for-banks)):
classic Views (an inline calendar, a dialog and an input field, usable from Kotlin and Java) and Jetpack Compose
pickers. English, Nepali and Hindi, with Devanagari digits. Built on
[`com.ionepal:nepali-date`](../java/README.md); every value is that library's `NepaliDate`.

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.

minSdk 21, no network access, no bundled fonts (Android's system fonts include Devanagari).

## Install

```kotlin
dependencies {
    implementation("com.ionepal:nepali-date-picker:1.0.1")   // brings com.ionepal:nepali-date:1.0.1 with it
}
```

Groovy: `implementation 'com.ionepal:nepali-date-picker:1.0.1'`. The artifact is on Maven Central
(`mavenCentral()` in `settings.gradle`). It uses AndroidX (`androidx.core`, `androidx.customview`) and Compose
(`ui`, `foundation`, `material3`); it does not need AppCompat or the Material Components library.

## Classic Views

### XML

```xml
<com.ionepal.nepalidatepicker.NepaliCalendarView
    android:id="@+id/calendar"
    android:layout_width="wrap_content"
    android:layout_height="wrap_content"
    app:npLanguage="ne"
    app:npShowAdDates="true"
    app:npWeekendDays="saturday|sunday"
    app:npMinDate="2080-01-01"
    app:npMaxDate="2085-12-30" />

<com.ionepal.nepalidatepicker.NepaliDateInputView
    android:id="@+id/birthDate"
    android:layout_width="match_parent"
    android:layout_height="wrap_content"
    android:hint="Date of birth"
    app:npLanguage="en"
    app:npDisplayFormat="d MMMM yyyy, EEEE" />
```

`NepaliDateInputView` is an `EditText`: it shows the value, accepts typed dates (`2082-01-15`, `2082/1/15`,
`2082.1.15`, `२०८२-०१-१५`, `15 Baisakh 2082`, `Baisakh 15, 2082`, `१५ वैशाख २०८२`) when it loses focus or Done
is pressed, shows an error for invalid text, and opens the dialog from its calendar icon. With
`app:npAllowTyping="false"` a tap anywhere opens the dialog. It can be placed inside a Material
`TextInputLayout`.

### Kotlin

```kotlin
val calendar = findViewById<NepaliCalendarView>(R.id.calendar)
calendar.selectedDate = NepaliDate.today()
calendar.dateFilter = DateFilter { it.weekday == 6 }               // no Saturdays
calendar.dayDecorator = DayDecorator { d ->
    if (d.month == 1 && d.day == 1) DayDecoration(label = "बिदा", dotColor = Color.RED, tooltip = "नयाँ वर्ष") else null
}
calendar.setOnDateChangeListener { date -> println(date?.format("d MMMM yyyy", "ne")) }
calendar.setOnMonthChangeListener { year, month -> loadHolidays(year, month) }

NepaliDatePickerDialog.Builder(this)
    .setLanguage("hi")
    .setMode(SelectionMode.RANGE)
    .setMinDate(NepaliDate.today())
    .setStyle(R.style.NepaliDatePicker_Dark)
    .setOnRangeChangeListener { start, end -> book(start, end) }
    .setOnCloseListener { … }
    .show()
```

### Java

```java
NepaliCalendarView calendar = findViewById(R.id.calendar);
calendar.setLanguage("en");
calendar.setFirstDayOfWeek(1);
calendar.setWeekendDays(new HashSet<>(Arrays.asList(0, 6)));
calendar.setDateLimits(NepaliDate.of(2082, 1, 1), NepaliDate.of(2082, 12, 30));
calendar.setOnDateChangeListener(date -> Log.d("picker", String.valueOf(date)));

new NepaliDatePickerDialog.Builder(this)
        .setSelectedDate(NepaliDate.today())
        .setShowClearButton(true)
        .setOnDateChangeListener(date -> field.setText(date == null ? "" : date.format("d MMMM yyyy", "ne")))
        .show();

NepaliDateInputView input = findViewById(R.id.birthDate);
input.setOnDateChangeListener(date -> save(date));
input.setOnOpenListener(() -> { });
```

The dialog is a builder around an `android.app.Dialog` (no `DialogFragment`), so it works from any Activity or
Fragment; its change listener is called when OK is pressed. Inline views call their listeners for the user's
taps, keys and buttons, not for values set in code; the month listener is called whenever another month is shown.

**Keyboard and D-pad:** arrows move a day / week, Page Up / Page Down a month (with Shift a year), Home / End to the
start / end of the week, Enter / Space / D-pad centre select, Escape closes the dialog. At a limit the key is not
used, so focus can move on. **TalkBack:** every day is its own accessibility node named like
"Monday, 1 Baisakh 2082" (in the chosen language), with selected / disabled state and a click action.

## Jetpack Compose

```kotlin
val state = rememberNepaliDatePickerState(initialSelectedDate = NepaliDate.today())
NepaliDatePicker(
    state = state,
    settings = NepaliDatePickerSettings(language = "ne", showAdDates = true),
    onDateChange = { date -> … },
    onMonthChange = { year, month -> … },
)

val range = rememberNepaliDateRangePickerState()
NepaliDateRangePicker(state = range, onRangeChange = { start, end -> … })

var date by remember { mutableStateOf<NepaliDate?>(null) }
NepaliDateField(value = date, onValueChange = { date = it }, label = "मिति")
NepaliDateRangeField(start = from, end = to, onRangeChange = { s, e -> from = s; to = e })

var open by remember { mutableStateOf(false) }
if (open) {
    val dialogState = rememberNepaliDatePickerState(initialSelectedDate = date)
    NepaliDatePickerDialog(
        state = dialogState,
        onDismissRequest = { open = false },
        onConfirm = { date = dialogState.selectedDate; open = false },
    )
}
```

`state.selectedDate`, `state.rangeStart`, `state.rangeEnd`, `state.displayedYear`, `state.displayedMonth` and
`state.showMonth(year, month)` read and change the state; `rememberNepaliDatePickerState` keeps it across
configuration changes. Each day has semantics (content description, role, selected, disabled, grid position) and
touch targets are at least 48 dp. `enabled = false` and `readOnly = true` are parameters of the composables.

## Settings

The same settings exist on every platform (PICKER-SPEC §3). On Android they are the `NepaliDatePickerSettings`
data class (Compose, `settings` property of the views, `Builder.setSettings`), the views' properties and the
dialog builder's setters, and XML attributes:

| Setting | Default | Views property / builder | XML attribute | Compose |
|---|---|---|---|---|
| value | none | `selectedDate` / `setSelectedDate` | `app:npSelectedDate="2082-01-15"` | `state.selectedDate`, `NepaliDateField(value)` |
| mode | single | `mode` / `setMode(SelectionMode.RANGE)` | `app:npMode="range"` | state `mode`, `NepaliDateRangePicker` |
| rangeStart, rangeEnd | none | `rangeStart`, `rangeEnd`, `setRange(start, end)` | `app:npRangeStart`, `app:npRangeEnd` | `state.rangeStart`, `state.rangeEnd` |
| language | `ne` | `language` / `setLanguage("en")` | `app:npLanguage="en\|ne\|hi"` | `settings.language` |
| devanagariDigits | true for ne/hi | `devanagariDigits` (null = by language) | `app:npDevanagariDigits` | `settings.devanagariDigits` |
| firstDayOfWeek | 0 (Sunday) | `firstDayOfWeek` | `app:npFirstDayOfWeek="monday"` | `settings.firstDayOfWeek` |
| weekendDays | [6] Saturday | `weekendDays` | `app:npWeekendDays="saturday\|sunday"` | `settings.weekendDays` |
| minDate, maxDate | BS 1000-01-01, last day of 5001 | `minDate`, `maxDate`, `setDateLimits` | `app:npMinDate`, `app:npMaxDate` | `settings.minDate/maxDate` |
| isDateDisabled | none | `dateFilter` / `setDateFilter` | — | `settings.isDateDisabled` |
| dayDecorator | none | `dayDecorator` | — | `settings.dayDecorator` |
| showAdDates | false | `showAdDates` | `app:npShowAdDates` | `settings.showAdDates` |
| showOtherMonths | true | `showOtherMonths` | `app:npShowOtherMonths` | `settings.showOtherMonths` |
| showTodayButton, showClearButton | true, false | `showTodayButton`, `showClearButton` | `app:npShowTodayButton`, `app:npShowClearButton` | `settings.…` |
| displayFormat | `d MMMM yyyy` | `displayFormat` (input view) | `app:npDisplayFormat` | `settings.displayFormat` |
| placeholder | language's | `placeholder` (input view; `android:hint` wins) | `app:npPlaceholder` | `settings.placeholder` |
| disabled | false | `isEnabled` / `android:enabled` | `android:enabled` | `enabled` |
| readOnly | false | `isReadOnly` | `app:npReadOnly` | `readOnly` |
| (field only) allowTyping | true | `allowTyping` | `app:npAllowTyping` | `allowTyping` |
| theme | app theme colours | `pickerTheme` / `setStyle`, `setPickerTheme` | style + `app:np…` | `colors`, `style` |

Listeners (Views): `setOnDateChangeListener`, `setOnRangeChangeListener`, `setOnMonthChangeListener`, and on the
input view and dialog `setOnOpenListener`, `setOnCloseListener`. Compose: `onDateChange`, `onRangeChange`,
`onMonthChange`, `onValueChange`, `onOpen`, `onClose`.

`DayDecoration(label, dotColor, textColor, tooltip)`: `label` is drawn small under the day number, `dotColor` is a
dot (or the label's colour), `textColor` colours the number, `tooltip` is read by TalkBack. Colours are ARGB ints.

## Theming

Every visual property of PICKER-SPEC §4 can be changed: `primaryColor`, `onPrimaryColor`, `backgroundColor`,
`surfaceColor` (header), `textColor`, `mutedTextColor`, `weekendColor`, `disabledColor`, `rangeColor`,
`todayBorderColor`, `borderColor`, `borderRadius`, `cellSize`, `fontFamily`, `fontSize`, `elevation`.

**Views.** Colours not set anywhere come from the app theme: Material 3 `colorPrimary`, `colorOnPrimary`,
`colorSurface`, `colorOnSurface`, `colorOnSurfaceVariant`, `colorError`, `colorPrimaryContainer`,
`colorOutlineVariant` when present, else the AppCompat / platform `colorPrimary`, `colorAccent`,
`colorBackground`, `textColorPrimary`, `textColorSecondary`. To style every picker of the app:

```xml
<style name="AppTheme" parent="Theme.Material3.DayNight">
    <item name="nepaliDatePickerStyle">@style/MyPicker</item>
</style>

<style name="MyPicker" parent="NepaliDatePicker">
    <item name="npPrimaryColor">#B71C1C</item>
    <item name="npWeekendColor">#C62828</item>
    <item name="npBorderRadius">20dp</item>
    <item name="npCellSize">44dp</item>
    <item name="npFontFamily">@font/mukta</item>
    <item name="npFontSize">15sp</item>
    <item name="npElevation">2dp</item>
</style>
```

One view: `style="@style/NepaliDatePicker.Dark"` (dark preset), `style="@style/NepaliDatePicker.Light"` (fixed light
colours), or any `app:np…Color` attribute. In code: `view.pickerTheme = NepaliPickerTheme.dark(context)` or
`view.pickerTheme.toBuilder().setPrimaryColor(…).setCellSize(px).build()`; dialogs: `Builder.setStyle(…)` or
`setPickerTheme(…)`.

**Compose.** `NepaliDatePickerDefaults.colors(primary = …, weekend = …)` defaults every colour from
`MaterialTheme.colorScheme`; `NepaliDatePickerDefaults.darkColors()` and `lightColors()` are presets;
`NepaliDatePickerDefaults.style(borderRadius, cellSize, fontFamily, fontSize, elevation)` sets the rest.

## Languages

All words (buttons, accessibility names, placeholder, errors) are in English, Nepali and Hindi in the library's
string resources (`values/`, `values-ne/`, `values-hi/`), so an app can override any of them. The picker's
`language` setting chooses the language whatever the device language is. If an app bundle did not install the
resources of the chosen language, the picker uses its built-in copy of the same words.

## Building and testing (this folder)

The project builds the core library from `../java` as a Gradle composite build (see `settings.gradle.kts`); the
published POM names `com.ionepal:nepali-date:1.0.1`. With `-Pionepal.useLocalCore=false` it uses Maven Central.
CI (Gradle 8.10.2, JDK 17, Android SDK 35; workflow in `.github/workflows/android-picker.yml` at the repository root):

```sh
gradle :lib:testDebugUnitTest :lib:assembleRelease :sample:assembleDebug   # unit tests, AAR, sample APK
gradle :lib:connectedDebugAndroidTest                                       # Compose + Espresso tests on an emulator
gradle :lib:publishReleasePublicationToStagingRepository                    # Maven files in lib/build/staging-deploy
```

The sample app (`sample/`) shows an inline Nepali calendar with AD dates and holidays, an English input field,
a dark range calendar, a Hindi range dialog, and the Compose pickers.

## Licence

Free to use, including in commercial apps. Modified copies may not be published. See [LICENSE](LICENSE).
Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask).
