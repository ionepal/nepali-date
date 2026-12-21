// Browser tests of <nepali-date-picker> and of the shared core (core.mjs), per PICKER-SPEC.md §6.
import { NepaliDate, WEEKDAY_NAMES } from '@ionepal/nepali-date';
import '../src/index.mjs';
import * as core from '../src/core.mjs';
import { test, ok, eq, run } from './runner.mjs';

const TODAY = '2082-01-10';
const sandbox = () => document.getElementById('sandbox');
function make(attrs = {}, props = {}, parent = sandbox()) {
  const e = document.createElement('nepali-date-picker');
  e.setAttribute('today', TODAY);
  for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
  Object.assign(e, props);
  parent.append(e);
  return e;
}
const $ = (e, sel) => e.shadowRoot.querySelector(sel);
const $$ = (e, sel) => [...e.shadowRoot.querySelectorAll(sel)];
const cell = (e, iso) => $(e, `.np-day[data-iso="${iso}"]`);
const title = (e) => $(e, '.np-title-text').textContent;
const key = (target, k, shiftKey = false) => target.dispatchEvent(new KeyboardEvent('keydown', { key: k, shiftKey, bubbles: true, composed: true, cancelable: true }));
const active = (e) => e.shadowRoot.activeElement;
const D = (s) => NepaliDate.parse(s);
const mod = (a, b) => ((a % b) + b) % b;
function events(e, type) { const list = []; e.addEventListener(type, (ev) => list.push(ev.detail)); return list; }

// ------------------------------------------------------------------ grid
test('library fact: 1 Baisakh 2082 is a Monday', () => { eq(D('2082-01-01').weekday, 1); });

for (let fdow = 0; fdow <= 6; fdow++) {
  test(`grid of 2082 Baisakh with firstDayOfWeek=${fdow}`, () => {
    const m = core.buildMonth(2082, 1, core.resolveOptions({ firstDayOfWeek: fdow, language: 'en', today: TODAY }));
    eq(m.weeks.length, 6, 'rows');
    const col = mod(1 - fdow, 7);
    eq(m.weeks[0][col].iso, '2082-01-01', 'core column of day 1');
    eq(m.weekdays[0].weekday, fdow, 'first header');
    const e = make({ 'first-day-of-week': String(fdow), language: 'en', value: '2082-01-05' });
    const rows = $$(e, '.np-grid [role="row"]');
    eq(rows.length, 7, 'header + 6 weeks');
    const firstWeek = [...rows[1].children];
    eq(firstWeek.length, 7);
    eq(firstWeek.indexOf(cell(e, '2082-01-01')), col, 'DOM column of day 1');
    eq($$(e, '.np-weekday')[0].getAttribute('aria-label'), WEEKDAY_NAMES.en[fdow]);
    eq(cell(e, '2082-01-01').getAttribute('aria-label').split(',')[0], 'Monday');
    eq($$(e, '.np-day').length, 42, '6 x 7 cells');
  });
}

test('days of other months are shown and faded; hidden with show-other-months="false"', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  const lead = cell(e, '2081-12-31');
  ok(lead && lead.classList.contains('np-other-month'), 'leading day shown as other month');
  ok(lead.getAttribute('part').split(' ').includes('day-other-month'));
  e.showOtherMonths = false;
  ok(!cell(e, '2081-12-31'), 'not selectable when hidden');
  ok($$(e, '.np-day.np-hidden').length > 0);
});

// ------------------------------------------------------------------ navigation
test('navigation across the year end (Chaitra 2082 <-> Baisakh 2083) fires monthchange', () => {
  const e = make({ language: 'en', value: '2082-12-15' });
  const changes = events(e, 'monthchange');
  eq(title(e), 'Chaitra 2082');
  $(e, '.np-next').click();
  eq(title(e), 'Baisakh 2083');
  eq(changes[0], { year: 2083, month: 1 });
  $(e, '.np-prev').click();
  $(e, '.np-prev').click();
  eq(title(e), 'Falgun 2082');
  eq(changes.length, 3);
});

test('goToMonth and viewMonth', () => {
  const e = make({ language: 'en' });
  e.goToMonth(2083, 12);
  eq(e.viewMonth, { year: 2083, month: 12 });
  eq(title(e), 'Chaitra 2083');
});

