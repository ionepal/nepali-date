// ionepal Nepali Date Picker: framework-free core.
// All calendar logic of the pickers lives here (options, month grid, month/year grids, range rules, keyboard
// moves, typed-input parsing, labels in en/ne/hi, theme variables, popup placement). The Web Component
// <nepali-date-picker> and the Angular components (@ionepal/ngx-nepali-date-picker) both render from it, so
// the two look and behave alike and the browser tests of the Web Component cover this logic for both.
// No DOM access here. Free to use; modified copies may not be published (see LICENSE).

import {
  NepaliDate, MONTH_NAMES, WEEKDAY_NAMES, WEEKDAY_SHORT_NAMES, toDevanagari, toAsciiDigits, FIRST_YEAR, LAST_YEAR,
} from '@ionepal/nepali-date';

export const LANGUAGES = Object.freeze(['en', 'ne', 'hi']);

/** Texts of the pickers (buttons, placeholders, accessible names) in English, Nepali and Hindi. */
export const STRINGS = Object.freeze({
  en: Object.freeze({
    today: 'Today', clear: 'Clear', cancel: 'Cancel', ok: 'OK',
    placeholder: 'Select date', placeholderRange: 'Select date range',
    previousMonth: 'Previous month', nextMonth: 'Next month',
    previousYear: 'Previous year', nextYear: 'Next year',
    previousYears: 'Previous years', nextYears: 'Next years',
    chooseMonth: 'Choose month', chooseYear: 'Choose year',
    calendar: 'Calendar', openCalendar: 'Open calendar', chooseDate: 'Choose date', chooseRange: 'Choose date range',
    selected: 'selected', rangeStart: 'start of range', rangeEnd: 'end of range', unavailable: 'unavailable',
    invalidDate: 'Enter a valid date, for example 2082-01-15', outOfRange: 'This date cannot be chosen',
    required: 'Please choose a date', to: 'to',
  }),
  ne: Object.freeze({
    today: 'आज', clear: 'हटाउनुहोस्', cancel: 'रद्द गर्नुहोस्', ok: 'ठीक छ',
    placeholder: 'मिति छान्नुहोस्', placeholderRange: 'मिति अवधि छान्नुहोस्',
    previousMonth: 'अघिल्लो महिना', nextMonth: 'अर्को महिना',
    previousYear: 'अघिल्लो वर्ष', nextYear: 'अर्को वर्ष',
    previousYears: 'अघिल्ला वर्षहरू', nextYears: 'अर्का वर्षहरू',
    chooseMonth: 'महिना छान्नुहोस्', chooseYear: 'वर्ष छान्नुहोस्',
    calendar: 'पात्रो', openCalendar: 'पात्रो खोल्नुहोस्', chooseDate: 'मिति छान्नुहोस्', chooseRange: 'मिति अवधि छान्नुहोस्',
    selected: 'छानिएको', rangeStart: 'अवधिको सुरु', rangeEnd: 'अवधिको अन्त्य', unavailable: 'उपलब्ध छैन',
    invalidDate: 'सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५', outOfRange: 'यो मिति छान्न मिल्दैन',
    required: 'कृपया मिति छान्नुहोस्', to: 'देखि',
  }),
  hi: Object.freeze({
    today: 'आज', clear: 'साफ़ करें', cancel: 'रद्द करें', ok: 'ठीक है',
    placeholder: 'तारीख चुनें', placeholderRange: 'तारीख सीमा चुनें',
    previousMonth: 'पिछला महीना', nextMonth: 'अगला महीना',
    previousYear: 'पिछला वर्ष', nextYear: 'अगला वर्ष',
    previousYears: 'पिछले वर्ष', nextYears: 'अगले वर्ष',
    chooseMonth: 'महीना चुनें', chooseYear: 'वर्ष चुनें',
    calendar: 'कैलेंडर', openCalendar: 'कैलेंडर खोलें', chooseDate: 'तारीख चुनें', chooseRange: 'तारीख सीमा चुनें',
    selected: 'चयनित', rangeStart: 'सीमा की शुरुआत', rangeEnd: 'सीमा का अंत', unavailable: 'उपलब्ध नहीं',
    invalidDate: 'सही तारीख लिखें, जैसे २०८२-०१-१५', outOfRange: 'यह तारीख नहीं चुनी जा सकती',
    required: 'कृपया तारीख चुनें', to: 'से',
  }),
});

