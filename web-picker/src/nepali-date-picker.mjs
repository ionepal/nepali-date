// <nepali-date-picker>: ionepal Bikram Sambat date picker as a framework-free Web Component.
// Inline calendar or input field with popup; single date or range; form-associated (submits yyyy-MM-dd, or
// start/end for a range). All calendar logic is in core.mjs; this file only renders it into a shadow root.
// Text is inserted with textContent only. Free to use; modified copies may not be published (see LICENSE).

import { NepaliDate } from '@ionepal/nepali-date';
import {
  resolveOptions, toNepaliDate, toBool, toWeekdays, sameDay, isDisabled, isMonthInLimits, shiftMonth, initialView,
  initialFocus, buildMonth, buildMonths, buildYears, yearPageStart, rangePick, formValue, keyMove, gridKeyMove,
  commitText, formatDate, formatRange, themeVariables, popupPlacement, clamp, YEAR_PAGE_SIZE,
} from './core.mjs';
import { PICKER_CSS } from './styles.mjs';

/** attribute -> [property, kind] */
const ATTRIBUTES = {
  'value': ['value', 'date'],
  'mode': ['mode', 'string'],
  'range-start': ['rangeStart', 'date'],
  'range-end': ['rangeEnd', 'date'],
  'language': ['language', 'string'],
  'devanagari-digits': ['devanagariDigits', 'bool'],
  'first-day-of-week': ['firstDayOfWeek', 'number'],
  'weekend-days': ['weekendDays', 'days'],
  'min-date': ['minDate', 'date'],
  'max-date': ['maxDate', 'date'],
  'show-ad-dates': ['showAdDates', 'bool'],
  'show-other-months': ['showOtherMonths', 'bool'],
  'show-today-button': ['showTodayButton', 'bool'],
  'show-clear-button': ['showClearButton', 'bool'],
  'show-confirm-buttons': ['showConfirmButtons', 'bool'],
  'display-format': ['displayFormat', 'string'],
  'placeholder': ['placeholder', 'string'],
  'disabled': ['disabled', 'bool'],
  'readonly': ['readOnly', 'bool'],
  'theme': ['theme', 'string'],
  'popup': ['popup', 'bool'],
  'required': ['required', 'bool'],
  'today': ['today', 'date'],
};

/** Settings kept as given; getters return the resolved value. */
const SETTINGS = ['mode', 'language', 'devanagariDigits', 'firstDayOfWeek', 'weekendDays', 'minDate', 'maxDate', 'isDateDisabled',
  'dayDecorator', 'showAdDates', 'showOtherMonths', 'showTodayButton', 'showClearButton', 'showConfirmButtons', 'displayFormat',
  'placeholder', 'disabled', 'readOnly', 'theme', 'today', 'popup', 'required', 'customTheme'];
const UPGRADE_PROPS = [...SETTINGS, 'value', 'rangeStart', 'rangeEnd', 'open'];