test('quick navigation: title -> months -> years -> year -> month', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  $(e, '.np-title').click();
  eq($$(e, '.np-month').length, 12, 'month grid');
  eq(title(e), '2082');
  $(e, '.np-month[data-month="5"]').click();
  eq(title(e), 'Bhadra 2082');
  $(e, '.np-title').click();
  $(e, '.np-title').click();
  ok($$(e, '.np-year').length === core.YEAR_PAGE_SIZE, 'year grid page');
  eq(title(e), '2080–2099');
  $(e, '.np-next').click();
  eq(title(e), '2100–2119');
  $(e, '.np-prev').click();
  $(e, '.np-year[data-year="2090"]').click();
  eq(title(e), '2090', 'back to month grid of the year');
  $(e, '.np-month[data-month="1"]').click();
  eq(title(e), 'Baisakh 2090');
});

// ------------------------------------------------------------------ limits and disabled days
test('minDate / maxDate: navigation stops, days outside cannot be chosen', () => {
  const e = make({ language: 'en', 'min-date': '2082-01-10', 'max-date': '2082-02-20', value: '2082-01-15' });
  ok($(e, '.np-prev').disabled, 'prev disabled at min month');
  ok(!$(e, '.np-next').disabled);
  const before = cell(e, '2082-01-09');
  eq(before.getAttribute('aria-disabled'), 'true');
  const changes = events(e, 'change');
  before.click();
  eq(e.value.toString(), '2082-01-15', 'value unchanged');
  eq(changes.length, 0);
  $(e, '.np-next').click();
  ok($(e, '.np-next').disabled, 'next disabled at max month');
  eq(cell(e, '2082-02-21').getAttribute('aria-disabled'), 'true');
  eq(e.minDate.toString(), '2082-01-10');
});

test('opening shows today clamped to the limits', () => {
  const e = make({ language: 'en', 'min-date': '2083-05-01' });
  eq(title(e), 'Bhadra 2083');
});

test('isDateDisabled callback blocks click and keyboard selection', () => {
  const e = make({ language: 'en', value: '2082-01-05' }, { isDateDisabled: (d) => d.weekday === 6 });
  const sat = cell(e, '2082-01-06'); // 2082-01-01 Monday -> 06 is Saturday
  eq(D('2082-01-06').weekday, 6);
  eq(sat.getAttribute('aria-disabled'), 'true');
  sat.click();
  eq(e.value.toString(), '2082-01-05');
  sat.focus();
  key(sat, 'Enter');
  eq(e.value.toString(), '2082-01-05');
});

test('weekend-days attribute colours the chosen days', () => {
  const e = make({ language: 'en', value: '2082-01-05', 'weekend-days': '0,6' });
  eq(e.weekendDays, [0, 6]);
  ok(cell(e, '2082-01-07').classList.contains('np-weekend'), 'Sunday');
  ok(cell(e, '2082-01-06').classList.contains('np-weekend'), 'Saturday');
  ok(!cell(e, '2082-01-08').classList.contains('np-weekend'));
  const sat = getComputedStyle(cell(e, '2082-01-06')).color, mon = getComputedStyle(cell(e, '2082-01-08')).color;
  ok(sat !== mon, 'weekend colour differs');
});

// ------------------------------------------------------------------ selection
test('single selection fires change with a NepaliDate', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  const changes = events(e, 'change');
  cell(e, '2082-01-20').click();
  eq(changes.length, 1);
  ok(changes[0].value instanceof NepaliDate);
  eq(changes[0].iso, '2082-01-20');
  eq(changes[0].ad, { year: 2025, month: 5, day: 3 });
  ok(cell(e, '2082-01-20').classList.contains('np-selected'));
  eq(cell(e, '2082-01-20').getAttribute('aria-selected'), 'true');
});