/** AD month names used in the title when showAdDates is on. */
export const AD_MONTH_NAMES = Object.freeze({
  en: Object.freeze(['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']),
  ne: Object.freeze(['जनवरी', 'फेब्रुअरी', 'मार्च', 'अप्रिल', 'मे', 'जुन', 'जुलाई', 'अगस्ट', 'सेप्टेम्बर', 'अक्टोबर', 'नोभेम्बर', 'डिसेम्बर']),
  hi: Object.freeze(['जनवरी', 'फ़रवरी', 'मार्च', 'अप्रैल', 'मई', 'जून', 'जुलाई', 'अगस्त', 'सितंबर', 'अक्टूबर', 'नवंबर', 'दिसंबर']),
});

/** Default value of every setting (PICKER-SPEC.md §3). minDate/maxDate null mean the library MIN/MAX. */
export const DEFAULTS = Object.freeze({
  mode: 'single',
  language: 'ne',
  devanagariDigits: null, // null = true for ne/hi, false for en
  firstDayOfWeek: 0,
  weekendDays: Object.freeze([6]),
  minDate: null,
  maxDate: null,
  isDateDisabled: null,
  dayDecorator: null,
  showAdDates: false,
  showOtherMonths: true,
  showTodayButton: true,
  showClearButton: false,
  showConfirmButtons: false,
  displayFormat: 'd MMMM yyyy',
  placeholder: null,
  disabled: false,
  readOnly: false,
  theme: 'light',
  today: null, // null = NepaliDate.today() (Nepal time)
});

/** Theme setting name -> CSS custom property. */
export const THEME_VARIABLES = Object.freeze({
  primaryColor: '--np-primary',
  onPrimaryColor: '--np-on-primary',
  backgroundColor: '--np-bg',
  surfaceColor: '--np-surface',
  textColor: '--np-text',
  mutedTextColor: '--np-muted',
  weekendColor: '--np-weekend',
  disabledColor: '--np-disabled',
  rangeColor: '--np-range',
  todayBorderColor: '--np-today-border',
  borderColor: '--np-border',
  borderRadius: '--np-radius',
  cellSize: '--np-cell-size',
  fontFamily: '--np-font-family',
  fontSize: '--np-font-size',
  shadow: '--np-shadow',
  elevation: '--np-shadow',
});
const PIXEL_SETTINGS = new Set(['borderRadius', 'cellSize', 'fontSize']);

/** Years shown on one page of the year grid. */
export const YEAR_PAGE_SIZE = 20;

const mod = (a, b) => ((a % b) + b) % b;
const isLang = (l) => l === 'en' || l === 'ne' || l === 'hi';

// ---------------------------------------------------------------- values

/** A NepaliDate from a NepaliDate, an ISO/Devanagari text or a {year, month, day} object; null when empty or invalid. */
export function toNepaliDate(value) {
  if (value === null || value === undefined || value === '') return null;
  if (value instanceof NepaliDate) return value;
  if (typeof value === 'string') return parseDate(value);
  if (typeof value === 'object' && Number.isInteger(value.year) && Number.isInteger(value.month) && Number.isInteger(value.day)) {
    return NepaliDate.isValid(value.year, value.month, value.day) ? NepaliDate.of(value.year, value.month, value.day) : null;
  }
  return null;
}

export const sameDay = (a, b) => (a == null || b == null ? a == b : a.toJdn() === b.toJdn()); // eslint-disable-line eqeqeq

function fromJdnOrNull(jdn) {
  try { return NepaliDate.fromJdn(jdn); } catch { return null; }
}

/** Boolean from an attribute-like value: absent (null/undefined) gives the default; "", "true", true give true. */
export function toBool(value, fallback) {
  if (value === null || value === undefined) return fallback;
  if (typeof value === 'boolean') return value;
  const t = String(value).trim().toLowerCase();
  return !(t === 'false' || t === '0' || t === 'no' || t === 'off');
}

/** Weekday list from an array or a text such as "6" or "0,6"; invalid entries are dropped. */
export function toWeekdays(value, fallback = DEFAULTS.weekendDays) {
  if (value === null || value === undefined) return fallback;
  const list = Array.isArray(value) ? value : String(value).split(/[\s,]+/).filter(Boolean);
  const out = [];
  for (const v of list) { const n = Number(v); if (Number.isInteger(n) && n >= 0 && n <= 6 && !out.includes(n)) out.push(n); }
  return out;
}

