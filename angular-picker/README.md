# Nepali date picker for Angular

[![Nepali date picker for Angular: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-angular.png)](https://ionepal.com/nepali-date-picker)

```sh
npm install @ionepal/ngx-nepali-date-picker @ionepal/nepali-date
```

```html
<!-- imports: [FormsModule, NpDateInputComponent] -->
<np-date-input [(ngModel)]="due" language="en" [showAdDates]="true"></np-date-input>
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

`@ionepal/ngx-nepali-date-picker`: Bikram Sambat date pickers for **Angular 17–20**, built on the official
[`@ionepal/nepali-date`](https://www.npmjs.com/package/@ionepal/nepali-date) library by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)).

- `<np-date-picker>`: inline calendar
- `<np-date-input>`: text field with a popup calendar (no Angular CDK or Material needed)
- Standalone components, signals inside, `OnPush`, work with or without zone.js
- `ControlValueAccessor`: `ngModel` and reactive forms; value `NepaliDate | null`, or `{ start, end }` in range mode
- `<np-date-input>` is also a `Validator`: `npDateInvalid` / `npDateUnavailable` while the typed text is not an allowed date
- English, Nepali and Hindi; Devanagari or ASCII digits; keyboard and ARIA grid semantics
- The same look as the Web Component [`<nepali-date-picker>`](../web-picker): same stylesheet, `--np-*` CSS
  variables, `::part()` names and dark preset (the components use `ViewEncapsulation.ShadowDom`)

## Install

```sh
npm install @ionepal/ngx-nepali-date-picker @ionepal/nepali-date
```

`@ionepal/nepali-date-picker` (the framework-free core shared with the Web Component) is installed with it.

## ngModel

```ts
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NepaliDate } from '@ionepal/nepali-date';
import { NpDateInputComponent, NpDatePickerComponent } from '@ionepal/ngx-nepali-date-picker';

@Component({
  selector: 'app-booking',
  standalone: true,
  imports: [FormsModule, NpDatePickerComponent, NpDateInputComponent],
  template: `
    <np-date-input [(ngModel)]="due" language="en" [minDate]="today" [isDateDisabled]="noSaturday"
                   ariaLabel="Due date" showClearButton></np-date-input>

    <np-date-picker [(ngModel)]="day" showAdDates (monthChange)="onMonth($event)"></np-date-picker>
    <p>{{ due?.toString() }} {{ day?.format('d MMMM yyyy', 'ne') }}</p>
  `,
})
export class BookingComponent {
  today = NepaliDate.today();
  due: NepaliDate | null = null;
  day: NepaliDate | null = NepaliDate.of(2082, 1, 15);
  noSaturday = (d: NepaliDate) => d.weekday === 6;
  onMonth(m: { year: number; month: number }) { console.log(m.year, m.month); }
}
```

`[(value)]` also works without forms: `<np-date-picker [(value)]="day">`.

## Reactive forms

```ts
import { Component } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { NepaliDate } from '@ionepal/nepali-date';
import { NP_DATE_PICKER_COMPONENTS, NpDateRange } from '@ionepal/ngx-nepali-date-picker';