const SVG = 'http://www.w3.org/2000/svg';
function icon(paths) {
  const svg = document.createElementNS(SVG, 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('focusable', 'false');
  for (const d of paths) {
    const p = document.createElementNS(SVG, 'path');
    p.setAttribute('d', d);
    p.setAttribute('fill', 'none');
    p.setAttribute('stroke', 'currentColor');
    p.setAttribute('stroke-width', '2');
    p.setAttribute('stroke-linecap', 'round');
    p.setAttribute('stroke-linejoin', 'round');
    svg.append(p);
  }
  return svg;
}
const ICON_PREV = ['M15 18l-6-6 6-6'];
const ICON_NEXT = ['M9 6l6 6-6 6'];
const ICON_CALENDAR = ['M7 3v3M17 3v3', 'M4 7.5A1.5 1.5 0 0 1 5.5 6h13A1.5 1.5 0 0 1 20 7.5v11a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 18.5z', 'M4 10h16', 'M8 14h2M14 14h2M8 17h2'];

function el(tag, className, part, text) {
  const e = document.createElement(tag);
  if (className) e.className = className;
  if (part) e.setAttribute('part', part);
  if (text !== undefined && text !== null && text !== '') e.textContent = text;
  return e;
}
function button(className, part, text, act) {
  const b = el('button', className, part, text);
  b.type = 'button';
  if (act) b.dataset.act = act;
  return b;
}

let uid = 0;

export class NepaliDatePickerElement extends HTMLElement {
  static formAssociated = true;
  static get observedAttributes() { return [...Object.keys(ATTRIBUTES), 'aria-label']; }

  #internals = null;
  #root;
  #live;
  #els = {};
  #set = {};
  #value = null; #start = null; #end = null; // committed
  #draft = { value: null, start: null, end: null }; // shown selection (differs while a popup with OK/Cancel is open)
  #view = null; // { year, month }
  #mode = 'days'; // days | months | years
  #yearPage = 0;
  #focus = null;
  #open = false;
  #formDisabled = false;
  #textError = null; // 'invalid' | 'disabled' | null
  #typing = false;
  #shell = null; // 'popup' | 'inline'
  #id = `np${++uid}`;
  #onDocPointer = (e) => { if (this.#open && !e.composedPath().includes(this)) this.hide(false); };
  #onWindowChange = () => { if (this.#open) this.#position(); };

  constructor() {
    super();
    this.attachShadow({ mode: 'open', delegatesFocus: true });
    try { this.#internals = this.attachInternals(); } catch { this.#internals = null; }
    const style = document.createElement('style');
    style.textContent = PICKER_CSS;
    this.#root = el('div', 'np-root', 'root');
    this.shadowRoot.append(style, this.#root);
    this.#root.addEventListener('click', (e) => this.#onClick(e));
    this.#root.addEventListener('keydown', (e) => this.#onKeyDown(e));
  }

  // ------------------------------------------------------------ lifecycle

  connectedCallback() {
    for (const p of UPGRADE_PROPS) {
      if (Object.prototype.hasOwnProperty.call(this, p)) { const v = this[p]; delete this[p]; this[p] = v; }
    }
    this.#render();
  }

  disconnectedCallback() {
    if (this.#open) { this.#open = false; this.#removeGlobalListeners(); }
  }

  attributeChangedCallback(name, oldValue, newValue) {
    if (oldValue === newValue) return;
    if (name === 'aria-label') { this.#render(); return; }
    const [prop, kind] = ATTRIBUTES[name];
    let v;
    if (newValue === null) v = kind === 'date' && (prop === 'value' || prop === 'rangeStart' || prop === 'rangeEnd') ? null : undefined;
    else if (kind === 'bool') v = toBool(newValue, true);
    else if (kind === 'number') v = newValue.trim() === '' ? undefined : Number(newValue);
    else if (kind === 'days') v = toWeekdays(newValue);
    else v = newValue;
    this[prop] = v;
  }

  formResetCallback() {
    this.#textError = null;
    this.#typing = false;
    this.#setCommitted(toNepaliDate(this.getAttribute('value')), toNepaliDate(this.getAttribute('range-start')), toNepaliDate(this.getAttribute('range-end')), true);
  }

  formDisabledCallback(disabled) { this.#formDisabled = !!disabled; if (disabled && this.#open) this.hide(false); this.#render(); }

  formStateRestoreCallback(state) {
    if (typeof state !== 'string') return;
    const i = state.indexOf('/');
    if (i > 0) this.#setCommitted(null, toNepaliDate(state.slice(0, i)), toNepaliDate(state.slice(i + 1)), true);
    else this.#setCommitted(toNepaliDate(state), null, null, true);
  }

  // ------------------------------------------------------------ public API

  get value() { return this.#value; }
  set value(v) { this.#setCommitted(toNepaliDate(v), this.#start, this.#end, true); }
  get rangeStart() { return this.#start; }
  set rangeStart(v) { this.#setCommitted(this.#value, toNepaliDate(v), this.#end, true); }
  get rangeEnd() { return this.#end; }
  set rangeEnd(v) { this.#setCommitted(this.#value, this.#start, toNepaliDate(v), true); }
  /** The value as submitted with a form: yyyy-MM-dd, start/end, or '' when empty. */
  get valueAsString() { return formValue(this.#opts(), this.#value, this.#start, this.#end) || ''; }

  get mode() { return this.#opts().mode; }
  get language() { return this.#opts().language; }
  get devanagariDigits() { return this.#opts().useDevanagari; }
  get firstDayOfWeek() { return this.#opts().firstDayOfWeek; }
  get weekendDays() { return this.#opts().weekendDays.slice(); }
  get minDate() { return this.#opts().min; }
  get maxDate() { return this.#opts().max; }
  get isDateDisabled() { return this.#set.isDateDisabled || null; }
  get dayDecorator() { return this.#set.dayDecorator || null; }
  get showAdDates() { return this.#opts().showAdDates; }
  get showOtherMonths() { return this.#opts().showOtherMonths; }
  get showTodayButton() { return this.#opts().showTodayButton; }
  get showClearButton() { return this.#opts().showClearButton; }
  get showConfirmButtons() { return this.#opts().showConfirmButtons; }
  get displayFormat() { return this.#opts().displayFormat; }
  get placeholder() { return this.#placeholder(this.#opts()); }
  get disabled() { return toBool(this.#set.disabled, false); }
  get readOnly() { return toBool(this.#set.readOnly, false); }
  get theme() { return this.#opts().theme; }
  get today() { return this.#opts().today; }
  get popup() { return toBool(this.#set.popup, false); }
  get required() { return toBool(this.#set.required, false); }
  get customTheme() { return this.#set.customTheme || null; }
  get name() { return this.getAttribute('name') || ''; }
  set name(v) { this.setAttribute('name', String(v)); }

  get open() { return this.#open; }
  set open(v) { if (v) this.show(); else this.hide(false); }
  /** Month shown: { year, month }. */
  get viewMonth() { const v = this.#currentView(this.#opts()); return { year: v.year, month: v.month }; }

  get form() { return this.#internals ? this.#internals.form : null; }
  get validity() { return this.#internals ? this.#internals.validity : undefined; }
  get validationMessage() { return this.#internals ? this.#internals.validationMessage : ''; }
  get willValidate() { return this.#internals ? this.#internals.willValidate : false; }
  get labels() { return this.#internals ? this.#internals.labels : []; }
  checkValidity() { return this.#internals ? this.#internals.checkValidity() : true; }
  reportValidity() { return this.#internals ? this.#internals.reportValidity() : true; }

  /** Show the month of year/month (clamped to the limits). */
  goToMonth(year, month) {
    const o = this.#opts();
    let target = { year, month };
    if (!isMonthInLimits(year, month, o)) {
      const d = clamp(NepaliDate.of(Math.min(Math.max(year, o.min.year), o.max.year), month, 1), o);
      target = { year: d.year, month: d.month };
    }
    this.#mode = 'days';
    this.#setView(target.year, target.month, o);
    this.#focus = null;
    this.#render();
  }

  /** Open the popup (popup mode). */
  show() {
    const o = this.#opts();
    if (this.#open || !this.popup || this.#isDisabled() || o.readOnly || !this.isConnected) return;
    this.#open = true;
    this.#draft = { value: this.#value, start: this.#start, end: this.#end };
    this.#mode = 'days';
    this.#view = initialView(o, o.mode === 'range' ? this.#start : this.#value);
    this.#focus = null;
    this.#render();
    this.#position();
    document.addEventListener('pointerdown', this.#onDocPointer, true);
    window.addEventListener('resize', this.#onWindowChange);
    window.addEventListener('scroll', this.#onWindowChange, true);
    this.#focusDay();
    this.#fire('open', {});
  }

  /** Close the popup; focus goes back to the field unless returnFocus is false. */
  hide(returnFocus = true) {
    if (!this.#open) return;
    this.#open = false;
    this.#removeGlobalListeners();
    this.#draft = { value: this.#value, start: this.#start, end: this.#end };
    this.#mode = 'days';
    this.#render();
    if (returnFocus && this.#els.input) this.#els.input.focus();
    this.#fire('close', {});
  }

  toggle() { if (this.#open) this.hide(); else this.show(); }

  // a setter for every setting (the getters above return the resolved value)
  static {
    for (const key of SETTINGS) {
      const desc = Object.getOwnPropertyDescriptor(this.prototype, key);
      Object.defineProperty(this.prototype, key, {
        configurable: true,
        enumerable: true,
        get: desc.get,
        set(v) { this.#setSetting(key, v); },
      });
    }
  }

  // ------------------------------------------------------------ settings

  #setSetting(key, v) {
    if (v === undefined || v === null) delete this.#set[key]; else this.#set[key] = v;
    if (key === 'mode') {
      this.#draft = { value: this.#value, start: this.#start, end: this.#end };
      this.#syncForm(this.#opts());
    }
    if (key === 'popup' && !toBool(v, false) && this.#open) { this.#open = false; this.#removeGlobalListeners(); }
    if ((key === 'disabled' || key === 'readOnly') && toBool(v, false) && this.#open) this.hide(false);
    this.#render();
  }

  #opts() {
    const s = this.#set;
    return resolveOptions({
      mode: s.mode, language: s.language, devanagariDigits: s.devanagariDigits, firstDayOfWeek: s.firstDayOfWeek,
      weekendDays: s.weekendDays, minDate: s.minDate, maxDate: s.maxDate, isDateDisabled: s.isDateDisabled,
      dayDecorator: s.dayDecorator, showAdDates: s.showAdDates, showOtherMonths: s.showOtherMonths,
      showTodayButton: s.showTodayButton, showClearButton: s.showClearButton, showConfirmButtons: s.showConfirmButtons,
      displayFormat: s.displayFormat, placeholder: s.placeholder, disabled: this.#isDisabled(), readOnly: s.readOnly,
      theme: s.theme, today: s.today,
    });
  }

  #isDisabled() { return toBool(this.#set.disabled, false) || this.#formDisabled; }
  #isConfirm(o) { return this.popup && o.showConfirmButtons; }
  #placeholder(o) {
    if (typeof this.#set.placeholder === 'string') return this.#set.placeholder;
    return o.mode === 'range' ? o.strings.placeholderRange : o.strings.placeholder;
  }

  // ------------------------------------------------------------ value

  #setCommitted(value, start, end, navigate) {
    if (start && end && end.isBefore(start)) { const t = start; start = end; end = t; }
    this.#value = value; this.#start = start; this.#end = end;
    this.#draft = { value, start, end };
    this.#textError = null;
    this.#typing = false;
    if (navigate) {
      const o = this.#opts();
      const d = o.mode === 'range' ? start : value;
      if (d) { this.#view = { year: d.year, month: d.month }; this.#focus = d; }
    }
    this.#render();
  }

  /** Copies the draft to the value; fires change / rangechange if it changed. */
  #commit(o) {
    const d = this.#draft;
    const changed = o.mode === 'range'
      ? !sameDay(d.start, this.#start) || !sameDay(d.end, this.#end)
      : !sameDay(d.value, this.#value);
    this.#value = d.value; this.#start = d.start; this.#end = d.end;
    this.#textError = null;
    this.#typing = false;
    if (changed) {
      if (o.mode === 'range') {
        this.#fire('rangechange', {
          start: this.#start, end: this.#end, startIso: this.#start ? this.#start.toString() : null,
          endIso: this.#end ? this.#end.toString() : null, complete: !!(this.#start && this.#end),
        });
      } else {
        this.#fire('change', { value: this.#value, iso: this.#value ? this.#value.toString() : null, ad: this.#value ? this.#value.toAd() : null });
      }
    }
    return changed;
  }

  #fire(type, detail) {
    this.dispatchEvent(new CustomEvent(type, { detail, bubbles: true, composed: true }));
  }

  // ------------------------------------------------------------ view

  #currentView(o) {
    if (!this.#view || !isMonthInLimits(this.#view.year, this.#view.month, o)) {
      const sel = o.mode === 'range' ? this.#draft.start : this.#draft.value;
      const v = initialView(o, sel && !isDisabled(sel, o) ? sel : (sel ? clamp(sel, o) : null));
      this.#view = isMonthInLimits(v.year, v.month, o) ? v : { year: o.min.year, month: o.min.month };
    }
    return this.#view;
  }

  #setView(year, month, o) {
    const old = this.#currentView(o);
    this.#view = { year, month };
    if (old.year !== year || old.month !== month) this.#fire('monthchange', { year, month });
  }

  // ------------------------------------------------------------ rendering

  #render() {
    if (!this.isConnected) return;
    const o = this.#opts();
    const popup = this.popup;
    if (this.#shell !== (popup ? 'popup' : 'inline')) this.#buildShell(popup);
    const disabled = this.#isDisabled();
    const cls = ['np-root', popup ? 'np-popup-mode' : 'np-inline-mode'];
    if (o.theme === 'dark') cls.push('np-dark');
    if (o.theme === 'auto') cls.push('np-auto');
    if (disabled) cls.push('np-is-disabled');
    if (o.readOnly) cls.push('np-is-readonly');
    this.#root.className = cls.join(' ');
    this.#root.removeAttribute('style');
    for (const [name, value] of themeVariables(this.#set.customTheme)) this.#root.style.setProperty(name, value);

    if (popup) {
      this.#syncField(o);
      this.#els.popup.hidden = !this.#open;
      if (this.#open) this.#renderCalendar(o); else this.#els.calendar.replaceChildren();
    } else {
      this.#renderCalendar(o);
    }
    this.#syncForm(o);
  }

  #buildShell(popup) {
    this.#shell = popup ? 'popup' : 'inline';
    this.#els = {};
    this.#live = el('div', 'np-sr');
    this.#live.setAttribute('aria-live', 'polite');
    const calendar = el('div', 'np-calendar', 'calendar');
    this.#els.calendar = calendar;
    if (popup) {
      const field = el('div', 'np-field', 'field');
      const input = el('input', 'np-input', 'input');
      input.type = 'text';
      input.autocomplete = 'off';
      input.spellcheck = false;
      input.id = `${this.#id}-input`;
      input.setAttribute('role', 'combobox');
      input.setAttribute('aria-haspopup', 'dialog');
      input.setAttribute('aria-controls', `${this.#id}-popup`);
      input.addEventListener('input', () => { this.#typing = true; });
      input.addEventListener('change', () => this.#commitTyped());
      input.addEventListener('keydown', (e) => this.#onInputKey(e));
      const toggle = button('np-toggle', 'toggle', null, 'toggle');
      toggle.append(icon(ICON_CALENDAR));
      field.append(input, toggle);
      const pop = el('div', 'np-popup', 'popup');
      pop.id = `${this.#id}-popup`;
      pop.setAttribute('role', 'dialog');
      pop.hidden = true;
      pop.append(calendar);
      this.#els.field = field; this.#els.input = input; this.#els.toggle = toggle; this.#els.popup = pop;
      this.#root.replaceChildren(this.#live, field, pop);
    } else {
      calendar.setAttribute('role', 'group');
      this.#root.replaceChildren(this.#live, calendar);
    }
  }

  #syncField(o) {
    const { input, toggle, popup } = this.#els;
    const disabled = this.#isDisabled();
    input.disabled = disabled;
    input.readOnly = o.readOnly;
    input.placeholder = this.#placeholder(o);
    input.setAttribute('aria-expanded', String(this.#open));
    input.setAttribute('aria-label', this.#accessibleName(o));
    if (this.#textError) input.setAttribute('aria-invalid', 'true'); else input.removeAttribute('aria-invalid');
    if (this.required) input.setAttribute('aria-required', 'true'); else input.removeAttribute('aria-required');
    if (!this.#typing && !this.#textError) {
      const text = o.mode === 'range' ? formatRange(this.#start, this.#end, o) : formatDate(this.#value, o.displayFormat, o);
      if (input.value !== text) input.value = text;
    }
    toggle.disabled = disabled || o.readOnly;
    toggle.setAttribute('aria-label', o.strings.openCalendar);
    toggle.setAttribute('aria-expanded', String(this.#open));
    toggle.setAttribute('aria-controls', `${this.#id}-popup`);
    toggle.tabIndex = -1;
    popup.setAttribute('aria-label', o.mode === 'range' ? o.strings.chooseRange : o.strings.chooseDate);
  }

  #accessibleName(o) {
    const own = this.getAttribute('aria-label');
    if (own) return own;
    const labels = this.#internals ? this.#internals.labels : null;
    if (labels && labels.length) { const t = labels[0].textContent.trim(); if (t) return t; }
    return o.mode === 'range' ? o.strings.chooseRange : o.strings.chooseDate;
  }

  #renderCalendar(o) {
    const cal = this.#els.calendar;
    const sr = this.shadowRoot;
    const active = sr.activeElement;
    const activeKey = active && cal.contains(active) ? active.dataset.focusKey || null : null;
    if (!this.popup) cal.setAttribute('aria-label', this.#accessibleName(o) === o.strings.chooseDate ? o.strings.calendar : this.#accessibleName(o));
    const view = this.#currentView(o);
    const sel = { value: this.#draft.value, rangeStart: this.#draft.start, rangeEnd: this.#draft.end };
    const disabled = this.#isDisabled();

    const header = el('div', 'np-header', 'header');
    const prev = button('np-nav np-prev', 'nav-button prev-button', null, 'prev');
    prev.dataset.focusKey = 'prev';
    prev.append(icon(ICON_PREV));
    const next = button('np-nav np-next', 'nav-button next-button', null, 'next');
    next.dataset.focusKey = 'next';
    next.append(icon(ICON_NEXT));
    const title = button('np-title', 'title', null, 'title');
    title.dataset.focusKey = 'title';
    title.setAttribute('aria-live', 'off');
    const titleText = el('span', 'np-title-text', 'title-text');
    titleText.id = `${this.#id}-title`;
    title.append(titleText);
    header.append(prev, title, next);

    const parts = [header];
    let liveText;
    if (this.#mode === 'days') {
      if (!this.#focus || this.#focus.year !== view.year || this.#focus.month !== view.month) {
        this.#focus = initialFocus(view.year, view.month, o, o.mode === 'range' ? (sel.rangeEnd || sel.rangeStart) : sel.value);
      }
      const m = buildMonth(view.year, view.month, o, { ...sel, focus: this.#focus });
      titleText.textContent = m.title;
      liveText = m.adTitle ? `${m.title}, ${m.adTitle}` : m.title;
      if (m.adTitle) title.append(el('span', 'np-ad-title', 'ad-title', m.adTitle));
      title.setAttribute('aria-label', `${liveText}. ${o.strings.chooseMonth}`);
      prev.disabled = !m.canPrev; next.disabled = !m.canNext;
      prev.setAttribute('aria-label', o.strings.previousMonth);
      next.setAttribute('aria-label', o.strings.nextMonth);
      parts.push(this.#renderGrid(m, o, disabled));
    } else if (this.#mode === 'months') {
      const ms = buildMonths(view.year, o, sel, view.month);
      titleText.textContent = ms.title;
      liveText = ms.title;
      title.setAttribute('aria-label', `${ms.title}. ${o.strings.chooseYear}`);
      prev.disabled = !ms.canPrev; next.disabled = !ms.canNext;
      prev.setAttribute('aria-label', o.strings.previousYear);
      next.setAttribute('aria-label', o.strings.nextYear);
      const grid = el('div', 'np-month-grid', 'month-grid');
      grid.setAttribute('role', 'group');
      grid.setAttribute('aria-label', o.strings.chooseMonth);
      for (const it of ms.months) {
        const b = button(`np-month${it.selected ? ' np-selected' : ''}${it.current ? ' np-current' : ''}`,
          `month${it.selected ? ' month-selected' : ''}${it.current ? ' month-current' : ''}`, it.label, 'month');
        b.dataset.month = String(it.month);
        b.dataset.focusKey = `month-${it.month}`;
        b.disabled = it.disabled;
        b.tabIndex = it.current ? 0 : -1;
        if (it.current) b.setAttribute('aria-current', 'true');
        b.setAttribute('aria-pressed', String(it.selected));
        grid.append(b);
      }
      parts.push(grid);
    } else {
      const ys = buildYears(this.#yearPage, o, sel, view.year);
      titleText.textContent = ys.title;
      liveText = ys.title;
      title.disabled = true;
      prev.disabled = !ys.canPrev; next.disabled = !ys.canNext;
      prev.setAttribute('aria-label', o.strings.previousYears);
      next.setAttribute('aria-label', o.strings.nextYears);
      const grid = el('div', 'np-year-grid', 'year-grid');
      grid.setAttribute('role', 'group');
      grid.setAttribute('aria-label', o.strings.chooseYear);
      const hasCurrent = ys.years.some((y) => y.current && !y.disabled);
      ys.years.forEach((it, i) => {
        const b = button(`np-year${it.selected ? ' np-selected' : ''}${it.current ? ' np-current' : ''}`,
          `year${it.selected ? ' year-selected' : ''}${it.current ? ' year-current' : ''}`, it.label, 'year');
        b.dataset.year = String(it.year);
        b.dataset.focusKey = `year-${it.year}`;
        b.disabled = it.disabled;
        b.tabIndex = (hasCurrent ? it.current : i === 0) ? 0 : -1;
        if (it.current) b.setAttribute('aria-current', 'true');
        b.setAttribute('aria-pressed', String(it.selected));
        grid.append(b);
      });
      parts.push(grid);
    }
    if (disabled) { prev.disabled = true; next.disabled = true; title.disabled = true; }

    const confirm = this.#isConfirm(o);
    if (o.showTodayButton || o.showClearButton || confirm) {
      const footer = el('div', 'np-footer', 'footer');
      if (o.showTodayButton) {
        const b = button('np-btn np-today-btn', 'button today-button', o.strings.today, 'today');
        b.dataset.focusKey = 'today';
        b.disabled = disabled;
        footer.append(b);
      }
      if (o.showClearButton) {
        const b = button('np-btn np-clear-btn', 'button clear-button', o.strings.clear, 'clear');
        b.dataset.focusKey = 'clear';
        b.disabled = disabled || o.readOnly;
        footer.append(b);
      }
      footer.append(el('span', 'np-spacer'));
      if (confirm) {
        const c = button('np-btn np-cancel-btn', 'button cancel-button', o.strings.cancel, 'cancel');
        c.dataset.focusKey = 'cancel';
        const ok = button('np-btn np-primary-btn np-ok-btn', 'button ok-button', o.strings.ok, 'ok');
        ok.dataset.focusKey = 'ok';
        footer.append(c, ok);
      }
      parts.push(footer);
    }
    cal.replaceChildren(...parts);
    if (this.#live.textContent !== liveText) this.#live.textContent = liveText;

    if (activeKey) {
      const target = activeKey === 'day'
        ? cal.querySelector('.np-day[tabindex="0"]')
        : cal.querySelector(`[data-focus-key="${activeKey}"]`);
      if (target && !target.disabled) target.focus();
      else this.#focusDefault();
    }
  }

  #renderGrid(m, o, disabled) {
    const grid = el('div', 'np-grid', 'grid');
    grid.setAttribute('role', 'grid');
    grid.setAttribute('aria-labelledby', `${this.#id}-title`);
    if (o.mode === 'range') grid.setAttribute('aria-multiselectable', 'true');
    if (o.readOnly) grid.setAttribute('aria-readonly', 'true');
    if (disabled) grid.setAttribute('aria-disabled', 'true');
    const head = el('div', 'np-row np-weekdays', 'weekdays');
    head.setAttribute('role', 'row');
    for (const w of m.weekdays) {
      const h = el('div', `np-weekday${w.weekend ? ' np-weekend' : ''}`, `weekday${w.weekend ? ' weekday-weekend' : ''}`, w.short);
      h.setAttribute('role', 'columnheader');
      h.setAttribute('aria-label', w.long);
      h.title = w.long;
      head.append(h);
    }
    grid.append(head);
    for (const week of m.weeks) {
      const row = el('div', 'np-row', 'row');
      row.setAttribute('role', 'row');
      for (const c of week) {
        const cls = c.classes.slice();
        if (c.adLabel) cls.push('np-has-ad');
        if (c.decoration && c.decoration.label) cls.push('np-has-label');
        const cell = el('div', cls.join(' '), c.parts.join(' '));
        cell.setAttribute('role', 'gridcell');
        if (c.hidden || !c.date) {
          cell.setAttribute('aria-hidden', 'true');
          row.append(cell);
          continue;
        }
        cell.dataset.iso = c.iso;
        cell.dataset.act = 'day';
        cell.dataset.focusKey = 'day';
        cell.tabIndex = c.focused && !disabled ? 0 : -1;
        cell.setAttribute('aria-label', c.ariaLabel);
        cell.setAttribute('aria-selected', String(c.selected || (o.mode === 'range' && c.inRange)));
        if (c.disabled) cell.setAttribute('aria-disabled', 'true');
        if (c.today) cell.setAttribute('aria-current', 'date');
        cell.append(el('span', 'np-day-num', 'day-number', c.label));
        if (c.adLabel) cell.append(el('span', 'np-day-ad', 'day-ad', c.adLabel));
        const dec = c.decoration;
        if (dec) {
          if (dec.label) cell.append(el('span', 'np-day-label', 'day-label', String(dec.label)));
          if (dec.dotColor) {
            const dot = el('span', 'np-day-dot', 'day-dot');
            dot.style.background = String(dec.dotColor);
            cell.append(dot);
          }
          if (dec.tooltip) cell.title = String(dec.tooltip);
          if (dec.style && typeof dec.style === 'object') {
            for (const k of Object.keys(dec.style)) cell.style.setProperty(k.replace(/[A-Z]/g, (x) => `-${x.toLowerCase()}`), String(dec.style[k]));
          }
        }
        row.append(cell);
      }
      grid.append(row);
    }
    return grid;
  }

  #focusDay() {
    const cell = this.#els.calendar && this.#els.calendar.querySelector('.np-day[tabindex="0"]');
    if (cell) cell.focus();
  }

  #focusDefault() {
    const cal = this.#els.calendar;
    if (!cal) return;
    const t = cal.querySelector('.np-day[tabindex="0"], .np-month[tabindex="0"]:not(:disabled), .np-year[tabindex="0"]:not(:disabled)')
      || cal.querySelector('button:not(:disabled)');
    if (t) t.focus();
  }

  #position() {
    const pop = this.#els.popup, field = this.#els.field;
    if (!pop || !field) return;
    pop.classList.remove('np-top');
    pop.style.left = '0px';
    const a = field.getBoundingClientRect(), p = pop.getBoundingClientRect();
    const place = popupPlacement(a, { width: p.width, height: p.height }, { width: window.innerWidth, height: window.innerHeight });
    if (place.placement === 'top') pop.classList.add('np-top');
    pop.style.left = `${place.left}px`;
  }

  #removeGlobalListeners() {
    document.removeEventListener('pointerdown', this.#onDocPointer, true);
    window.removeEventListener('resize', this.#onWindowChange);
    window.removeEventListener('scroll', this.#onWindowChange, true);
  }

  #syncForm(o) {
    if (!this.#internals) return;
    const v = formValue(o, this.#value, this.#start, this.#end);
    try { this.#internals.setFormValue(v, v); } catch { /* not in a form */ }
    const anchor = this.#els.input || undefined;
    if (this.#textError) {
      const msg = this.#textError === 'invalid' ? o.strings.invalidDate : o.strings.outOfRange;
      this.#internals.setValidity(this.#textError === 'invalid' ? { badInput: true } : { customError: true }, msg, anchor);
    } else if (this.required && !v) {
      this.#internals.setValidity({ valueMissing: true }, o.strings.required, anchor);
    } else {
      this.#internals.setValidity({});
    }
  }

  // ------------------------------------------------------------ interaction

  #onClick(e) {
    const target = e.composedPath().find((n) => n instanceof Element && n.dataset && n.dataset.act && this.#root.contains(n));
    if (!target || this.#isDisabled()) return;
    const o = this.#opts();
    const act = target.dataset.act;
    if (target.disabled) return;
    switch (act) {
      case 'toggle': this.toggle(); break;
      case 'prev': this.#navigate(-1, o); break;
      case 'next': this.#navigate(1, o); break;
      case 'title':
        if (this.#mode === 'days') this.#mode = 'months';
        else if (this.#mode === 'months') { this.#mode = 'years'; this.#yearPage = yearPageStart(this.#currentView(o).year); }
        this.#render();
        this.#focusDefault();
        break;
      case 'month': {
        const v = this.#currentView(o);
        this.#mode = 'days';
        this.#setView(v.year, Number(target.dataset.month), o);
        this.#focus = null;
        this.#render();
        this.#focusDay();
        break;
      }
      case 'year': {
        const y = Number(target.dataset.year), v = this.#currentView(o);
        let month = v.month;
        if (!isMonthInLimits(y, month, o)) month = clamp(NepaliDate.of(y, month, 1), o).month;
        this.#mode = 'months';
        this.#setView(y, month, o);
        this.#render();
        this.#focusDefault();
        break;
      }
      case 'day': {
        const d = toNepaliDate(target.dataset.iso);
        if (d) this.#pick(d, o);
        break;
      }
      case 'today': this.#pickToday(o); break;
      case 'clear': this.#clear(o); break;
      case 'cancel': this.hide(); break;
      case 'ok': this.#commit(o); this.hide(); break;
      default: break;
    }
  }

  #navigate(delta, o) {
    const v = this.#currentView(o);
    if (this.#mode === 'days') {
      const t = shiftMonth(v.year, v.month, delta);
      if (!t || !isMonthInLimits(t.year, t.month, o)) return;
      this.#setView(t.year, t.month, o);
      this.#focus = null;
    } else if (this.#mode === 'months') {
      const y = v.year + delta;
      if (y < o.min.year || y > o.max.year) return;
      let month = v.month;
      if (!isMonthInLimits(y, month, o)) month = clamp(NepaliDate.of(y, month, 1), o).month;
      this.#setView(y, month, o);
    } else {
      this.#yearPage += delta * YEAR_PAGE_SIZE;
    }
    this.#render();
  }

  #pick(date, o) {
    if (o.readOnly || this.#isDisabled() || isDisabled(date, o)) return;
    const v = this.#currentView(o);
    if (date.year !== v.year || date.month !== v.month) this.#setView(date.year, date.month, o);
    this.#focus = date;
    const confirm = this.#isConfirm(o);
    if (o.mode === 'range') {
      const r = rangePick(this.#draft.start, this.#draft.end, date);
      this.#draft = { value: this.#draft.value, start: r.start, end: r.end };
      if (!this.popup) this.#commit(o);
      else if (!confirm && r.complete) { this.#commit(o); this.hide(); return; }
    } else {
      this.#draft = { value: date, start: this.#draft.start, end: this.#draft.end };
      if (!this.popup) this.#commit(o);
      else if (!confirm) { this.#commit(o); this.hide(); return; }
    }
    this.#render();
  }

  #pickToday(o) {
    const t = o.today;
    this.#mode = 'days';
    if (!isDisabled(t, o) && !o.readOnly) { this.#pick(t, o); if (!this.#open && this.popup) return; }
    else { const c = clamp(t, o); this.#setView(c.year, c.month, o); this.#focus = c; this.#render(); }
    this.#focusDay();
  }

  #clear(o) {
    if (o.readOnly) return;
    this.#draft = { value: null, start: null, end: null };
    this.#commit(o);
    if (this.#open) this.hide(); else this.#render();
  }

  #onKeyDown(e) {
    const o = this.#opts();
    const t = e.composedPath()[0];
    if (e.key === 'Escape') {
      if (this.#mode !== 'days' && this.#els.calendar.contains(t)) {
        this.#mode = 'days'; this.#render(); this.#focusDay(); e.preventDefault(); e.stopPropagation();
      } else if (this.#open) { this.hide(); e.preventDefault(); e.stopPropagation(); }
      return;
    }
    if (!(t instanceof Element) || this.#isDisabled()) return;
    if (t.classList.contains('np-day')) {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        const d = toNepaliDate(t.dataset.iso);
        if (d) this.#pick(d, o);
        if (this.#open || !this.popup) this.#focusDay();
        return;
      }
      if (!this.#focus) return;
      const next = keyMove(this.#focus, e.key, e.shiftKey, o);
      if (!next) return;
      e.preventDefault();
      const v = this.#currentView(o);
      this.#focus = next;
      if (next.year !== v.year || next.month !== v.month) this.#setView(next.year, next.month, o);
      this.#render();
      this.#focusDay();
      return;
    }
    if (t.classList.contains('np-month') || t.classList.contains('np-year')) {
      const items = [...t.parentElement.children];
      const i = gridKeyMove(items.indexOf(t), e.key, t.classList.contains('np-month') ? 3 : 4, items.length);
      if (i === null) return;
      e.preventDefault();
      t.tabIndex = -1;
      items[i].tabIndex = 0;
      items[i].focus();
    }
  }

  #onInputKey(e) {
    if (e.key === 'ArrowDown' && !this.#open) { e.preventDefault(); this.show(); return; }
    if (e.key === 'Enter') { e.preventDefault(); this.#commitTyped(); return; }
    if (e.key === 'Escape' && this.#open) { e.preventDefault(); e.stopPropagation(); this.hide(); }
  }

  #commitTyped() {
    const input = this.#els.input;
    if (!input) return;
    const o = this.#opts();
    if (o.readOnly || this.#isDisabled()) return;
    const r = commitText(input.value, o);
    if (!r.ok) {
      this.#textError = r.error;
      this.#typing = false;
      this.#render();
      return;
    }
    this.#draft = o.mode === 'range' ? { value: this.#value, start: r.start, end: r.end } : { value: r.value, start: this.#start, end: this.#end };
    this.#commit(o);
    const d = o.mode === 'range' ? r.start : r.value;
    if (d) { this.#view = { year: d.year, month: d.month }; this.#focus = d; }
    this.#render();
  }
}

/** Registers <nepali-date-picker> (once). */
export function defineNepaliDatePicker(tagName = 'nepali-date-picker') {
  if (typeof customElements !== 'undefined' && !customElements.get(tagName)) {
    customElements.define(tagName, tagName === 'nepali-date-picker' ? NepaliDatePickerElement : class extends NepaliDatePickerElement {});
  }
}