/**
 * Complete, checked settings from partial ones. Every picker calls this; the result has
 * language, useDevanagari, firstDayOfWeek, weekendDays, min, max, today and every other setting.
 */
export function resolveOptions(partial = {}) {
  const o = { ...DEFAULTS };
  for (const k of Object.keys(partial)) if (partial[k] !== undefined) o[k] = partial[k];
  o.mode = o.mode === 'range' ? 'range' : 'single';
  o.language = isLang(o.language) ? o.language : DEFAULTS.language;
  o.useDevanagari = o.devanagariDigits === null || o.devanagariDigits === undefined || o.devanagariDigits === ''
    ? o.language !== 'en' : toBool(o.devanagariDigits, o.language !== 'en');
  const f = Number(o.firstDayOfWeek);
  o.firstDayOfWeek = Number.isInteger(f) && f >= 0 && f <= 6 ? f : 0;
  o.weekendDays = toWeekdays(o.weekendDays);
  o.min = toNepaliDate(o.minDate) || NepaliDate.MIN;
  o.max = toNepaliDate(o.maxDate) || NepaliDate.MAX;
  if (o.max.isBefore(o.min)) { const t = o.min; o.min = o.max; o.max = t; }
  o.today = toNepaliDate(o.today) || NepaliDate.today();
  o.isDateDisabled = typeof o.isDateDisabled === 'function' ? o.isDateDisabled : null;
  o.dayDecorator = typeof o.dayDecorator === 'function' ? o.dayDecorator : null;
  for (const k of ['showAdDates', 'showOtherMonths', 'showTodayButton', 'showClearButton', 'showConfirmButtons', 'disabled', 'readOnly']) {
    o[k] = toBool(o[k], DEFAULTS[k]);
  }
  o.displayFormat = typeof o.displayFormat === 'string' && o.displayFormat ? o.displayFormat : DEFAULTS.displayFormat;
  o.theme = o.theme === 'dark' || o.theme === 'auto' ? o.theme : 'light';
  o.strings = STRINGS[o.language];
  return o;
}

// ---------------------------------------------------------------- text

/** Digits of a text in the picker's digit style. */
export const localDigits = (text, o) => (o.useDevanagari ? toDevanagari(String(text)) : toAsciiDigits(String(text)));

/** A date written with a library pattern, in the picker's language and digits. */
export function formatDate(date, pattern, o) {
  if (!date) return '';
  let text;
  try { text = date.format(pattern || o.displayFormat, o.language); } catch { text = date.toString(); }
  return localDigits(text, o);
}

/** Text of a range for the field: "start – end" (end may be missing while choosing). */
export function formatRange(start, end, o) {
  if (!start && !end) return '';
  return `${start ? formatDate(start, o.displayFormat, o) : ''} – ${end ? formatDate(end, o.displayFormat, o) : ''}`.trim();
}

/** Accessible name of a day, e.g. "Monday, 1 Baisakh 2082". */
export function dayName(date, o) {
  return localDigits(`${WEEKDAY_NAMES[o.language][date.weekday]}, ${date.day} ${MONTH_NAMES[o.language][date.month - 1]} ${date.year}`, o);
}

/** Title of a month view, e.g. "Baisakh 2082". */
export const monthTitle = (year, month, o) => `${MONTH_NAMES[o.language][month - 1]} ${localDigits(year, o)}`;

/** AD months covered by a BS month, e.g. "Apr–May 2025" (or "Dec 2025–Jan 2026"). */
export function adMonthsTitle(year, month, o) {
  const first = NepaliDate.of(year, month, 1);
  const a = first.toAd(), b = first.lastDayOfMonth().toAd();
  const n = AD_MONTH_NAMES[o.language];
  const text = a.year === b.year
    ? (a.month === b.month ? `${n[a.month - 1]} ${a.year}` : `${n[a.month - 1]}–${n[b.month - 1]} ${a.year}`)
    : `${n[a.month - 1]} ${a.year}–${n[b.month - 1]} ${b.year}`;
  return localDigits(text, o);
}

// ---------------------------------------------------------------- limits

export const isOutOfLimits = (date, o) => date.isBefore(o.min) || date.isAfter(o.max);