@Component({
  selector: 'app-statement',
  standalone: true,
  imports: [ReactiveFormsModule, NP_DATE_PICKER_COMPONENTS],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()">
      <np-date-input formControlName="birth" language="ne"></np-date-input>
      @if (form.controls.birth.hasError('npDateInvalid')) { <small>Invalid date</small> }

      <np-date-input formControlName="period" mode="range" displayFormat="yyyy-MM-dd"></np-date-input>
      <button [disabled]="form.invalid">Send</button>
    </form>
  `,
})
export class StatementComponent {
  form = new FormGroup({
    birth: new FormControl<NepaliDate | null>(null, Validators.required),
    period: new FormControl<NpDateRange | null>({ start: NepaliDate.of(2082, 4, 1), end: NepaliDate.of(2082, 4, 30) }),
  });
  submit() {
    const { birth, period } = this.form.getRawValue();
    console.log(birth?.toString(), period?.start?.toString(), period?.end?.toString(), birth?.toAd());
  }
}
```

`formControl.disable()` disables the picker. Typed text is applied on Enter or blur; it accepts `yyyy-MM-dd`,
`yyyy/MM/dd`, Devanagari digits and month names (`5 Jestha 2082`, `१ वैशाख २०८२`); a range is typed as
`2082-04-01 – 2082-04-30`.

## Inputs (both components)

| Input | Default | Meaning |
|---|---|---|
| `value` | `null` | Selected date (single mode); `NepaliDate` or `'yyyy-MM-dd'` |
| `mode` | `'single'` | `'single'` or `'range'` |
| `rangeStart`, `rangeEnd` | `null` | Selected range (kept in order) |
| `language` | `'ne'` | `'en'`, `'ne'`, `'hi'` |
| `devanagariDigits` | `null` (= true for ne/hi) | Digits in grid, title and field |
| `firstDayOfWeek` | `0` | 0 = Sunday … 6 = Saturday |
| `weekendDays` | `[6]` | Days coloured as holidays |
| `minDate`, `maxDate` | library MIN/MAX | Limits; navigation stops there |
| `isDateDisabled` | `null` | `(date: NepaliDate) => boolean` |
| `dayDecorator` | `null` | `(date) => ({ label?, dotColor?, cssClass?, style?, tooltip? }) \| null` |
| `showAdDates` | `false` | AD day numbers and AD months in the title |
| `showOtherMonths` | `true` | Days of neighbouring months |
| `showTodayButton`, `showClearButton` | `true`, `false` | Footer buttons |
| `showConfirmButtons` | `false` | `<np-date-input>`: Cancel / OK; the value changes only on OK |
| `displayFormat` | `'d MMMM yyyy'` | `<np-date-input>`: library pattern for the field |
| `placeholder` | per language | `<np-date-input>` |
| `disabled`, `readOnly` | `false` | |
| `theme` | `'light'` | `'light'`, `'dark'`, `'auto'` |
| `customTheme` | `null` | `{ primaryColor, onPrimaryColor, backgroundColor, surfaceColor, textColor, mutedTextColor, weekendColor, disabledColor, rangeColor, todayBorderColor, borderColor, borderRadius, cellSize, fontFamily, fontSize, shadow }` |
| `today` | today in Nepal | Day marked as today |
| `ariaLabel`, `required` | | `<np-date-input>`: accessible name, `aria-required` |

Boolean inputs accept attributes (`showAdDates`, `showOtherMonths="false"`).

## Outputs

| Output | Payload | |
|---|---|---|
| `valueChange`, `dateChange` | `NepaliDate \| null` | single mode |
| `rangeChange` | `{ start, end }` | range mode (`<np-date-picker>`: after each pick; `<np-date-input>`: when complete) |
| `rangeStartChange`, `rangeEndChange` | `NepaliDate \| null` | for `[(rangeStart)]` / `[(rangeEnd)]` |
| `monthChange` | `{ year, month }` | month shown changed |
| `opened`, `closed` | – | `<np-date-input>` popup |

Methods: `goToMonth(year, month)`, `focusActiveDay()` (`<np-date-picker>`), `open()`, `close()`, `toggle()`
(`<np-date-input>`).

## Theming

The components use the same CSS custom properties as the Web Component; set them on the element or any ancestor
(they pass into the shadow root), for example from an Angular Material theme:

```css
np-date-picker, np-date-input {
  --np-primary: var(--mat-sys-primary, #003893);
  --np-on-primary: var(--mat-sys-on-primary, #fff);
  --np-bg: var(--mat-sys-surface, #fff);
  --np-surface: var(--mat-sys-surface-container, #f3f5fa);
  --np-text: var(--mat-sys-on-surface, #1c2230);
  --np-range: var(--mat-sys-primary-container, #dce6fb);
  --np-radius: 12px;
  --np-cell-size: 40px;
}
np-date-picker::part(day-weekend) { font-weight: 700; }
np-date-picker::part(holiday) { background: #fff3cd; }   /* cssClass from dayDecorator */
```

All variables: `--np-primary --np-on-primary --np-bg --np-surface --np-text --np-muted --np-weekend --np-disabled
--np-range --np-today-border --np-border --np-radius --np-cell-size --np-font-family --np-font-size --np-shadow
--np-hover --np-focus-ring --np-z-index --np-inline-shadow`. Part names are listed in the
[Web Component README](../web-picker/README.md#theming). `theme="dark"` / `theme="auto"` switch the preset;
`[customTheme]` writes the variables on the element.

## Keyboard and accessibility

Arrows move a day/week, PageUp/PageDown a month (Shift: a year), Home/End to the start/end of the week, Enter/Space
choose, Escape leaves the month/year grid or closes the popup, ArrowDown in the field opens the popup. The day grid
uses `role="grid"`; each day has a full accessible name ("Monday, 1 Baisakh 2082" / "सोमबार, १ वैशाख २०८२").

## How it is built

All calendar logic (grid, limits, range rules, keyboard moves, parsing, labels in three languages, theme variables,
popup placement) comes from `@ionepal/nepali-date-picker/core`, the framework-free module that the Web Component
renders from and that its browser tests cover. The Angular components only bind that model to templates.
`src/lib/np-date-picker.css` is generated from the Web Component's stylesheet by `node scripts/sync-shared.mjs`
(`--check` in CI fails if it is out of date).

## Build and test (CI)

The library is an ng-packagr project. The `ci/` folder is a minimal Angular 17 workspace (the oldest supported
major) that builds and tests it; `ci/package-lock.json` pins its tools:

```sh
cd angular-picker/ci
node prepare.mjs            # checks the generated CSS, copies the library to projects/, packs ../../js and ../../web-picker to vendor/
npm ci                      # installs the versions in package-lock.json
npx ng build ngx-nepali-date-picker                                    # -> ci/dist/ngx-nepali-date-picker
npx ng test ngx-nepali-date-picker --watch=false --browsers=ChromeHeadless
```

`ng test` needs Chrome: set `CHROME_BIN` to its path if Karma does not find it, and in a container running as root
add a Karma launcher with `--no-sandbox`. `prepare.mjs` leaves the two vendored packages without a hash in the lock
file, so `npm ci` keeps working after `js/` or `web-picker/` change.

`ci-latest/` is the same workspace on the newest supported major (Angular 20, TypeScript 5.8, zone.js 0.15, with its
own `package-lock.json`): run the same four commands there so both ends of the supported range are built and tested.
Publish from `ci/dist/ngx-nepali-date-picker`.

## License

Free to use; modified copies may not be published. See [LICENSE](LICENSE).