test('range: order, swap, days between, third pick starts a new range', () => {
  const e = make({ language: 'en', mode: 'range', 'range-start': '2082-01-01' });
  e.rangeStart = null;
  const changes = events(e, 'rangechange');
  cell(e, '2082-01-10').click();
  eq(e.rangeStart.toString(), '2082-01-10');
  eq(e.rangeEnd, null);
  cell(e, '2082-01-05').click();
  eq([e.rangeStart.toString(), e.rangeEnd.toString()], ['2082-01-05', '2082-01-10'], 'swapped');
  eq($$(e, '.np-day.np-in-range').length, 6);
  ok(cell(e, '2082-01-05').classList.contains('np-range-start'));
  ok(cell(e, '2082-01-10').classList.contains('np-range-end'));
  eq(changes.length, 2);
  eq(changes[1].complete, true);
  eq(e.valueAsString, '2082-01-05/2082-01-10');
  cell(e, '2082-01-20').click();
  eq(e.rangeStart.toString(), '2082-01-20');
  eq(e.rangeEnd, null, 'third pick starts new range');
  eq(core.rangePick(D('2082-01-10'), null, D('2082-01-10')).complete, true, 'same day range allowed');
});

test('range attributes set out of order are stored in order', () => {
  const e = make({ language: 'en', mode: 'range', 'range-start': '2082-02-10', 'range-end': '2082-02-01' });
  eq([e.rangeStart.toString(), e.rangeEnd.toString()], ['2082-02-01', '2082-02-10']);
});

test('Today and Clear buttons', () => {
  const e = make({ language: 'en', value: '2082-03-05', 'show-clear-button': '' });
  eq($(e, '.np-today-btn').textContent, 'Today');
  $(e, '.np-today-btn').click();
  eq(e.value.toString(), TODAY);
  eq(title(e), 'Baisakh 2082');
  $(e, '.np-clear-btn').click();
  eq(e.value, null);
  e.showTodayButton = false;
  ok(!$(e, '.np-today-btn'));
});

test('today is marked with aria-current="date"', () => {
  const e = make({ language: 'en' });
  const t = cell(e, TODAY);
  eq(t.getAttribute('aria-current'), 'date');
  ok(t.getAttribute('part').includes('day-today'));
});

// ------------------------------------------------------------------ typed input
test('core parseDate: ISO, slashes, dots, Devanagari, month names', () => {
  eq(core.parseDate('2082-01-15').toString(), '2082-01-15');
  eq(core.parseDate('2082/1/5').toString(), '2082-01-05');
  eq(core.parseDate('2082.02.03').toString(), '2082-02-03');
  eq(core.parseDate('२०८२-०२-०४').toString(), '2082-02-04');
  eq(core.parseDate('5 Jestha 2082').toString(), '2082-02-05');
  eq(core.parseDate('१ वैशाख २०८२').toString(), '2082-01-01');
  eq(core.parseDate('Shrawan 3, 2082').toString(), '2082-04-03');
  eq(core.parseDate('2082-13-01'), null);
  eq(core.parseDate('2082-01-40'), null);
  eq(core.parseDate('hello'), null);
  const r = core.parseRange('2082-01-10 – 2082-01-05');
  eq([r.start.toString(), r.end.toString()], ['2082-01-05', '2082-01-10']);
  eq(core.parseRange('2082-01-01/2082-01-03').end.toString(), '2082-01-03');
});

test('popup field: typed dates are parsed on change; invalid text is flagged', () => {
  const e = make({ popup: '', language: 'en', 'min-date': '2080-01-01' });
  const input = $(e, '.np-input');
  const changes = events(e, 'change');
  input.value = '2082/02/03';
  input.dispatchEvent(new Event('input', { bubbles: true }));
  input.dispatchEvent(new Event('change'));
  eq(e.value.toString(), '2082-02-03');
  eq(input.value, '3 Jestha 2082', 'shown with displayFormat');
  input.value = '२०८२-०२-०४';
  input.dispatchEvent(new Event('change'));
  eq(e.value.toString(), '2082-02-04');
  eq(changes.length, 2);
  input.value = '2082-13-01';
  input.dispatchEvent(new Event('change'));
  eq(input.getAttribute('aria-invalid'), 'true');
  ok(e.validity.badInput, 'badInput');
  eq(e.value.toString(), '2082-02-04', 'value kept');
  input.value = '2079-01-01';
  input.dispatchEvent(new Event('change'));
  ok(e.validity.customError, 'out of limits');
  input.value = '';
  input.dispatchEvent(new Event('change'));
  eq(e.value, null);
  ok(e.validity.valid);
});