/** True if the day cannot be chosen: outside min/max or rejected by isDateDisabled. */
export function isDisabled(date, o) {
  if (!date || isOutOfLimits(date, o)) return true;
  if (o.isDateDisabled) { try { return !!o.isDateDisabled(date); } catch { return true; } }
  return false;
}

export const clamp = (date, o) => (date.isBefore(o.min) ? o.min : date.isAfter(o.max) ? o.max : date);

/** {year, month} moved by delta months, or null outside the library years. */
export function shiftMonth(year, month, delta) {
  const total = year * 12 + (month - 1) + delta;
  const y = Math.floor(total / 12), m = mod(total, 12) + 1;
  return y < FIRST_YEAR || y > LAST_YEAR ? null : { year: y, month: m };
}

/** True if any day of the month lies within [min, max]. */
export function isMonthInLimits(year, month, o) {
  if (year < FIRST_YEAR || year > LAST_YEAR) return false;
  const first = NepaliDate.of(year, month, 1);
  return !first.isAfter(o.max) && !first.lastDayOfMonth().isBefore(o.min);
}

/** True if navigation by delta months from the shown month is allowed. */
export function canShiftMonth(year, month, delta, o) {
  const t = shiftMonth(year, month, delta);
  return !!t && isMonthInLimits(t.year, t.month, o);
}

/** Month to show first: the value's month, else today's clamped to [min, max] (PICKER-SPEC §5). */
export function initialView(o, value) {
  const d = value || clamp(o.today, o);
  return { year: d.year, month: d.month };
}

/** The date that gets keyboard focus when a month is shown. */
export function initialFocus(year, month, o, preferred) {
  if (preferred && preferred.year === year && preferred.month === month) return preferred;
  if (o.today.year === year && o.today.month === month) return clamp(o.today, o);
  return clamp(NepaliDate.of(year, month, 1), o);
}

// ---------------------------------------------------------------- views

function safeDecoration(date, o) {
  if (!o.dayDecorator) return null;
  try {
    const d = o.dayDecorator(date);
    return d && typeof d === 'object' ? d : null;
  } catch { return null; }
}

/** Space separated, safe tokens of a cssClass setting (used as class and ::part names). */
export function classTokens(value) {
  if (!value) return [];
  return String(value).split(/\s+/).filter((t) => /^[A-Za-z_][\w-]*$/.test(t));
}

/**
 * The weekday header: 7 entries starting at firstDayOfWeek, with short and long names.
 */
export function buildWeekdays(o) {
  const out = [];
  for (let i = 0; i < 7; i++) {
    const wd = (o.firstDayOfWeek + i) % 7;
    out.push({ weekday: wd, short: WEEKDAY_SHORT_NAMES[o.language][wd], long: WEEKDAY_NAMES[o.language][wd], weekend: o.weekendDays.includes(wd) });
  }
  return out;
}

/**
 * A 6 x 7 month view. sel = { value, rangeStart, rangeEnd, focus }.
 * Each cell: { date, iso, key, label, adLabel, ariaLabel, inMonth, hidden, today, selected, rangeStart, rangeEnd,
 * inRange, disabled, weekend, focused, decoration, parts[], classes[] }. Cells outside the library range have date null.
 */
