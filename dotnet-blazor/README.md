<!-- ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE). -->
# Nepali date picker for Blazor

[![Nepali date picker for Blazor: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-blazor.png)](https://ionepal.com/nepali-date-picker)

```sh
dotnet add package IoNepal.NepaliDate.Blazor
```

```razor
<NepaliDatePicker @bind-Value="birthDate" Language="en" ShowAdDates="true" />

@code { NepaliDate? birthDate; }
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date pickers for Blazor, by **Jyotis Patro** ([ionepal.com](https://ionepal.com/for-banks)).
Built on [IoNepal.NepaliDate](https://www.nuget.org/packages/IoNepal.NepaliDate), with the same features, settings and
look as the ionepal pickers for the web, Angular, Flutter, Android, iOS and Windows desktop
([PICKER-SPEC.md](https://github.com/ionepal/nepali-date/blob/main/PICKER-SPEC.md)), so a bank's website, app and
back office look and behave alike.

| Component | What it is |
|---|---|
| `<NepaliCalendar>` | Inline calendar: single date (`@bind-Value`) or range (`@bind-RangeStart` / `@bind-RangeEnd`) |
| `<NepaliDatePicker>` | Text field + popup calendar. An `InputBase<NepaliDate?>`: works in `EditForm` with validation |
| `<NepaliDateRangePicker>` | Text field + popup calendar for a start–end range |

- Blazor Server, Blazor WebAssembly and .NET 8+ Blazor Web Apps (any interactive render mode). Under static server
  rendering the components render their value (the field shows the date, the calendar shows its month) without
  interactivity.
- Targets `net8.0` (for .NET 8 and 9 apps) and `net10.0`. Depends only on `IoNepal.NepaliDate` and
  `Microsoft.AspNetCore.Components.Web`.
- Written in Razor/C#. One tiny optional JavaScript module (loaded on demand) keeps the page from scrolling on calendar
  keys and keeps the popup on screen; without it everything still works.
- Nothing is fetched from the network and no fonts are bundled (system fonts with Devanagari support are used).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. See https://ionepal.com/surya-dhruva. The pickers cover the whole range of
the library, BS 1000 to BS 5001.

## Install

```sh
dotnet add package IoNepal.NepaliDate.Blazor
```

In `_Imports.razor` (of the app, or of the client project in a Web App with WebAssembly):

```razor
@using IoNepal.NepaliDate
@using IoNepal.NepaliDate.Blazor
```

Add the stylesheet to the page head (`App.razor` in a Web App, `wwwroot/index.html` in WebAssembly,
`Pages/_Host.cshtml` / `_Layout.cshtml` in older Server apps):

```html
<link rel="stylesheet" href="_content/IoNepal.NepaliDate.Blazor/nepali-date-picker.css" />
```

Nothing has to be registered in `Program.cs`.

## Inline calendar

```razor
<NepaliCalendar @bind-Value="date" />
<p>Chosen: @date  (AD @date.ToDateTime()?.ToString("yyyy-MM-dd"))</p>

@code {
    private NepaliDate? date = NepaliDate.Today();
}
```

Range:

```razor
<NepaliCalendar Mode="NepaliPickerMode.Range" @bind-RangeStart="from" @bind-RangeEnd="to"
                RangeChanged="r => Console.WriteLine(r)" Language="en" />

@code {
    private NepaliDate? from, to;
}
```

## Field + popup in an EditForm

```razor
<EditForm Model="customer" OnValidSubmit="Save">
    <DataAnnotationsValidator />
    <label for="dob">Date of birth</label>
    <NepaliDatePicker id="dob" @bind-Value="customer.BirthDate" Language="en" DisplayName="Date of birth"
                      MaxDate="NepaliDate.Today()" />
    <ValidationMessage For="() => customer.BirthDate" />
    <button type="submit">Save</button>
</EditForm>

@code {
    private readonly Customer customer = new();

    public class Customer
    {
        [Required] public NepaliDate? BirthDate { get; set; }
    }
}
```

- The field shows the value with `DisplayFormat` (default `d MMMM yyyy`, e.g. "१ वैशाख २०८२" or "1 Baisakh 2082").
- Typed dates are accepted: `2082-01-15`, `2082/01/15`, `2082.01.15`, `15 Baisakh 2082`, `Baisakh 15, 2082`,
  `१५ वैशाख २०८२`, with ASCII or Devanagari digits. Typed text is read when the field loses focus (change event).
- Text that is not a valid date becomes a validation message of the field in the chosen language ("Enter a valid
  date, for example 2082-01-15" / "सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५" / "सही तारीख लिखें, जैसे २०८२-०१-१५"); a
  date outside the limits or disabled gives "This date cannot be chosen". The input gets `aria-invalid="true"` and the
  usual `invalid` / `valid` / `modified` field classes; `ValidationMessage` shows the text. Outside an `EditForm`
  the message is shown under the field (`ShowErrorText`).
- Attributes such as `id`, `name`, `class`, `required`, `autofocus`, `aria-label` go to the `<input>` (like
  `InputDate`). Use `ContainerClass` / `ContainerStyle` for the outer element (field and popup).
- `DisplayName` is used as the accessible name of the field when there is no `<label for>` or `aria-label`.

Range field:

```razor
<NepaliDateRangePicker @bind-RangeStart="from" @bind-RangeEnd="to" Language="en" />
```

Typed ranges: `2082-01-01 – 2082-01-15`, `2082-01-01 - 2082-01-15`, `2082-01-01 to 2082-01-15`,
`२०८२-०१-०१ देखि २०८२-०१-१५`, or ISO `2082-01-01/2082-01-15` (ends are put in order).

## Blazor Server, WebAssembly, Web App

The same markup works everywhere:

- **Blazor Web App (.NET 8+)**: give the page or component an interactive render mode
  (`@rendermode InteractiveServer`, `InteractiveWebAssembly` or `InteractiveAuto`). With `InteractiveWebAssembly` /
  `InteractiveAuto`, reference the package from the `.Client` project. Without a render mode (static server
  rendering) the components only display their value.
- **Blazor Server** (`AddServerSideBlazor`) and **Blazor WebAssembly** (standalone): use the components directly.

## AD dates and EF Core models (`DateTime` / `DateOnly`)

The pickers bind to `NepaliDate?`. For models that store AD dates, use the conversion helpers:

```csharp
using IoNepal.NepaliDate.Blazor;

public class Customer
{
    public DateTime? BirthDate { get; set; }               // stored column (AD)

    [NotMapped]
    public NepaliDate? BirthDateBs                          // bound to the picker
    {
        get => BirthDate.ToNepaliDate();
        set => BirthDate = value.ToDateTime();
    }
}
```

```razor
<NepaliDatePicker @bind-Value="customer.BirthDateBs" />
```

Helpers: `DateTime?.ToNepaliDate()`, `DateOnly?.ToNepaliDate()`, `NepaliDate?.ToDateTime()`,
`NepaliDate?.ToDateOnly()` (and the non-nullable forms). The library itself also has `NepaliDate.FromAd(...)`,
`ToDateTime()`, `ToDateOnly()` and `ToAd()`.

## Settings

All are optional `[Parameter]`s; the same on all three components unless noted.

| Parameter | Default | Meaning |
|---|---|---|
| `Value` / `ValueChanged` (`@bind-Value`) | `null` | Selected date (`NepaliCalendar` single mode, `NepaliDatePicker`) |
| `Mode` | `Single` | `NepaliCalendar` only: `NepaliPickerMode.Single` or `Range` |
| `RangeStart`, `RangeEnd` (`@bind-RangeStart`, `@bind-RangeEnd`) | `null` | Selected range (end ≥ start) |
| `Language` | `"ne"` | `"en"`, `"ne"` or `"hi"`: month/weekday names, buttons, accessible names, messages |
| `DevanagariDigits` | `null` (yes for ne/hi, no for en) | Digits in the grid, title and field |
| `FirstDayOfWeek` | `0` (Sunday) | 0–6 |
| `WeekendDays` | `[6]` (Saturday) | Days coloured as holidays, e.g. `new[] { 0, 6 }` |
| `MinDate`, `MaxDate` | library limits | Days outside cannot be chosen or typed; navigation stops there |
| `IsDateDisabled` | `null` | `Func<NepaliDate, bool>`; true = cannot be chosen |
| `DayDecorator` | `null` | `Func<NepaliDate, NepaliDayDecoration?>`: `Label`, `DotColor`, `CssClass`, `Style`, `Tooltip` |
| `ShowAdDates` | `false` | AD day numbers in the cells and AD months in the title ("Apr–May 2025") |
| `ShowOtherMonths` | `true` | Leading/trailing days of the neighbouring months (shown faded, choosable) |
| `ShowTodayButton`, `ShowClearButton` | `true`, `false` | Footer buttons |
| `DisplayFormat` | `"d MMMM yyyy"` | Field pickers: library pattern (`yyyy MM M dd d MMMM EEEE EEE`, `'text'`) |
| `Placeholder` | "Select date" (in the language) | Field pickers |
| `Disabled`, `ReadOnly` | `false` | Read-only calendars can be browsed but not changed |
| `Theme` | `Light` | `NepaliPickerTheme.Light`, `Dark` or `Auto` (follows `prefers-color-scheme`) |
| `CustomTheme` | `null` | `NepaliPickerThemeOptions` written as `--np-*` variables (see Theming) |
| `Today` | today in Nepal | A fixed "today" (tests, demos) |
| `Class`, `Style` | | `NepaliCalendar`, `NepaliDateRangePicker`: outer element |
| `ContainerClass`, `ContainerStyle` | | `NepaliDatePicker`: outer element (`class`/`style` go to the input) |
| other attributes | | `NepaliCalendar`: outer element; field pickers: the `<input>` |
| `ShowErrorText` | `true` | Field pickers: typed-text error under the field (date picker: only outside an `EditForm`) |
| `AutoFocus` | `false` | `NepaliCalendar`: focus the calendar when first shown |
| `DisplayName` | | `NepaliDatePicker` (from `InputBase`): accessible name fallback |

Events (`EventCallback`s): `ValueChanged`, `RangeStartChanged`, `RangeEndChanged`, `RangeChanged`
(`NepaliDateRange` with `Start`, `End`, `IsComplete`), `MonthChanged` (`NepaliMonthChangedEventArgs` with `Year`,
`Month`; raised when the user shows another month), `Committed` (`NepaliCalendar`: a date, a full range, Today or
Clear was chosen), `OnOpen` / `OnClose` (field pickers).

Methods: `NepaliDatePicker.OpenAsync()`, `CloseAsync()`, `IsOpen`, `ErrorText`, `Element` (the input, e.g. for
`FocusAsync()`); the same on `NepaliDateRangePicker`; `NepaliCalendar.ShowMonth(year, month)`, `ShownYear`,
`ShownMonth`.

Every value is the library's `NepaliDate`; the AD date is `date.ToDateTime()`, `date.ToDateOnly()` or `date.ToAd()`.

### Every parameter at once

```razor
<NepaliDatePicker @bind-Value="date"
                  Language="en" DevanagariDigits="false" FirstDayOfWeek="1" WeekendDays="weekend"
                  MinDate="NepaliDate.Of(2080, 1, 1)" MaxDate="NepaliDate.Of(2090, 12, 30)"
                  IsDateDisabled="d => d.Weekday == 6" DayDecorator="Holiday"
                  ShowAdDates="true" ShowOtherMonths="false" ShowTodayButton="true" ShowClearButton="true"
                  DisplayFormat="EEEE, d MMMM yyyy" Placeholder="Pick a BS date"
                  Disabled="false" ReadOnly="false" Theme="NepaliPickerTheme.Auto" CustomTheme="brand"
                  ContainerClass="w-100" ContainerStyle="--np-cell-size: 44px" id="txn-date" class="my-input"
                  OnOpen="() => Log(&quot;open&quot;)" OnClose="() => Log(&quot;close&quot;)"
                  MonthChanged="m => Log(m.ToString())" />

@code {
    private NepaliDate? date;
    private static readonly int[] weekend = { 0, 6 };
    private readonly NepaliPickerThemeOptions brand = new() { PrimaryColor = "#0b7a4b", RangeColor = "#d4f1e3" };

    private static NepaliDayDecoration? Holiday(NepaliDate d) =>
        d.Month == 6 && d.Day == 10 ? new NepaliDayDecoration { Label = "★", DotColor = "#c8102e", Tooltip = "Dashain", CssClass = "holiday" } : null;

    private static void Log(string s) => Console.WriteLine(s);
}
```

## Theming

The stylesheet is the ionepal web picker's, with the **same `--np-*` CSS custom properties**, so one theme styles
the web, Angular and Blazor pickers alike. Set them on the component's outer element or any ancestor:

```css
.np-root {
  --np-primary: #0b7a4b;        /* selection, today ring, buttons */
  --np-on-primary: #fff;        /* text on the selection */
  --np-bg: #fff;                /* calendar background */
  --np-surface: #eefaf4;        /* header */
  --np-text: #1c2230;
  --np-muted: #7c8598;          /* other months, AD numbers */
  --np-weekend: #c8102e;        /* weekend days, error text */
  --np-disabled: #c4c9d3;
  --np-range: #d4f1e3;          /* days inside a range */
  --np-today-border: #0b7a4b;
  --np-border: #dde2ea;
  --np-radius: 12px;
  --np-cell-size: 40px;
  --np-font-family: system-ui, sans-serif;
  --np-font-size: 14px;
  --np-shadow: 0 10px 28px rgba(0,0,0,.16);   /* popup elevation */
  --np-hover: rgba(0,0,0,.06);
  --np-focus-ring: #0b7a4b;
  --np-z-index: 1000;           /* popup */
  --np-inline-shadow: none;     /* shadow of the inline calendar */
}
```

Or from C#: `CustomTheme="new NepaliPickerThemeOptions { PrimaryColor = "#0b7a4b", CellSize = 44 }"` (properties
`PrimaryColor OnPrimaryColor BackgroundColor SurfaceColor TextColor MutedTextColor WeekendColor DisabledColor
RangeColor TodayBorderColor BorderColor BorderRadius CellSize FontFamily FontSize Shadow`; numbers are pixels), or
inline: `Style="--np-primary: #0b7a4b"` (`ContainerStyle` on `NepaliDatePicker`).

