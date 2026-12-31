<!-- ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE). -->
# Nepali date picker for .NET MAUI

[![ionepal Nepali date pickers](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/overview.png)](https://ionepal.com/nepali-date-picker)

*The ionepal pickers on web, Flutter, WPF and Blazor. This package follows the same design.*

```sh
dotnet add package IoNepal.NepaliDate.Maui
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date pickers for **.NET MAUI** (Android, iOS, Mac Catalyst, Windows), by
**Jyotis Patro** ([ionepal.com](https://ionepal.com/for-banks)). Built on
[IoNepal.NepaliDate](https://www.nuget.org/packages/IoNepal.NepaliDate), with the same features and settings as the
ionepal pickers for the web, Angular, Flutter, Android, iOS and Windows desktop
([PICKER-SPEC.md](https://github.com/ionepal/nepali-date/blob/main/PICKER-SPEC.md)), so a bank's website, app and
desktop program look and behave alike.

| Control | What it is |
|---|---|
| `NepaliCalendarView` | An always-visible calendar (single date or range) |
| `NepaliDatePicker` | A field showing the value; a tap opens the calendar in a popup; optional typed input |
| `NepaliDatePickerDialog` | `ShowAsync` / `ShowRangeAsync` from code, returning the chosen date or range |

Targets: `net10.0-android` (API 21+), `net10.0-ios` (15+), `net10.0-maccatalyst` (15+), `net10.0-windows10.0.19041.0`
(Windows 10 1809+). Depends only on `IoNepal.NepaliDate` and `Microsoft.Maui.Controls`; no third-party packages
(no CommunityToolkit). Nothing is fetched from the network and no fonts are bundled: Devanagari text uses the
system fonts.

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. See https://ionepal.com/surya-dhruva. The pickers cover the whole range of
the library, BS 1000 to BS 5001.

## Install

```sh
dotnet add package IoNepal.NepaliDate.Maui
```

## Register (MauiProgram.cs)

```csharp
using IoNepal.NepaliDate.Maui;

public static MauiApp CreateMauiApp()
{
    var builder = MauiApp.CreateBuilder();
    builder
        .UseMauiApp<App>()
        .UseNepaliDatePicker();
    return builder.Build();
}
```

## What the user sees and can do

- A header with previous/next buttons and the month title. Tap the title for the 12 months, tap again for a page of
  20 years; choosing a year goes back to its months, choosing a month back to its days. The Android back button
  leaves these lists first.
- Weekday headers and six weeks of days. Days of the neighbouring months are faded (`ShowOtherMonths`).
- The selected day is a filled circle, today has a ring, a range is a band between two filled circles, disabled days
  are faded and struck through and cannot be tapped, weekend days (Saturday by default) are in the holiday colour.
- Optional small AD day numbers under the BS day and the AD months under the title ("Apr–May 2025") with `ShowAdDates`.
- Footer buttons Today and (optional) Clear; in the popup also Cancel, and OK in range mode.
- Every day is one accessibility element with a name such as "Monday, 1 Baisakh 2082, today" (in the chosen
  language) for TalkBack, VoiceOver and Narrator. Day cells are 44 × 44 by default (the minimum touch target).

## XAML

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:np="http://ionepal.com/schemas/nepali-date">
    <VerticalStackLayout Padding="16" Spacing="12">

        <!-- a field with a popup calendar -->
        <np:NepaliDatePicker SelectedDate="{Binding BirthDate}" Language="en" Placeholder="Date of birth" />

        <!-- typed input as well, Nepali, limits -->
        <np:NepaliDatePicker AllowTyping="True" Language="ne"
                             MinimumDate="2080-01-01" MaximumDate="2085-12-30" DisplayFormat="yyyy-MM-dd" />

        <!-- a range in a popup (OK / Cancel) -->
        <np:NepaliDatePicker SelectionMode="Range" RangeStart="{Binding From}" RangeEnd="{Binding To}" />

        <!-- an inline calendar -->
        <np:NepaliCalendarView SelectedDate="2082-01-15" ShowAdDates="True" WeekendDays="0,6" FirstDayOfWeek="1" />
    </VerticalStackLayout>
</ContentPage>
```

Dates in XAML are written `yyyy-MM-dd` (also `2082/1/15`, `15 Baisakh 2082` or Devanagari digits); weekday lists as
`"6"` or `"0,6"` (0 = Sunday … 6 = Saturday).

## C#

```csharp
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Maui;

var calendar = new NepaliCalendarView
{
    Language = "en",
    SelectedDate = NepaliDate.Of(2082, 1, 15),
    MaximumDate = NepaliDate.Today(),
    IsDateDisabled = d => d.Weekday == 6,                       // no Saturdays
    DayDecorator = d => d.Month == 1 && d.Day == 1
        ? new NepaliDayDecoration { Label = "नयाँ वर्ष", DotColor = Colors.Red, Tooltip = "New Year" }
        : null,
};
calendar.DateSelected += (s, e) => Console.WriteLine($"{e.OldDate} → {e.NewDate}");
calendar.MonthChanged += (s, e) => Console.WriteLine($"showing {e.Year}-{e.Month}");

// a popup from code (call on the UI thread)
NepaliDate? d = await NepaliDatePickerDialog.ShowAsync(this, new NepaliDatePickerOptions { Language = "en", ShowAdDates = true });
(NepaliDate Start, NepaliDate End)? r = await NepaliDatePickerDialog.ShowRangeAsync(this);

// the full result tells "cancelled" from "cleared"
NepaliDatePickerResult res = await NepaliDatePickerDialog.ShowForResultAsync(Navigation,
    new NepaliDatePickerOptions { ShowClearButton = true, SelectedDate = current });
if (!res.IsCancelled) current = res.Value;   // null = cleared
```

`NepaliDatePicker.OpenAsync()` opens a field's popup from code. The popup is a transparent modal page
(`Navigation.PushModalAsync`) with a dimmed background; tapping outside the card, Cancel or the back button closes it
without a change.

## MVVM

`SelectedDate`, `RangeStart` and `RangeEnd` bind two-way by default. Commands report every change:

```xml
<np:NepaliDatePicker SelectedDate="{Binding DueDate}"
                     SelectedDateChangedCommand="{Binding DueDateChangedCommand}" />
<np:NepaliCalendarView SelectionMode="Range" RangeStart="{Binding From}" RangeEnd="{Binding To}"
                       RangeChangedCommand="{Binding RangeCommand}" />
```

```csharp
public NepaliDate? DueDate { get => _due; set { _due = value; OnPropertyChanged(); } }
public ICommand DueDateChangedCommand => new Command<NepaliDate?>(d => Save(d));            // parameter: the new value
public ICommand RangeCommand => new Command<NepaliRangeChangedEventArgs>(e => Load(e.Start, e.End));
```

`IsDateDisabled` and `DayDecorator` are bindable too (bind them to `Func<NepaliDate, bool>` and
`Func<NepaliDate, NepaliDayDecoration?>` properties of the view model).

## Theming

With no colour set, the pickers use the ionepal light or dark colours, following the app theme
(`Theme="System"`, the default — the same as an `AppThemeBinding`, and it changes live when the user switches
light/dark). `Theme="Light"` or `Theme="Dark"` fixes a preset. Any colour you set wins over the preset, and every
colour property accepts an `AppThemeBinding`:

```xml
<np:NepaliCalendarView PrimaryColor="{AppThemeBinding Light=#0A6B45, Dark=#6EE7B7}"
                       OnPrimaryColor="{AppThemeBinding Light=White, Dark=#06281B}"
                       WeekendColor="#C8102E" CornerRadius="16" CellSize="48" FontSize="15" />
```

To style every picker of an app, use an implicit style:

```xml
<Style TargetType="np:NepaliDatePicker">
    <Setter Property="Language" Value="en" />
    <Setter Property="PrimaryColor" Value="{AppThemeBinding Light=#003893, Dark=#7EA6FF}" />
</Style>
```

| Preset colour | Light | Dark |
|---|---|---|
| Primary | `#003893` | `#7EA6FF` |
| OnPrimary | `#FFFFFF` | `#0B1220` |
| Surface | `#FFFFFF` | `#1B1F27` |
| Header | `#F3F5FA` | `#252B36` |
| Text | `#1C2230` | `#E7EAF0` |
| MutedText | `#7C8598` | `#8D96A8` |
| Weekend | `#C8102E` | `#FF7A8A` |
| Disabled | `#C4C9D3` | `#4B5262` |
| Range | `#DCE6FB` | `#2A3D66` |
| Border | `#DDE2EA` | `#363D4A` |

## Every property

Both controls (`NepaliCalendarView`, `NepaliDatePicker`):

| Property | Type | Default | Meaning |
|---|---|---|---|
| `SelectedDate` | `NepaliDate?` | null | Selected date (single mode); two-way |
| `SelectionMode` | `NepaliSelectionMode` | `Single` | `Single` or `Range` |
| `RangeStart`, `RangeEnd` | `NepaliDate?` | null | Selected range (end ≥ start); two-way |
| `Language` | `string` | `"ne"` | `en`, `ne` or `hi`: names, buttons, accessibility, error messages |
| `DevanagariDigits` | `bool?` | null | null = yes for ne/hi, no for en |
| `FirstDayOfWeek` | `int` | 0 | First column, 0 = Sunday … 6 = Saturday |
| `WeekendDays` | `int[]` | `{ 6 }` | Days in the holiday colour |
| `MinimumDate`, `MaximumDate` | `NepaliDate?` | library range | Limits; navigation stops there |
| `IsDateDisabled` | `Func<NepaliDate, bool>?` | null | Days that cannot be chosen |
| `DayDecorator` | `Func<NepaliDate, NepaliDayDecoration?>?` | null | Label, dot, text/background colour, tooltip per day |
| `ShowAdDates` | `bool` | false | AD day numbers and AD months in the title |
| `ShowOtherMonths` | `bool` | true | Days of the neighbouring months (faded, selectable) |
| `ShowTodayButton`, `ShowClearButton` | `bool` | true, false | Footer buttons |
| `Theme` | `NepaliPickerTheme` | `System` | `System`, `Light` or `Dark` preset |
| `PrimaryColor` | `Color?` | preset | Selection, today ring, buttons |
| `OnPrimaryColor` | `Color?` | preset | Text on the primary colour |
| `SurfaceColor` | `Color?` | preset | Background of the calendar and the field |
| `HeaderColor` | `Color?` | preset | Background of the calendar header |
| `TextColor` | `Color?` | preset | Text |
| `MutedTextColor` | `Color?` | preset | Other months, AD numbers, weekday headers, placeholder |
| `WeekendColor` | `Color?` | preset | Weekend days, error text |
| `DisabledColor` | `Color?` | preset | Days that cannot be chosen |
| `RangeColor` | `Color?` | preset | Band behind a range |
| `TodayBorderColor` | `Color?` | primary | Ring around today |
| `BorderColor` | `Color?` | preset | Outer border, footer line |
| `CornerRadius` | `double` | 12 | Card corners (the field and header use two thirds) |
| `CellSize` | `double` | 44 | Day cell size = touch target (at least 24) |
| `FontFamily` | `string?` | null | null = system font (has Devanagari) |
| `FontSize` | `double` | 14 | Base font size |
| `SelectedDateChangedCommand` | `ICommand?` | null | Executed with the new `NepaliDate?` |
| `RangeChangedCommand` | `ICommand?` | null | Executed with a `NepaliRangeChangedEventArgs` |

Events: `DateSelected` (`NepaliDateChangedEventArgs`: `OldDate`, `NewDate`) and `RangeChanged`
(`NepaliRangeChangedEventArgs`: `Start`, `End`) — raised for changes by the user and by code.

`NepaliCalendarView` only: event `MonthChanged` (`Year`, `Month`), read-only `DisplayYear` / `DisplayMonth`,
methods `ShowMonth(year, month)`, `ShowSelectedOrToday()`, `ShowMonthChooser()` and `ShowYearChooser()`.

`NepaliDatePicker` only:

| Property / member | Default | Meaning |
|---|---|---|
| `DisplayFormat` | `"d MMMM yyyy"` | Library format pattern of the shown value |
| `Placeholder` | language-specific | Text when there is no value |
| `AllowTyping` | false | The field is an Entry that accepts `2082-01-15`, `2082/1/15`, `15 Baisakh 2082`, Devanagari digits (ranges: `2082-01-03 – 2082-01-09`). Invalid text shows an error in the chosen language and keeps the old value |
| `IsReadOnly` | false | Shows the value; cannot open or type |
| `IsOpen`, `ErrorText` | | The popup is open; the current error message |
| `OpenAsync()` | | Opens the popup from code |
| `Opened`, `Closed` | | Popup events |

`NepaliDatePickerOptions` (for `NepaliDatePickerDialog`) has the same settings as plain properties
(colours, `CornerRadius`, `CellSize`, `FontSize` are nullable: null = preset).

## Platform notes

- Days are tapped (no keyboard arrow navigation inside the grid). On Windows and Mac the header and footer buttons
  can be reached with Tab.
- With `AllowTyping` the field's inner Entry has the platform border/underline removed (only that Entry; other
  Entries of the app are not touched).
- iOS: the popup uses `UIModalPresentationStyle.OverFullScreen`, so the page behind stays visible under the dim.

## Licence

Free to use in any application, commercial or not. Modified copies may not be published. See [LICENSE](LICENSE).
