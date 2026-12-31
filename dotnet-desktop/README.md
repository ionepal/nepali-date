<!-- ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE). -->
# Nepali date picker for WinForms and WPF

[![Nepali date picker for Windows Forms: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-winforms.png)](https://ionepal.com/nepali-date-picker)

[![Nepali date picker for WPF: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-wpf.png)](https://ionepal.com/nepali-date-picker)

```sh
dotnet add package IoNepal.NepaliDate.WinForms   # Windows Forms
dotnet add package IoNepal.NepaliDate.Wpf        # WPF
```

```csharp
var dob = new NepaliDatePicker { Language = "en", ShowAdDates = true };
dob.ValueChanged += (s, e) => Console.WriteLine($"{dob.Value} = {dob.ValueAd:yyyy-MM-dd}");   // 2083-01-15 = 2026-04-28
Controls.Add(dob);
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date pickers for Windows desktop programs, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). Built on [IoNepal.NepaliDate](https://www.nuget.org/packages/IoNepal.NepaliDate),
with the same features and settings as the ionepal pickers for the web, Angular, Flutter, Android and iOS
([PICKER-SPEC.md](https://github.com/ionepal/nepali-date/blob/main/PICKER-SPEC.md)), so a bank's website, app and
desktop program look and behave alike.

| Package | Controls | Targets |
|---|---|---|
| `IoNepal.NepaliDate.WinForms` | `NepaliMonthCalendar` (inline, owner-drawn) and `NepaliDatePicker` (drop-down field like `DateTimePicker`) | .NET Framework 4.7.2–4.8.1, .NET 8+ (`net8.0-windows`, `net10.0-windows`) |
| `IoNepal.NepaliDate.Wpf` | `NepaliCalendar` (inline) and `NepaliDatePicker` (TextBox + Popup), lookless controls with a default template | .NET Framework 4.7.2–4.8.1, .NET 8+ (`net8.0-windows`, `net10.0-windows`) |

Both depend only on `IoNepal.NepaliDate` (installed automatically). Nothing is fetched from the network and no fonts
are bundled: Devanagari text uses the Windows system fonts (Segoe UI with Nirmala UI).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. See https://ionepal.com/surya-dhruva. The pickers cover the whole range of
the library, BS 1000 to BS 5001.

## Install

```sh
dotnet add package IoNepal.NepaliDate.WinForms   # Windows Forms
dotnet add package IoNepal.NepaliDate.Wpf        # WPF
```

## What the user sees and can do

- A month view with the month name and year, previous/next buttons, weekday headers and six weeks of days. Days of
  the neighbouring months are shown faded (`ShowOtherMonths`). Click the title for the 12 months, click again for a
  page of 20 years.
- Today has a ring; the selected day is filled; a range is shown as a band; disabled days are faded and cannot be
  chosen by mouse or keyboard. Weekend days (Saturday by default) are in the holiday colour.
- Optional small AD day numbers and the AD months in the title ("Apr–May 2025") with `ShowAdDates`.
- Footer buttons Today and (optional) Clear.
- The drop-down field shows the value with `DisplayFormat` and accepts typed dates: `2082-01-15`, `2082/1/15`,
  `2082.01.15`, `15 Baisakh 2082`, `Baisakh 15, 2082`, `१५ वैशाख २०८२` (English, Nepali or Hindi month names, ASCII or
  Devanagari digits). A range is typed as `2082-01-01 – 2082-01-10` (also `-`, `to`, `देखि … सम्म`, `से … तक`, or
  `2082-01-01/2082-01-10`). Enter or leaving the field commits; text that is not a choosable date sets `InputError`
  (shown as a red border and tooltip) and keeps the old value; Escape undoes it.

**Keyboard** (calendar focused): arrows move a day or a week, PageUp/PageDown a month, Shift+PageUp/PageDown a
year, Home/End the start/end of the week (by `FirstDayOfWeek`), Enter or Space choose, Escape closes the month/year
list or the drop-down. In the field: Alt+Down or F4 open and close the calendar, Enter commits the text.

**Screen readers**: every day has an accessible name such as "Monday, 1 Baisakh 2082" (or "सोमबार, १ वैशाख २०८२")
in the chosen language, with ", today", ", selected", ", start of range", the decoration tooltip and ", unavailable"
added when they apply. WinForms: an `AccessibleObject` per day (role Cell), per button and per month/year;
WPF: UI Automation peers (`NepaliCalendarDayButton` → DataItem named like that, `NepaliCalendar` → Calendar,
`NepaliDatePicker` → ComboBox).

## Windows Forms

After installing, the two controls appear in the Visual Studio Toolbox (rebuild once). Drop them on a form; every
setting is in the Properties window under **Nepali Date** and **Nepali Date Theme**, and dates are typed there as
`yyyy-MM-dd`.

```csharp
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.WinForms;

var dob = new NepaliDatePicker
{
    Language = "ne",                           // en, ne (default), hi
    MaxDate = NepaliDate.Today(),
    Placeholder = "जन्म मिति",
    Width = 240,
};
dob.ValueChanged += (s, e) => Console.WriteLine(dob.Value?.Format("d MMMM yyyy", "ne"));
Controls.Add(dob);

var calendar = new NepaliMonthCalendar
{
    Mode = NepaliPickerMode.Range,
    Language = "en",
    FirstDayOfWeek = 1,                        // Monday first
    WeekendDays = new[] { 0, 6 },              // Sunday and Saturday as holidays
    ShowAdDates = true,
    ShowClearButton = true,
    IsDateDisabled = d => d.Weekday == 6,      // Saturdays cannot be chosen
    DayDecorator = d => d.Month == 1 && d.Day == 1
        ? new NepaliDayDecoration { DotColor = Color.DarkOrange, Label = "★", Tooltip = "New Year" }
        : null,
    Theme = NepaliPickerTheme.Dark,
};
calendar.RangeChanged += (s, e) => Console.WriteLine($"{calendar.SelectedRangeStart} – {calendar.SelectedRangeEnd}");
Controls.Add(calendar);
```

**Data binding.** `Value` (`NepaliDate?`) and `ValueAd` (`DateTime?`, midnight) raise `ValueChanged` /
`ValueAdChanged` and `INotifyPropertyChanged.PropertyChanged`, so they bind both ways. Bind `ValueAd` to a
`DateTime`/`date` database column:

```csharp
picker.DataBindings.Add(nameof(NepaliDatePicker.ValueAd), customerBindingSource, "DateOfBirth",
    true, DataSourceUpdateMode.OnPropertyChanged, DBNull.Value);
```

**Methods** (both controls): `ShowMonth(year, month)`, `PreviousMonth()`, `NextMonth()`, `SelectDate(date)` (as a
click; false for a disabled day), `SetRange(start, end)`, `Clear()`, `HandleKey(Keys)` (automation and tests);
`NepaliDatePicker` also has `ShowDropDown()`, `CloseDropDown()`, `DroppedDown`, `CommitText()`, `InputError`,
`ReadOnly`, `DropDownCalendar` and the events `DropDown` and `CloseUp`. Read-only: `DisplayYear`, `DisplayMonth`,
`FocusedDate`.

**DPI.** All sizes are given at 96 DPI and scaled with the control's DPI (per-monitor on .NET 8 with
`ApplicationHighDpiMode` `PerMonitorV2`). The calendar sizes itself (`AutoSize`) from `CellSize`, the font and the DPI.

## WPF

```xml
<Window xmlns:np="clr-namespace:IoNepal.NepaliDate.Wpf;assembly=IoNepal.NepaliDate.Wpf">
    <StackPanel Margin="16">
        <np:NepaliDatePicker Value="{Binding DateOfBirthBs}" MaxDate="2090-12-01" Width="240" />
        <np:NepaliDatePicker ValueAd="{Binding DateOfBirth}" LanguageCode="en" DisplayFormat="EEE, d MMMM yyyy" />
        <np:NepaliCalendar Mode="Range" LanguageCode="en" FirstDayOfWeek="1" WeekendDays="0,6" ShowAdDates="True"
                           SelectedRangeStart="{Binding From}" SelectedRangeEnd="{Binding To}"
                           MonthChanged="OnMonthChanged" />
    </StackPanel>
</Window>
```

`Value`, `ValueAd`, `SelectedRangeStart` and `SelectedRangeEnd` bind two-way by default. Callbacks are set in code:

```csharp
calendar.IsDateDisabled = d => d.Weekday == 6;
calendar.DayDecorator = d => d.Month == 1 && d.Day == 1
    ? new NepaliDayDecoration { DotBrush = Brushes.DarkOrange, Label = "★", Tooltip = "New Year" }
    : null;
picker.ValueChanged += (s, e) => Debug.WriteLine($"{e.OldValue} → {e.NewValue}");
```

The language property is called `LanguageCode` because `FrameworkElement.Language` already exists in WPF.

Routed events: `ValueChanged` (`RoutedPropertyChangedEventHandler<NepaliDate?>`), `RangeChanged`, `MonthChanged`
(`NepaliMonthChangedEventArgs` with `Year`, `Month`), and on the field `DropDownOpened`, `DropDownClosed`.
Methods: `ShowMonth`, `PreviousMonth`, `NextMonth`, `SelectDate`, `Clear`, `ResetView`, `FocusTarget`,
`HandleKey(Key, ModifierKeys)`; the field adds `IsDropDownOpen`, `CommitText()`, `InputError`/`HasInputError`,
`IsReadOnly`, `Text`, `DisplayText`, `Calendar` (the popup calendar).

**Lookless.** The default templates are in `Themes/Generic.xaml`. Template parts: `PART_Days` and `PART_List`
(`ItemsControl`) in `NepaliCalendar`; `PART_TextBox`, `PART_Popup` and `PART_Calendar` in `NepaliDatePicker`. A
custom template binds to the read-only properties `Days` (42 `NepaliCalendarDay`), `Weekdays`, `ListItems`,
`ListColumns`, `Title`, `AdTitle`, `CurrentView`, `DaysVisibility`, `ListVisibility`, `FooterVisibility`, … and uses the
commands `NepaliCalendar.PreviousCommand`, `NextCommand`, `TitleCommand`, `SelectDayCommand`, `SelectItemCommand`,
`TodayCommand`, `ClearCommand`. Day and list buttons are `NepaliCalendarDayButton` and `NepaliCalendarListButton`
(styled by type).

## Settings

| Setting | WinForms | WPF | Default | Meaning |
|---|---|---|---|---|
| value | `Value`, `ValueAd` | `Value`, `ValueAd` | none | Selected date (single mode) |
| mode | `Mode` | `Mode` | `Single` | `Single` or `Range` |
| rangeStart, rangeEnd | `SelectedRangeStart`, `SelectedRangeEnd`, `SetRange()` | `SelectedRangeStart`, `SelectedRangeEnd` | none | Range; end ≥ start (swapped if needed) |
| language | `Language` | `LanguageCode` | `"ne"` | `en`, `ne` or `hi` |
| devanagariDigits | `DevanagariDigits` | `DevanagariDigits` | empty = yes for ne/hi | Digits in grid, title and field |
| firstDayOfWeek | `FirstDayOfWeek` | `FirstDayOfWeek` | `0` (Sunday) | 0–6 |
| weekendDays | `WeekendDays` | `WeekendDays` | `6` (Saturday) | Holiday-coloured days, e.g. `"0,6"` |
| minDate, maxDate | `MinDate`, `MaxDate` | `MinDate`, `MaxDate` | library range | Limits; navigation stops there |
| isDateDisabled | `IsDateDisabled` | `IsDateDisabled` | none | `Func<NepaliDate, bool>` |
| dayDecorator | `DayDecorator` | `DayDecorator` | none | `Func<NepaliDate, NepaliDayDecoration?>`: `Label`, dot, text/back colour, `Tooltip` |
| showAdDates | `ShowAdDates` | `ShowAdDates` | `false` | AD numbers and AD months |
| showOtherMonths | `ShowOtherMonths` | `ShowOtherMonths` | `true` | Neighbouring months' days |
| showTodayButton, showClearButton | `ShowTodayButton`, `ShowClearButton` | same | `true`, `false` | Footer buttons |
| displayFormat | `DisplayFormat` | `DisplayFormat` (field) | `d MMMM yyyy` | Library pattern: `yyyy yy MMMM MM M dd d EEEE EEE` |
| placeholder | `Placeholder` | `Placeholder` (field) | per language | Field placeholder |
| disabled, readOnly | `Enabled`, `ReadOnly` (field) | `IsEnabled`, `IsReadOnly` (field) | | |
| today (tests, demos) | `TodayDate` | `TodayDate` | Nepal today | A fixed "today" |
| theme | see below | see below | light | |

## Theming

**WinForms** — properties on each control (category *Nepali Date Theme*): `Theme` (`Light`/`Dark` preset),
`PrimaryColor` (selection, today ring, buttons), `OnPrimaryColor`, `BackgroundColor`, `SurfaceColor` (header),
`TextColor`, `MutedTextColor` (other months, AD numbers, weekday names), `WeekendColor`, `DisabledColor`,
`RangeColor`, `TodayBorderColor`, `BorderColor`, `BorderRadius`, `CellSize`, `ShowShadow` (elevation of the
drop-down) and the control's `Font` (family and size). A colour set one by one stays when `Theme` changes; *Reset*
in the Properties window returns it to the preset.

**WPF** — brushes and sizes are resources with the keys of `NepaliCalendarResources`: `PrimaryBrushKey`,
`OnPrimaryBrushKey`, `BackgroundBrushKey`, `SurfaceBrushKey`, `TextBrushKey`, `MutedTextBrushKey`,
`WeekendBrushKey`, `DisabledBrushKey`, `RangeBrushKey`, `TodayBorderBrushKey`, `BorderBrushKey`, `HoverBrushKey`,
`CornerRadiusKey`, `HeaderCornerRadiusKey`, `DayCornerRadiusKey`, `CellSizeKey` (double), `BorderThicknessKey`,
`ShadowEffectKey`, `FontFamilyKey`, `FontSizeKey`. Define any of them in Application, Window or control resources:

```xml
<Window.Resources>
    <SolidColorBrush x:Key="{x:Static np:NepaliCalendarResources.PrimaryBrushKey}" Color="#00875A" />
    <sys:Double x:Key="{x:Static np:NepaliCalendarResources.CellSizeKey}">44</sys:Double>
</Window.Resources>
```

Dark preset: merge `/IoNepal.NepaliDate.Wpf;component/Themes/Dark.xaml` (or `Light.xaml`), call
`NepaliPickerThemes.Dark()`, or set the attached property on any container:

```xml
<Grid np:NepaliPickerThemes.Theme="Dark"> … </Grid>
```

## Demo

`samples/DesktopDemo` is a WinForms window with an inline calendar with holidays, a dark English range calendar
with AD dates, and drop-down fields (date of birth up to today, Saturdays disabled, Hindi with a custom colour, a
range inside the current fiscal year, a dark field). Run it with `dotnet run --project samples/DesktopDemo`.

## Build and test

The tests are a plain console program (no test framework). They check the shared picker logic (the grid of 2082
Baisakh, which starts on a Monday, with every first day of the week; navigation across year ends; min/max limits;
disabled days; range order; typed input; languages and digits; keyboard; month and year lists), the WinForms
controls (properties, keys, events, data binding, accessible names) and the WPF controls (dependency properties,
routed events, UI Automation names), and render both to PNG files to check that theme settings reach the output.
No window is shown.

```sh
dotnet build IoNepal.NepaliDate.Desktop.sln -c Release
dotnet run --project tests/PickerTests -c Release -f net8.0-windows --no-build -- png-out   # PNGs optional
dotnet run --project tests/PickerTests -c Release -f net48 --no-build                      # .NET Framework 4.8
dotnet pack src/IoNepal.NepaliDate.WinForms -c Release -o artifacts
dotnet pack src/IoNepal.NepaliDate.Wpf -c Release -o artifacts
```

CI (GitHub Actions, `runs-on: windows-latest`, from the repository root):

```yaml
- uses: actions/setup-dotnet@v4
  with: { dotnet-version: '8.0.x' }
- run: dotnet build libraries/dotnet-desktop/IoNepal.NepaliDate.Desktop.sln -c Release
- run: dotnet run --project libraries/dotnet-desktop/tests/PickerTests -c Release -f net8.0-windows --no-build -- "${{ runner.temp }}/picker-png"
- run: dotnet run --project libraries/dotnet-desktop/tests/PickerTests -c Release -f net48 --no-build
- run: dotnet pack libraries/dotnet-desktop/src/IoNepal.NepaliDate.WinForms -c Release -o artifacts
- run: dotnet pack libraries/dotnet-desktop/src/IoNepal.NepaliDate.Wpf -c Release -o artifacts
```

The packages reference the library project while developing; packed, they depend on `IoNepal.NepaliDate` 1.0.1.

## Licence

Free to use; modified copies may not be published. See [LICENSE](LICENSE). Where your program lists the software
it uses, mention "ionepal Nepali Date by Jyotis Patro (ionepal.com)".
