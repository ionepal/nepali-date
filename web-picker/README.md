# Nepali date picker for the web (React, Vue, HTML)

[![Nepali date picker for the web: Bikram Sambat calendar with Nepali digits, and a dark date range with AD dates](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/picker-web.png)](https://ionepal.com/nepali-date-picker)

[![Choosing a Nepali date in the popup calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/choose-a-date.gif)](https://ionepal.com/nepali-date-picker)

```sh
npm install @ionepal/nepali-date-picker @ionepal/nepali-date
```

```html
<nepali-date-picker id="dob" popup language="en" show-ad-dates></nepali-date-picker>
<script type="module">
  import '@ionepal/nepali-date-picker';
  dob.addEventListener('change', (e) => console.log(e.detail.iso, e.detail.ad)); // "2083-01-15", { year: 2026, month: 4, day: 28 }
</script>
```

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Using this in your bank or app? Tell us: info@ionepal.com

`<nepali-date-picker>`: a Bikram Sambat date picker for any web page, built on the official
[`@ionepal/nepali-date`](https://www.npmjs.com/package/@ionepal/nepali-date) library by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). One custom element, no framework, no runtime dependencies besides
the date library. Works in plain HTML, React, Vue, Svelte, Angular and inside ordinary `<form>`s.

- Inline calendar, or a text field with a popup calendar (`popup`)
- Single date or date range (`mode="range"`)
- English, Nepali and Hindi (month and weekday names, buttons, screen-reader labels), Devanagari or ASCII digits
- Quick month and year navigation, Today / Clear buttons, optional Cancel / OK in the popup
- Min / max dates, disabled-day callback, holiday and event decorations, optional AD dates
- Full keyboard support and ARIA grid semantics
- Themeable with CSS custom properties (`--np-*`) and `::part()`; light, dark and automatic presets
- Form-associated: submits `yyyy-MM-dd` (or `start/end` for a range), supports `required`, reset and `<fieldset disabled>`
- Nothing is fetched from the network; no fonts are bundled

Angular users: see [`@ionepal/ngx-nepali-date-picker`](../angular-picker), which shares this package's calendar
core and design.

## Install

```sh
npm install @ionepal/nepali-date-picker @ionepal/nepali-date
```

```js
import '@ionepal/nepali-date-picker'; // registers <nepali-date-picker>
```

Without a bundler, use an import map:

```html
<script type="importmap">
{ "imports": {
    "@ionepal/nepali-date": "/node_modules/@ionepal/nepali-date/src/index.mjs",
    "@ionepal/nepali-date-picker": "/node_modules/@ionepal/nepali-date-picker/src/index.mjs"
} }
</script>
<script type="module">import '@ionepal/nepali-date-picker';</script>
```

## Plain HTML

```html
<!-- inline calendar, Nepali (default) -->
<nepali-date-picker value="2082-01-15"></nepali-date-picker>

<!-- field + popup, English, AD dates shown -->
<label for="dob">Date of birth</label>
<nepali-date-picker id="dob" popup language="en" show-ad-dates></nepali-date-picker>

<!-- date range, week starting on Monday -->
<nepali-date-picker mode="range" first-day-of-week="1" range-start="2082-01-08" range-end="2082-01-16"></nepali-date-picker>

<script type="module">
  import '@ionepal/nepali-date-picker';
  const dob = document.getElementById('dob');
  dob.addEventListener('change', (e) => {
    console.log(e.detail.value);  // NepaliDate or null
    console.log(e.detail.iso);    // "2082-01-15"
    console.log(e.detail.ad);     // { year: 2025, month: 4, day: 28 }
  });
  dob.isDateDisabled = (d) => d.weekday === 6;            // no Saturdays
  dob.dayDecorator = (d) => d.month === 1 && d.day === 1  // New Year
    ? { dotColor: '#d97706', tooltip: 'New Year', cssClass: 'holiday' } : null;
</script>
```

### In a form

```html
<form method="post">
  <nepali-date-picker name="due" popup required></nepali-date-picker>          <!-- due=2082-05-05 -->
  <nepali-date-picker name="period" popup mode="range"></nepali-date-picker>    <!-- period=2082-04-01/2082-04-10 -->
  <button>Send</button>
</form>
```

The element is form-associated: `new FormData(form)`, `form.reset()` (back to the `value` attribute),
`form.checkValidity()` (`required`, invalid typed text), `<fieldset disabled>` and `<label for>` all work.

## React

React 19 passes properties and `on<event>` handlers to custom elements:

```jsx
import '@ionepal/nepali-date-picker';
import { NepaliDate } from '@ionepal/nepali-date';

export function DueDate({ value, onChange }) {
  return (
    <nepali-date-picker
      popup
      language="en"
      value={value}                               // NepaliDate or "yyyy-MM-dd"
      minDate={NepaliDate.today()}
      isDateDisabled={(d) => d.weekday === 6}
      onchange={(e) => onChange(e.detail.value)}
    />
  );
}
```

React 18 sets attributes only, so set callbacks and listen to events through a ref:

```jsx
import { useEffect, useRef } from 'react';
import '@ionepal/nepali-date-picker';

export function DueDate({ value, onChange }) {
  const ref = useRef(null);
  useEffect(() => {
    const el = ref.current;
    el.isDateDisabled = (d) => d.weekday === 6;
    const handler = (e) => onChange(e.detail.value);
    el.addEventListener('change', handler);
    return () => el.removeEventListener('change', handler);
  }, [onChange]);
  useEffect(() => { ref.current.value = value ?? null; }, [value]);
  return <nepali-date-picker ref={ref} popup language="en" />;
}
```

TypeScript + JSX: declare the tag once, for example
`declare global { namespace JSX { interface IntrinsicElements { 'nepali-date-picker': any } } }`
(React 19: `declare module 'react' { namespace JSX { interface IntrinsicElements { 'nepali-date-picker': any } } }`).

## Vue 3

Tell Vue the tag is a custom element (`vite.config.js`):

```js
vue({ template: { compilerOptions: { isCustomElement: (tag) => tag === 'nepali-date-picker' } } })
```

```vue
<script setup>
import { ref } from 'vue';
import '@ionepal/nepali-date-picker';
const due = ref(null);
const noSaturday = (d) => d.weekday === 6;
</script>

<template>
  <nepali-date-picker popup language="ne" :value="due" .isDateDisabled="noSaturday"
                      @change="due = $event.detail.value" />
  <p>{{ due?.toString() }}</p>
</template>
```

## Settings

Every setting is a property (camelCase). Simple settings are also attributes (kebab-case). Boolean attributes are
on when present (`show-ad-dates`) and can be switched off with `"false"` (`show-other-months="false"`). Date
settings accept a `NepaliDate` (property) or `yyyy-MM-dd` text (attribute or property, Devanagari digits allowed).

| Property | Attribute | Default | Meaning |
|---|---|---|---|
| `value` | `value` | `null` | Selected date (single mode). The attribute is also the form reset value |
| `mode` | `mode` | `'single'` | `'single'` or `'range'` |
| `rangeStart`, `rangeEnd` | `range-start`, `range-end` | `null` | Selected range; stored in order (end ≥ start) |
| `language` | `language` | `'ne'` | `'en'`, `'ne'` or `'hi'` |
| `devanagariDigits` | `devanagari-digits` | `true` for ne/hi, `false` for en | Digits in the grid, title and field |
| `firstDayOfWeek` | `first-day-of-week` | `0` (Sunday) | 0–6 |
| `weekendDays` | `weekend-days` | `[6]` | Days coloured as holidays; attribute `"6"` or `"0,6"` |
| `minDate`, `maxDate` | `min-date`, `max-date` | library MIN/MAX (BS 1000–5001) | Limits; navigation stops there |
| `isDateDisabled` | – | `null` | `(date: NepaliDate) => boolean` |
| `dayDecorator` | – | `null` | `(date) => ({ label?, dotColor?, cssClass?, style?, tooltip? }) \| null` |
| `showAdDates` | `show-ad-dates` | `false` | AD day numbers in cells and AD months in the title ("Apr–May 2025") |
| `showOtherMonths` | `show-other-months` | `true` | Show (and allow) days of the previous/next month |
| `showTodayButton` | `show-today-button` | `true` | Footer button |
| `showClearButton` | `show-clear-button` | `false` | Footer button |
| `showConfirmButtons` | `show-confirm-buttons` | `false` | Popup: Cancel / OK; the value changes only on OK |
| `displayFormat` | `display-format` | `'d MMMM yyyy'` | Library pattern for the field (`yyyy yy MMMM MM M dd d EEEE EEE`) |
| `placeholder` | `placeholder` | per language | Field placeholder |
| `disabled` | `disabled` | `false` | |
| `readOnly` | `readonly` | `false` | Can navigate, cannot change |
| `required` | `required` | `false` | Form validation |
| `popup` | `popup` | `false` | Text field with a popup calendar |
| `theme` | `theme` | `'light'` | `'light'`, `'dark'` or `'auto'` (follows `prefers-color-scheme`) |
| `customTheme` | – | `null` | Theme values, e.g. `{ primaryColor: '#0b7a4b', cellSize: 44 }` (see below) |
| `today` | `today` | today in Nepal | The day marked as today (tests, other time zones) |
| `name` | `name` | | Form field name |

Read-only and methods: `open` (popup state, settable), `viewMonth` (`{year, month}` shown), `valueAsString`,
`form`, `validity`, `validationMessage`, `checkValidity()`, `reportValidity()`, `show()`, `hide()`, `toggle()`,
`goToMonth(year, month)`.

Getters return the effective value (e.g. `minDate` returns the library minimum when none is set).

### Events

All are `CustomEvent`s that bubble; the values are `NepaliDate`s.

| Event | `detail` | When |
|---|---|---|
| `change` | `{ value, iso, ad }` | Single mode: the user chose, typed or cleared a date |
| `rangechange` | `{ start, end, startIso, endIso, complete }` | Range mode: the range changed (inline: after each pick; popup: when complete) |
| `monthchange` | `{ year, month }` | The month shown changed |
| `open` / `close` | `{}` | Popup opened / closed |

Setting properties from code does not fire events.

### Typing in the field

The field accepts `yyyy-MM-dd`, `yyyy/MM/dd`, `yyyy.MM.dd`, ASCII or Devanagari digits, and month names in
English, Nepali or Hindi (`5 Jestha 2082`, `१ वैशाख २०८२`, `Shrawan 3, 2082`). A range is typed as
`2082-01-05 – 2082-01-10` (also `-`, `to`, `देखि`, `से`). Text is applied on Enter or when the field loses focus;
invalid text is marked `aria-invalid` and makes the form invalid until corrected.

## Theming

Set CSS custom properties on the element (or any ancestor):

```css
nepali-date-picker {
  --np-primary: #0b7a4b;        /* selection, today ring, buttons */
  --np-on-primary: #fff;        /* text on the selection */
  --np-bg: #fff;                /* calendar background */
  --np-surface: #eefaf4;        /* header */
  --np-text: #1c2230;
  --np-muted: #7c8598;          /* other months, AD numbers */
  --np-weekend: #c8102e;        /* weekend days */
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

Or from script: `picker.customTheme = { primaryColor: '#0b7a4b', rangeColor: '#d4f1e3', cellSize: 44 }`
(keys: `primaryColor onPrimaryColor backgroundColor surfaceColor textColor mutedTextColor weekendColor
disabledColor rangeColor todayBorderColor borderColor borderRadius cellSize fontFamily fontSize shadow`).

Presets: `theme="dark"`, or `theme="auto"` to follow the system setting. Your `--np-*` values win over both.

Every element has a part name for `::part()`:

| Part | Element |
|---|---|
| `root`, `calendar` | wrapper, calendar box |
| `field`, `input`, `toggle`, `popup` | popup mode: field, text input, calendar button, popup |
| `header`, `title`, `title-text`, `ad-title` | header, title button (opens month/year grids), AD months |
| `nav-button`, `prev-button`, `next-button` | arrows |
| `grid`, `weekdays`, `weekday`, `weekday-weekend`, `row` | day grid |
| `day` + `day-selected`, `day-today`, `day-in-range`, `day-range-start`, `day-range-end`, `day-disabled`, `day-weekend`, `day-other-month`, `day-focused`, `day-hidden` | day cells and their states |
| `day-number`, `day-ad`, `day-label`, `day-dot` | inside a day |
| `month-grid`, `month`, `month-selected`, `month-current` | month chooser |
| `year-grid`, `year`, `year-selected`, `year-current` | year chooser |
| `footer`, `button`, `today-button`, `clear-button`, `cancel-button`, `ok-button` | footer |

A `cssClass` returned by `dayDecorator` is also added as a part name:

```css
nepali-date-picker::part(day-weekend) { font-weight: 700; }
nepali-date-picker::part(holiday) { background: #fff3cd; }
```

## Keyboard and accessibility

| Key | Action |
|---|---|
| Arrow keys | Previous/next day, previous/next week |
| PageUp / PageDown | Previous/next month (Shift: year) |
| Home / End | Start / end of the week (follows `firstDayOfWeek`) |
| Enter / Space | Choose the focused day |
| Escape | Back from the month/year grid; close the popup |
| ArrowDown in the field | Open the popup |

The day grid has `role="grid"` with rows, column headers (full weekday names) and grid cells; one cell is in the tab
order (roving tabindex). Each day's accessible name reads like "Monday, 1 Baisakh 2082" (or "सोमबार, १ वैशाख २०८२"),
with today, range ends, decorations and unavailability added. Selected days have `aria-selected="true"`, today
`aria-current="date"`, unavailable days `aria-disabled="true"`. The month title is announced through a polite live
region. The field is a `combobox` controlling a `dialog`.

## The shared core

All calendar logic (grid building, limits, range rules, keyboard moves, typed-input parsing, labels in three
languages, theme variables, popup placement) is in `@ionepal/nepali-date-picker/core`, free of DOM and framework
code. It is what this element and the Angular components render from:

```js
import { resolveOptions, buildMonth, parseDate } from '@ionepal/nepali-date-picker/core';
const o = resolveOptions({ language: 'en', firstDayOfWeek: 1 });
const month = buildMonth(2082, 1, o, { value: parseDate('2082-01-15') }); // 6 x 7 cells with labels and states
```

## Tests

Browser tests (no test framework download) are in `test/picker.test.html` with a tiny in-page runner. Run them
headless with an installed Chrome (Node 22+):

```sh
node test/run-chrome.mjs                    # serves ../ on 127.0.0.1, prints PASS/FAIL, exit code 1 on failure
node test/run-chrome.mjs --file             # over file:// instead
node test/run-chrome.mjs --chrome /usr/bin/google-chrome --no-sandbox   # CI containers
```

The test page uses an import map pointing `@ionepal/nepali-date` at `../../js/src/index.mjs` (this repository's
layout); the demo (`demo/index.html`) does the same.

## License

Free to use; modified copies may not be published. See [LICENSE](LICENSE).