test('popup field Enter key commits typed text', () => {
  const e = make({ popup: '', language: 'en' });
  const input = $(e, '.np-input');
  input.value = '15 Asar 2082';
  key(input, 'Enter');
  eq(e.value.toString(), '2082-03-15');
});

// ------------------------------------------------------------------ language and digits
test('language ne (default): Nepali names and Devanagari digits', () => {
  const e = make({ value: '2082-01-05' });
  eq(e.language, 'ne');
  eq(title(e), 'वैशाख २०८२');
  eq($(e, '.np-day[data-iso="2082-01-01"] .np-day-num').textContent, '१');
  eq(cell(e, '2082-01-01').getAttribute('aria-label'), 'सोमबार, १ वैशाख २०८२');
  eq($(e, '.np-today-btn').textContent, 'आज');
  eq($(e, '.np-prev').getAttribute('aria-label'), 'अघिल्लो महिना');
});

test('language en / hi and devanagari-digits override', () => {
  const e = make({ value: '2082-01-05', language: 'en' });
  eq(title(e), 'Baisakh 2082');
  eq(cell(e, '2082-01-01').getAttribute('aria-label'), 'Monday, 1 Baisakh 2082');
  e.setAttribute('devanagari-digits', 'true');
  eq(title(e), 'Baisakh २०८२');
  e.setAttribute('language', 'hi');
  e.removeAttribute('devanagari-digits');
  eq(title(e), 'वैशाख २०८२');
  eq($$(e, '.np-weekday')[0].textContent, 'रवि');
  eq($(e, '.np-today-btn').textContent, 'आज');
  eq(cell(e, '2082-01-01').getAttribute('aria-label'), 'सोमवार, १ वैशाख २०८२');
  e.setAttribute('language', 'ne');
  e.devanagariDigits = false;
  eq(title(e), 'वैशाख 2082');
  eq(e.devanagariDigits, false);
});

test('placeholders and field text follow language and digits', () => {
  const e = make({ popup: '', value: '2082-01-05' });
  const input = $(e, '.np-input');
  eq(input.value, '५ वैशाख २०८२');
  e.language = 'en';
  eq(input.value, '5 Baisakh 2082');
  e.value = null;
  eq(input.placeholder, 'Select date');
  e.language = 'hi';
  eq(input.placeholder, 'तारीख चुनें');
  e.placeholder = 'Pick';
  eq(input.placeholder, 'Pick');
  e.displayFormat = 'yyyy-MM-dd';
  e.value = '2082-01-05';
  eq(input.value, '२०८२-०१-०५');
});

test('showAdDates: AD numbers in cells and AD months in the title', () => {
  const e = make({ language: 'en', value: '2082-01-05', 'show-ad-dates': '' });
  eq($(e, '.np-ad-title').textContent, 'Apr–May 2025');
  eq($(e, '.np-day[data-iso="2082-01-01"] .np-day-ad').textContent, '14');
  e.goToMonth(2082, 9);
  eq($(e, '.np-ad-title').textContent, 'Dec 2025–Jan 2026');
  e.showAdDates = false;
  ok(!$(e, '.np-ad-title') && !$(e, '.np-day-ad'));
});

test('dayDecorator: label, dot, tooltip and cssClass as part', () => {
  const e = make({ language: 'en', value: '2082-01-05' }, {
    dayDecorator: (d) => (d.day === 1 ? { label: 'New Year', dotColor: 'rgb(0, 128, 0)', tooltip: 'Nawa Barsha', cssClass: 'holiday' } : null),
  });
  const c = cell(e, '2082-01-01');
  eq(c.querySelector('.np-day-label').textContent, 'New Year');
  eq(getComputedStyle(c.querySelector('.np-day-dot')).backgroundColor, 'rgb(0, 128, 0)');
  eq(c.title, 'Nawa Barsha');
  ok(c.getAttribute('part').split(' ').includes('holiday'));
  ok(c.getAttribute('aria-label').endsWith('Nawa Barsha'));
});

test('text from callbacks is inserted as text, never as HTML', () => {
  const e = make({ language: 'en', value: '2082-01-05' }, { dayDecorator: (d) => (d.day === 2 ? { label: '<img src=x onerror=alert(1)>' } : null) });
  const c = cell(e, '2082-01-02');
  ok(!c.querySelector('img'));
  eq(c.querySelector('.np-day-label').textContent, '<img src=x onerror=alert(1)>');
});