Presets: `Theme="NepaliPickerTheme.Dark"`, or `Auto` to follow the system setting. Your `--np-*` values win over both.

Class names for your own CSS (the web picker's part names with an `np-` prefix):

| Class | Element |
|---|---|
| `np-root` (+ `np-inline-mode` / `np-popup-mode`, `np-dark`, `np-auto`, `np-is-disabled`, `np-is-readonly`, `np-is-open`, `np-is-invalid`) | outer element |
| `np-calendar` | calendar box |
| `np-field`, `np-input`, `np-toggle`, `np-popup`, `np-backdrop`, `np-error-text` | field pickers |
| `np-header`, `np-title`, `np-title-text`, `np-ad-title`, `np-nav` (`np-prev`, `np-next`) | header |
| `np-grid`, `np-weekdays`, `np-weekday` (`np-weekend`), `np-row` | day grid |
| `np-day` + `np-selected`, `np-today`, `np-in-range`, `np-range-start`, `np-range-end`, `np-disabled`, `np-weekend`, `np-other-month`, `np-focused`, `np-hidden`, `np-has-ad`, `np-has-label` | day cells |
| `np-day-num`, `np-day-ad`, `np-day-label`, `np-day-dot` | inside a day |
| `np-month-grid`, `np-month`, `np-year-grid`, `np-year` (+ `np-selected`, `np-current`) | month and year choosers |
| `np-footer`, `np-btn`, `np-today-btn`, `np-clear-btn` | footer |

A `CssClass` returned by `DayDecorator` is added to the day cell:

```css
.np-day.holiday { background: #fff3cd; }
```

## Keyboard and accessibility

- Day grid: arrows move a day/week, PageUp/PageDown a month, Shift+PageUp/PageDown a year, Home/End the start/end of
  the week, Enter/Space choose, Escape closes the month/year list or the popup. Month and year lists: arrows,
  Home/End, PageUp/PageDown, Enter/Space.
- Field: ArrowDown or Alt+ArrowDown opens the popup, Escape closes it; focus moves into the calendar on opening and
  back to the field after choosing.
- ARIA: `role="grid"` with `row` / `columnheader` / `gridcell`, roving `tabindex`, `aria-selected`,
  `aria-disabled`, `aria-current="date"` on today, `aria-multiselectable` in range mode; every day has an accessible
  name such as "Monday, 1 Baisakh 2082" / "सोमबार, १ वैशाख २०८२" (plus "Today", "selected", "start of range",
  "unavailable" and the decoration tooltip); the field is a `combobox` with `aria-expanded` and the popup a `dialog`;
  the shown month is announced through a polite live region.
- A disabled or out-of-limit day cannot be chosen by click, keyboard or typing.

## The shared core

The picker rules (grid, limits, range order, keyboard moves, typed-input parsing, en/ne/hi words, Devanagari digits)
are the same C# files as in `IoNepal.NepaliDate.WinForms` / `.Wpf` (`dotnet-desktop/src/PickerCore`), compiled into
this package as internal linked source. The Blazor components only draw that state.

## Build and tests

```sh
dotnet build IoNepal.NepaliDate.Blazor.sln -c Release
dotnet run --project tests/BlazorPickerTests -c Release -f net8.0 --no-build    # render tests (HtmlRenderer)
dotnet run --project tests/BlazorPickerTests -c Release -f net10.0 --no-build
dotnet pack src/IoNepal.NepaliDate.Blazor -c Release -o artifacts
```

The render tests use the built-in `HtmlRenderer` (no test framework) and drive the components' handlers directly.

Browser test (an installed Chrome and Node 22+; no downloads): start the demo, then drive it over the DevTools protocol.

```sh
dotnet run --project samples/BlazorDemo -c Release --urls http://127.0.0.1:5123 &
node tests/browser/run-chrome.mjs --url http://127.0.0.1:5123 --profile ./chrome-profile [--screenshot demo.png] [--no-sandbox]
```

Offline machines without the `Microsoft.AspNetCore.Components.Web` package can build against the installed shared
framework: `-p:UseAspNetCoreFramework=true`, and `-p:LocalTfmOnly=true` to build `net10.0` only.

## License

Free to use; modified copies may not be published. See [LICENSE](LICENSE).