export function buildMonth(year, month, o, sel = {}) {
  const first = NepaliDate.of(year, month, 1);
  const offset = mod(first.weekday - o.firstDayOfWeek, 7);
  const startJdn = first.toJdn() - offset;
  const range = o.mode === 'range';
  const rs = range ? sel.rangeStart || null : null;
  const re = range ? sel.rangeEnd || null : null;
  const value = range ? null : sel.value || null;
  const weeks = [];
  for (let r = 0; r < 6; r++) {
    const row = [];
    for (let c = 0; c < 7; c++) {
      const jdn = startJdn + r * 7 + c;
      const date = fromJdnOrNull(jdn);
      if (!date) {
        row.push({ date: null, iso: '', key: `x${jdn}`, label: '', adLabel: '', ariaLabel: '', inMonth: false, hidden: true, today: false, selected: false, rangeStart: false, rangeEnd: false, inRange: false, disabled: true, weekend: false, focused: false, decoration: null, parts: ['day', 'day-hidden'], classes: ['np-day', 'np-hidden'] });
        continue;
      }
      const inMonth = date.year === year && date.month === month;
      const hidden = !inMonth && !o.showOtherMonths;
      const isStart = !!rs && sameDay(date, rs);
      const isEnd = !!re && sameDay(date, re);
      const inRange = !!rs && !!re && !date.isBefore(rs) && !date.isAfter(re);
      const selected = range ? isStart || isEnd : !!value && sameDay(date, value);
      const today = sameDay(date, o.today);
      const weekend = o.weekendDays.includes(date.weekday);
      const disabled = hidden || isDisabled(date, o);
      const focused = !hidden && !!sel.focus && sameDay(date, sel.focus);
      const decoration = hidden ? null : safeDecoration(date, o);
      const extra = decoration ? classTokens(decoration.cssClass) : [];
      const parts = ['day'];
      const classes = ['np-day'];
      const flag = (on, name) => { if (on) { parts.push(`day-${name}`); classes.push(`np-${name}`); } };
      flag(!inMonth, 'other-month'); flag(hidden, 'hidden'); flag(today, 'today'); flag(selected, 'selected');
      flag(inRange, 'in-range'); flag(isStart, 'range-start'); flag(isEnd, 'range-end');
      flag(disabled, 'disabled'); flag(weekend, 'weekend'); flag(focused, 'focused');
      for (const t of extra) { parts.push(t); classes.push(t); }
      let ariaLabel = dayName(date, o);
      if (today) ariaLabel += `, ${o.strings.today}`;
      if (isStart) ariaLabel += `, ${o.strings.rangeStart}`;
      if (isEnd) ariaLabel += `, ${o.strings.rangeEnd}`;
      if (decoration && decoration.tooltip) ariaLabel += `, ${decoration.tooltip}`;
      if (disabled && !hidden) ariaLabel += `, ${o.strings.unavailable}`;
      row.push({
        date, iso: date.toString(), key: date.toString(),
        label: hidden ? '' : localDigits(date.day, o),
        adLabel: hidden || !o.showAdDates ? '' : localDigits(date.toAd().day, o),
        ariaLabel, inMonth, hidden, today, selected, rangeStart: isStart, rangeEnd: isEnd, inRange, disabled, weekend, focused,
        decoration, parts, classes,
      });
    }
    weeks.push(row);
  }
  return {
    year, month,
    title: monthTitle(year, month, o),
    adTitle: o.showAdDates ? adMonthsTitle(year, month, o) : '',
    weekdays: buildWeekdays(o),
    weeks,
    canPrev: canShiftMonth(year, month, -1, o),
    canNext: canShiftMonth(year, month, 1, o),
  };
}

/** The 12-month grid of a year: { month, label, disabled, selected, current }. */
export function buildMonths(year, o, sel = {}, viewMonth = 0) {
  const chosen = o.mode === 'range' ? sel.rangeStart : sel.value;
  const out = [];
  for (let m = 1; m <= 12; m++) {
    out.push({
      month: m, label: MONTH_NAMES[o.language][m - 1], disabled: !isMonthInLimits(year, m, o),
      selected: !!chosen && chosen.year === year && chosen.month === m, current: m === viewMonth,
    });
  }
  return { year, title: localDigits(year, o), months: out, canPrev: year - 1 >= Math.max(FIRST_YEAR, o.min.year), canNext: year + 1 <= Math.min(LAST_YEAR, o.max.year) };
}

/** First year of the year-grid page that contains year. */
export const yearPageStart = (year) => year - mod(year, YEAR_PAGE_SIZE);

/** One page of the year grid: { year, label, disabled, selected, current }. */
export function buildYears(pageStart, o, sel = {}, viewYear = 0) {
  const chosen = o.mode === 'range' ? sel.rangeStart : sel.value;
  const lo = Math.max(FIRST_YEAR, o.min.year), hi = Math.min(LAST_YEAR, o.max.year);
  const years = [];
  for (let y = pageStart; y < pageStart + YEAR_PAGE_SIZE; y++) {
    if (y < FIRST_YEAR || y > LAST_YEAR) continue;
    years.push({ year: y, label: localDigits(y, o), disabled: y < lo || y > hi, selected: !!chosen && chosen.year === y, current: y === viewYear });
  }
  const last = pageStart + YEAR_PAGE_SIZE - 1;
  return {
    pageStart,
    title: `${localDigits(Math.max(pageStart, FIRST_YEAR), o)}–${localDigits(Math.min(last, LAST_YEAR), o)}`,
    years,
    canPrev: pageStart > lo,
    canNext: last < hi,
  };
}

// ---------------------------------------------------------------- selection