// ------------------------------------------------------------------ theme
test('theme: --np-* variables reach the computed style', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  e.style.setProperty('--np-primary', 'rgb(1, 2, 3)');
  e.style.setProperty('--np-cell-size', '50px');
  e.style.setProperty('--np-bg', 'rgb(250, 240, 230)');
  e.value = '2082-01-05';
  const sel = cell(e, '2082-01-05');
  eq(getComputedStyle(sel).backgroundColor, 'rgb(1, 2, 3)');
  eq(getComputedStyle(sel).width, '50px');
  eq(getComputedStyle($(e, '.np-calendar')).backgroundColor, 'rgb(250, 240, 230)');
});

test('theme="dark" preset and customTheme property', () => {
  const e = make({ language: 'en', value: '2082-01-05', theme: 'dark' });
  eq(getComputedStyle($(e, '.np-calendar')).backgroundColor, 'rgb(27, 31, 39)');
  e.customTheme = { primaryColor: 'rgb(9, 8, 7)', cellSize: 44 };
  eq(getComputedStyle(cell(e, '2082-01-05')).backgroundColor, 'rgb(9, 8, 7)');
  eq(getComputedStyle(cell(e, '2082-01-05')).width, '44px');
  e.theme = 'light';
  eq(getComputedStyle($(e, '.np-calendar')).backgroundColor, 'rgb(255, 255, 255)');
});

test('::part() selectors style inner elements', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  e.classList.add('part-test');
  eq(getComputedStyle(cell(e, TODAY)).outlineColor, 'rgb(4, 5, 6)', 'day-today part');
  eq(getComputedStyle($(e, '.np-header')).borderTopColor, 'rgb(7, 8, 9)', 'header part');
  for (const p of ['root', 'calendar', 'header', 'title', 'nav-button', 'grid', 'weekday', 'day', 'day-selected', 'day-today', 'footer', 'today-button']) {
    ok(e.shadowRoot.querySelector(`[part~="${p}"]`), `part ${p}`);
  }
});

// ------------------------------------------------------------------ keyboard
test('keyboard: arrows, PageUp/PageDown, Shift+Page, Home/End, Enter', () => {
  const e = make({ language: 'en', value: '2082-01-10' });
  const changes = events(e, 'change');
  cell(e, '2082-01-10').focus();
  const at = () => active(e) && active(e).dataset.iso;
  eq(at(), '2082-01-10', 'focus starts on value');
  key(active(e), 'ArrowRight'); eq(at(), '2082-01-11');
  key(active(e), 'ArrowDown'); eq(at(), '2082-01-18');
  key(active(e), 'ArrowLeft'); eq(at(), '2082-01-17');
  key(active(e), 'ArrowUp'); eq(at(), '2082-01-10');
  key(active(e), 'Home'); eq(at(), '2082-01-07', 'Sunday starts the week');
  key(active(e), 'End'); eq(at(), '2082-01-13');
  key(active(e), 'PageDown'); eq(at(), '2082-02-13'); eq(title(e), 'Jestha 2082');
  key(active(e), 'PageUp'); eq(at(), '2082-01-13');
  key(active(e), 'PageDown', true); eq(at(), '2083-01-13'); eq(title(e), 'Baisakh 2083');
  key(active(e), 'PageUp', true); eq(at(), '2082-01-13');
  key(active(e), 'Enter');
  eq(e.value.toString(), '2082-01-13');
  eq(changes.length, 1);
  key(active(e), 'ArrowRight');
  key(active(e), ' ');
  eq(e.value.toString(), '2082-01-14', 'Space selects');
  eq($$(e, '.np-day[tabindex="0"]').length, 1, 'roving tabindex');
});

test('keyboard: Home/End respect firstDayOfWeek and moves stop at the limits', () => {
  const e = make({ language: 'en', value: '2082-01-10', 'first-day-of-week': '1', 'min-date': '2082-01-08' });
  cell(e, '2082-01-10').focus();
  key(active(e), 'Home');
  eq(active(e).dataset.iso, '2082-01-08', 'Monday start');
  key(active(e), 'ArrowLeft');
  eq(active(e).dataset.iso, '2082-01-08', 'clamped at minDate');
  key(active(e), 'End');
  eq(active(e).dataset.iso, '2082-01-14');
  const o = core.resolveOptions({});
  eq(core.keyMove(NepaliDate.MIN, 'ArrowLeft', false, o).toString(), NepaliDate.MIN.toString(), 'library start');
});

test('keyboard in month grid and Escape back to days', () => {
  const e = make({ language: 'en', value: '2082-01-05' });
  $(e, '.np-title').click();
  const m = $(e, '.np-month[data-month="1"]');
  m.focus();
  key(m, 'ArrowRight');
  eq(active(e).dataset.month, '2');
  key(active(e), 'ArrowDown');
  eq(active(e).dataset.month, '5');
  key(active(e), 'Escape');
  eq(title(e), 'Baisakh 2082');
});

test('popup: open/close events, select closes, Escape closes, outside click closes', () => {
  const e = make({ popup: '', language: 'en', value: '2082-01-05' });
  const opens = events(e, 'open'), closes = events(e, 'close');
  ok($(e, '.np-popup').hidden, 'closed at start');
  $(e, '.np-toggle').click();
  ok(e.open && !$(e, '.np-popup').hidden, 'opened');
  eq(opens.length, 1);
  eq(active(e).dataset.iso, '2082-01-05', 'focus moves to selected day');
  eq($(e, '.np-input').getAttribute('aria-expanded'), 'true');
  cell(e, '2082-01-07').click();
  ok(!e.open, 'closed after selection');
  eq(e.value.toString(), '2082-01-07');
  eq(closes.length, 1);
  key($(e, '.np-input'), 'ArrowDown');
  ok(e.open, 'ArrowDown opens');
  key(active(e), 'Escape');
  ok(!e.open, 'Escape closes');
  e.show();
  document.body.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, composed: true }));
  ok(!e.open, 'outside pointerdown closes');
  eq(closes.length, 3);
});

test('popup with Cancel / OK commits only on OK', () => {
  const e = make({ popup: '', language: 'en', value: '2082-01-05', 'show-confirm-buttons': '' });
  e.show();
  cell(e, '2082-01-09').click();
  ok(e.open, 'stays open');
  eq(e.value.toString(), '2082-01-05');
  $(e, '.np-cancel-btn').click();
  eq(e.value.toString(), '2082-01-05', 'cancel keeps value');
  e.show();
  cell(e, '2082-01-09').click();
  $(e, '.np-ok-btn').click();
  eq(e.value.toString(), '2082-01-09');
  ok(!e.open);
});

test('range popup closes after the second pick and shows both dates', () => {
  const e = make({ popup: '', language: 'en', mode: 'range', 'display-format': 'yyyy-MM-dd' });
  e.show();
  cell(e, '2082-01-12').click();
  ok(e.open, 'open after first pick');
  cell(e, '2082-01-03').click();
  ok(!e.open);
  eq($(e, '.np-input').value, '2082-01-03 – 2082-01-12');
  const input = $(e, '.np-input');
  input.value = '2082-02-09 – 2082-02-01';
  input.dispatchEvent(new Event('change'));
  eq([e.rangeStart.toString(), e.rangeEnd.toString()], ['2082-02-01', '2082-02-09']);
});

test('disabled and readonly', () => {
  const e = make({ popup: '', language: 'en', value: '2082-01-05', disabled: '' });
  e.show();
  ok(!e.open, 'disabled does not open');
  ok($(e, '.np-input').disabled);
  e.disabled = false;
  e.readOnly = true;
  e.show();
  ok(!e.open, 'readonly does not open');
  const i = make({ language: 'en', value: '2082-01-05', readonly: '' });
  cell(i, '2082-01-06').click();
  eq(i.value.toString(), '2082-01-05');
});