/**
 * Range selection (PICKER-SPEC §5): first pick sets the start, the second the end (swapped if before the
 * start), a third starts a new range. Returns { start, end, complete }.
 */
export function rangePick(start, end, date) {
  if (!start || end) return { start: date, end: null, complete: false };
  if (date.isBefore(start)) return { start: date, end: start, complete: true };
  return { start, end: date, complete: true };
}

/** Start and end in order (end ≥ start). */
export function orderRange(start, end) {
  if (start && end && end.isBefore(start)) return { start: end, end: start };
  return { start: start || null, end: end || null };
}

/** Value submitted with a form: ISO yyyy-MM-dd, or "start/end" in range mode (null while incomplete or empty). */
export function formValue(o, value, start, end) {
  if (o.mode === 'range') return start && end ? `${start.toString()}/${end.toString()}` : null;
  return value ? value.toString() : null;
}

// ---------------------------------------------------------------- keyboard

/**
 * The date keyboard focus moves to (PICKER-SPEC §5): arrows a day/week, PageUp/PageDown a month,
 * Shift+PageUp/PageDown a year, Home/End start/end of the week. Clamped to [min, max]. null for other keys.
 */
export function keyMove(date, key, shiftKey, o) {
  let next;
  try {
    switch (key) {
      case 'ArrowLeft': next = date.plusDays(-1); break;
      case 'ArrowRight': next = date.plusDays(1); break;
      case 'ArrowUp': next = date.plusDays(-7); break;
      case 'ArrowDown': next = date.plusDays(7); break;
      case 'PageUp': next = shiftKey ? date.plusYears(-1) : date.plusMonths(-1); break;
      case 'PageDown': next = shiftKey ? date.plusYears(1) : date.plusMonths(1); break;
      case 'Home': next = date.plusDays(-mod(date.weekday - o.firstDayOfWeek, 7)); break;
      case 'End': next = date.plusDays(6 - mod(date.weekday - o.firstDayOfWeek, 7)); break;
      default: return null;
    }
  } catch {
    next = key === 'ArrowLeft' || key === 'ArrowUp' || key === 'PageUp' || key === 'Home' ? NepaliDate.MIN : NepaliDate.MAX;
  }
  return clamp(next, o);
}

/** Index moved by an arrow key in a grid of count items with cols columns; null for other keys. */
export function gridKeyMove(index, key, cols, count) {
  let n;
  switch (key) {
    case 'ArrowLeft': n = index - 1; break;
    case 'ArrowRight': n = index + 1; break;
    case 'ArrowUp': n = index - cols; break;
    case 'ArrowDown': n = index + cols; break;
    case 'Home': n = 0; break;
    case 'End': n = count - 1; break;
    default: return null;
  }
  return Math.max(0, Math.min(count - 1, n));
}

// ---------------------------------------------------------------- typed input

const MONTH_ALIASES = (() => {
  const map = new Map();
  const add = (name, m) => map.set(name.toLowerCase().replace(/[\s.]/g, ''), m);
  for (const lang of LANGUAGES) MONTH_NAMES[lang].forEach((n, i) => add(n, i + 1));
  const extra = [
    ['baishakh', 1], ['baisakh', 1], ['vaisakh', 1], ['vaishakh', 1], ['bais', 1],
    ['jeth', 2], ['jestha', 2], ['jyestha', 2],
    ['asar', 3], ['asadh', 3], ['ashadh', 3], ['ashar', 3],
    ['shrawan', 4],['saun', 4], ['sawan', 4], ['srawan', 4], ['shravan', 4],
    ['bhadra', 5], ['bhadau', 5], ['bhado', 5],
    ['asoj', 6], ['ashwin', 6], ['aswin', 6], ['ashoj', 6],
    ['kartik', 7], ['kattik', 7], ['kartika', 7],
    ['mangsir', 8], ['mansir', 8], ['marga', 8], ['margashirsha', 8],
    ['poush', 9], ['pus', 9], ['paush', 9], ['push', 9],
    ['magh', 10], ['falgun', 11], ['fagun', 11], ['phalgun', 11], ['chaitra', 12], ['chait', 12], ['chaita', 12],
    ['कार्तिक', 7], ['कात्तिक', 7], ['श्रावण', 4], ['भाद्र', 5], ['आश्विन', 6], ['मार्ग', 8], ['पौष', 9], ['फाल्गुन', 11], ['चैत्र', 12], ['ज्येष्ठ', 2], ['आषाढ', 3],
  ];
  for (const [n, m] of extra) add(n, m);
  return map;
})();