// ------------------------------------------------------------------ forms
test('form: value submitted as yyyy-MM-dd, range as start/end, reset, required', () => {
  const form = document.createElement('form');
  sandbox().append(form);
  const a = make({ name: 'birth', value: '2082-01-15', language: 'en' }, {}, form);
  const r = make({ name: 'period', mode: 'range', 'range-start': '2082-04-01', 'range-end': '2082-04-10' }, {}, form);
  let fd = new FormData(form);
  eq(fd.get('birth'), '2082-01-15');
  eq(fd.get('period'), '2082-04-01/2082-04-10');
  cell(a, '2082-01-20').click();
  eq(new FormData(form).get('birth'), '2082-01-20');
  form.reset();
  eq(a.value.toString(), '2082-01-15', 'reset to the value attribute');
  ok(form.checkValidity());
  const req = make({ name: 'req', required: '', popup: '' }, {}, form);
  ok(!form.checkValidity(), 'required and empty');
  ok(req.validity.valueMissing);
  req.value = '2082-05-05';
  ok(form.checkValidity());
  fd = new FormData(form);
  eq(fd.get('req'), '2082-05-05');
  const fs = document.createElement('fieldset');
  form.append(fs);
  const inner = make({ popup: '', name: 'x' }, {}, fs);
  fs.disabled = true;
  ok($(inner, '.np-input').disabled, 'fieldset disables');
  eq(r.form, form);
});

// ------------------------------------------------------------------ properties / attributes / core
test('attributes and properties agree', () => {
  const e = make({ 'first-day-of-week': '3', 'show-other-months': 'false', language: 'en' });
  eq(e.firstDayOfWeek, 3);
  eq(e.showOtherMonths, false);
  e.minDate = '2082-01-02';
  ok(e.minDate instanceof NepaliDate);
  eq(e.minDate.toString(), '2082-01-02');
  e.maxDate = NepaliDate.of(2090, 1, 1);
  eq(e.maxDate.toString(), '2090-01-01');
  e.value = '2082-02-02';
  eq(e.value.toString(), '2082-02-02');
  eq(title(e), 'Jestha 2082', 'value set moves the view');
  e.mode = 'range';
  eq(e.mode, 'range');
  eq(e.showTodayButton, true);
  eq(e.showClearButton, false);
});

test('properties set before the element is upgraded are kept', async () => {
  const e = document.createElement('nepali-date-picker-late');
  e.value = '2082-03-03';
  e.language = 'en';
  e.setAttribute('today', TODAY);
  sandbox().append(e);
  const { defineNepaliDatePicker } = await import('../src/index.mjs');
  defineNepaliDatePicker('nepali-date-picker-late');
  eq(e.value.toString(), '2082-03-03');
  eq(e.shadowRoot.querySelector('.np-title-text').textContent, 'Asar 2082');
});

test('core popupPlacement flips above when there is no room below', () => {
  eq(core.popupPlacement({ left: 10, top: 100, bottom: 130, width: 200, height: 30 }, { width: 300, height: 350 }, { width: 1000, height: 800 }).placement, 'bottom');
  eq(core.popupPlacement({ left: 10, top: 600, bottom: 630, width: 200, height: 30 }, { width: 300, height: 350 }, { width: 1000, height: 800 }).placement, 'top');
  eq(core.popupPlacement({ left: 900, top: 100, bottom: 130, width: 90, height: 30 }, { width: 300, height: 350 }, { width: 1000, height: 800 }).left, -208);
});

test('core themeVariables and formValue', () => {
  eq(core.themeVariables({ primaryColor: '#123', cellSize: 44, borderRadius: '4px', bogus: 1 }), [['--np-primary', '#123'], ['--np-cell-size', '44px'], ['--np-radius', '4px']]);
  const o = core.resolveOptions({ mode: 'range' });
  eq(core.formValue(o, null, D('2082-01-01'), null), null);
  eq(core.formValue(core.resolveOptions({}), D('2082-01-01'), null, null), '2082-01-01');
});

test('core month and year grids respect limits', () => {
  const o = core.resolveOptions({ minDate: '2082-03-15', maxDate: '2083-02-01', language: 'en' });
  const ms = core.buildMonths(2082, o);
  eq(ms.months.filter((m) => !m.disabled).map((m) => m.month), [3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);
  const ys = core.buildYears(core.yearPageStart(2082), o);
  eq(ys.years.filter((y) => !y.disabled).map((y) => y.year), [2082, 2083]);
  eq(core.canShiftMonth(2083, 2, 1, o), false);
  eq(core.canShiftMonth(2082, 3, -1, o), false);
});

run();