/**
 * A date from typed text: yyyy-MM-dd, yyyy/MM/dd, yyyy.MM.dd, "d MMMM yyyy" or "MMMM d, yyyy" with a month
 * name in English, Nepali or Hindi; ASCII or Devanagari digits. null if it is not a valid BS date.
 */
export function parseDate(text) {
  if (text === null || text === undefined) return null;
  const t = toAsciiDigits(String(text)).trim();
  if (!t) return null;
  try { return NepaliDate.parse(t); } catch { /* try the named forms */ }
  let m = /^(\d{1,2})\s+([^\s\d,]+)\s*,?\s+(\d{4})$/u.exec(t);
  let day, name, year;
  if (m) { day = +m[1]; name = m[2]; year = +m[3]; } else {
    m = /^([^\s\d,]+)\s+(\d{1,2})\s*,?\s+(\d{4})$/u.exec(t);
    if (!m) return null;
    name = m[1]; day = +m[2]; year = +m[3];
  }
  const month = MONTH_ALIASES.get(name.toLowerCase().replace(/[\s.]/g, ''));
  if (!month || !NepaliDate.isValid(year, month, day)) return null;
  return NepaliDate.of(year, month, day);
}

/** A range from typed text "start – end" (also "-", "to", "देखि", "से" or ISO "start/end"); ordered; null if invalid. */
export function parseRange(text) {
  if (text === null || text === undefined) return null;
  const t = toAsciiDigits(String(text)).trim();
  if (!t) return null;
  let parts = /^(\d{4}-\d{1,2}-\d{1,2})\s*\/\s*(\d{4}-\d{1,2}-\d{1,2})$/.exec(t);
  parts = parts ? [parts[1], parts[2]] : t.split(/\s+(?:–|—|-|to|देखि|से|तक|सम्म)\s+/i);
  if (parts.length !== 2) return null;
  const a = parseDate(parts[0]), b = parseDate(parts[1].replace(/\s+(?:सम्म|तक)$/, ''));
  if (!a || !b) return null;
  return orderRange(a, b);
}

/** Result of committing typed text: { ok, value?, start?, end?, error? }; error is 'invalid' or 'disabled'. */
export function commitText(text, o) {
  const t = String(text || '').trim();
  if (!t) return o.mode === 'range' ? { ok: true, start: null, end: null } : { ok: true, value: null };
  if (o.mode === 'range') {
    const r = parseRange(t);
    if (!r) return { ok: false, error: 'invalid' };
    if (isDisabled(r.start, o) || isDisabled(r.end, o)) return { ok: false, error: 'disabled' };
    return { ok: true, start: r.start, end: r.end };
  }
  const d = parseDate(t);
  if (!d) return { ok: false, error: 'invalid' };
  if (isDisabled(d, o)) return { ok: false, error: 'disabled' };
  return { ok: true, value: d };
}

// ---------------------------------------------------------------- theme and popup

/** [cssVariable, value] pairs for a theme object such as { primaryColor: '#0a7', cellSize: 44 }. */
export function themeVariables(theme) {
  const out = [];
  if (!theme || typeof theme !== 'object') return out;
  for (const k of Object.keys(theme)) {
    const name = THEME_VARIABLES[k];
    const v = theme[k];
    if (!name || v === null || v === undefined || v === '') continue;
    out.push([name, typeof v === 'number' && PIXEL_SETTINGS.has(k) ? `${v}px` : String(v)]);
  }
  return out;
}

/**
 * Where to put the popup: below the field if it fits, else above if more room there; left edge kept on screen.
 * anchor/popup: {left, top, bottom, width, height} rectangles (viewport coordinates); viewport {width, height}.
 * Returns { placement: 'bottom' | 'top', left } with left relative to the anchor.
 */
export function popupPlacement(anchor, popup, viewport, gap = 4) {
  const below = viewport.height - anchor.bottom - gap;
  const above = anchor.top - gap;
  const placement = popup.height <= below || below >= above ? 'bottom' : 'top';
  let left = 0;
  const overflowRight = anchor.left + popup.width - viewport.width + 8;
  if (overflowRight > 0) left = -Math.min(overflowRight, Math.max(0, anchor.left - 8));
  return { placement, left };
}

export { NepaliDate };
