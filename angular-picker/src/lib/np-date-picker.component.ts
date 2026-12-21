import {
  ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, EventEmitter, Input, Output, ViewChild,
  ViewEncapsulation, booleanAttribute, computed, forwardRef, inject, signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import type { NepaliDate } from '@ionepal/nepali-date';
import {
  buildMonth, buildMonths, buildYears, clamp, gridKeyMove, initialFocus, initialView, isDisabled, isMonthInLimits,
  keyMove, orderRange, rangePick, sameDay, shiftMonth, toNepaliDate, yearPageStart, YEAR_PAGE_SIZE,
} from '@ionepal/nepali-date-picker/core';
import type { DayCell } from '@ionepal/nepali-date-picker/core';
import { NpPickerBase } from './np-picker-base';
import type { NpDateInput, NpDateRange, NpDateValue, NpMonthChange } from './types';

/** A day cell ready for the template. */
export interface NpRenderCell {
  key: string;
  date: NepaliDate | null;
  iso: string;
  hidden: boolean;
  cls: string;
  part: string;
  label: string;
  adLabel: string;
  ariaLabel: string;
  ariaSelected: string;
  disabled: boolean;
  today: boolean;
  focused: boolean;
  tooltip: string | null;
  style: Record<string, string> | null;
  decoLabel: string;
  dotColor: string | null;
}

type ViewMode = 'days' | 'months' | 'years';

function toRenderCell(c: DayCell, range: boolean): NpRenderCell {
  const cls = c.classes.slice();
  const dec = c.decoration;
  if (c.adLabel) cls.push('np-has-ad');
  if (dec && dec.label) cls.push('np-has-label');
  let style: Record<string, string> | null = null;
  if (dec && dec.style && typeof dec.style === 'object') {
    style = {};
    for (const k of Object.keys(dec.style)) style[k.replace(/[A-Z]/g, (x) => `-${x.toLowerCase()}`)] = String(dec.style[k]);
  }
  return {
    key: c.key,
    date: c.date,
    iso: c.iso,
    hidden: c.hidden || !c.date,
    cls: cls.join(' '),
    part: c.parts.join(' '),
    label: c.label,
    adLabel: c.adLabel,
    ariaLabel: c.ariaLabel,
    ariaSelected: String(c.selected || (range && c.inRange)),
    disabled: c.disabled,
    today: c.today,
    focused: c.focused,
    tooltip: dec && dec.tooltip ? String(dec.tooltip) : null,
    style,
    decoLabel: dec && dec.label ? String(dec.label) : '',
    dotColor: dec && dec.dotColor ? String(dec.dotColor) : null,
  };
}

/**
 * <np-date-picker>: inline Bikram Sambat calendar. ControlValueAccessor: value NepaliDate | null, or
 * { start, end } in range mode. Same design (CSS variables, ::part names, dark preset) as <nepali-date-picker>.
 */
@Component({
  selector: 'np-date-picker',
  standalone: true,
  templateUrl: './np-date-picker.component.html',
  styleUrls: ['./np-date-picker.css'],
  encapsulation: ViewEncapsulation.ShadowDom,
  changeDetection: ChangeDetectionStrategy.OnPush,
  exportAs: 'npDatePicker',
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => NpDatePickerComponent), multi: true }],
})
export class NpDatePickerComponent extends NpPickerBase implements ControlValueAccessor {
  private readonly cdr = inject(ChangeDetectorRef);

  @ViewChild('root', { static: true }) private rootRef!: ElementRef<HTMLElement>;

  protected readonly _value = signal<NepaliDate | null>(null);
  protected readonly _start = signal<NepaliDate | null>(null);
  protected readonly _end = signal<NepaliDate | null>(null);
  protected readonly _view = signal<{ year: number; month: number } | null>(null);
  protected readonly _focus = signal<NepaliDate | null>(null);
  protected readonly _inPopup = signal(false);
  readonly viewMode = signal<ViewMode>('days');
  readonly yearPage = signal(0);

  private lastWritten: unknown = null;
  private onChange: (value: NpDateValue) => void = () => {};
  private onTouched: () => void = () => {};

  /** Selected date (single mode). */
  @Input()
  set value(v: NpDateInput) { this._value.set(toNepaliDate(v)); this.showDate(this._value()); }
  get value(): NepaliDate | null { return this._value(); }

  /** Range mode: start of the range. */
  @Input()
  set rangeStart(v: NpDateInput) { this.setRange(toNepaliDate(v), this._end()); this.showDate(this._start()); }
  get rangeStart(): NepaliDate | null { return this._start(); }

  /** Range mode: end of the range. */
  @Input()
  set rangeEnd(v: NpDateInput) { this.setRange(this._start(), toNepaliDate(v)); }
  get rangeEnd(): NepaliDate | null { return this._end(); }

  /** Used by <np-date-input>: drawn as a popup (with elevation). */
  @Input({ transform: booleanAttribute })
  set inPopup(v: boolean) { this._inPopup.set(v); }
  get inPopup(): boolean { return this._inPopup(); }

  /** Single mode: the user chose or cleared a date (for [(value)]). */
  @Output() readonly valueChange = new EventEmitter<NepaliDate | null>();
  /** Single mode: the user chose or cleared a date. */
  @Output() readonly dateChange = new EventEmitter<NepaliDate | null>();
  /** Range mode: the range changed (after each pick; end is null until the second pick). */
  @Output() readonly rangeChange = new EventEmitter<NpDateRange>();
  @Output() readonly rangeStartChange = new EventEmitter<NepaliDate | null>();
  @Output() readonly rangeEndChange = new EventEmitter<NepaliDate | null>();
  /** The month shown changed. */
  @Output() readonly monthChange = new EventEmitter<NpMonthChange>();
  /** Clear button pressed. */
  @Output() readonly cleared = new EventEmitter<void>();
  /** OK button (popup with showConfirmButtons). */
  @Output() readonly confirm = new EventEmitter<void>();
  /** Cancel button (popup with showConfirmButtons). */
  @Output() readonly cancel = new EventEmitter<void>();
  /** Escape pressed in the day grid (the popup closes on it). */
  @Output() readonly escape = new EventEmitter<void>();

  // ---------------------------------------------------------------- derived state

  /** Month shown, kept within the limits. */
  readonly currentView = computed(() => {
    const o = this.opts();
    const v = this._view();
    if (v && isMonthInLimits(v.year, v.month, o)) return v;
    const sel = o.mode === 'range' ? this._start() : this._value();
    const iv = initialView(o, sel ? clamp(sel, o) : null);
    return isMonthInLimits(iv.year, iv.month, o) ? iv : { year: o.min.year, month: o.min.month };
  });

  /** Day with keyboard focus (in the shown month). */
  readonly activeFocus = computed(() => {
    const v = this.currentView();
    const f = this._focus();
    if (f && f.year === v.year && f.month === v.month) return f;
    const o = this.opts();
    return initialFocus(v.year, v.month, o, o.mode === 'range' ? (this._end() || this._start()) : this._value());
  });

  readonly month = computed(() => {
    const v = this.currentView();
    return buildMonth(v.year, v.month, this.opts(), {
      value: this._value(), rangeStart: this._start(), rangeEnd: this._end(), focus: this.activeFocus(),
    });
  });

  readonly cells = computed(() => {
    const range = this.opts().mode === 'range';
    return this.month().weeks.map((w) => w.map((c) => toRenderCell(c, range)));
  });

  readonly monthsView = computed(() => {
    const v = this.currentView();
    return buildMonths(v.year, this.opts(), { value: this._value(), rangeStart: this._start() }, v.month);
  });

  readonly yearsView = computed(() =>
    buildYears(this.yearPage(), this.opts(), { value: this._value(), rangeStart: this._start() }, this.currentView().year));

  readonly header = computed(() => {
    const o = this.opts();
    const s = o.strings;
    const mode = this.viewMode();
    if (mode === 'months') {
      const m = this.monthsView();
      return { title: m.title, adTitle: '', titleLabel: `${m.title}. ${s.chooseYear}`, prevLabel: s.previousYear, nextLabel: s.nextYear, canPrev: m.canPrev, canNext: m.canNext, live: m.title };
    }
    if (mode === 'years') {
      const y = this.yearsView();
      return { title: y.title, adTitle: '', titleLabel: y.title, prevLabel: s.previousYears, nextLabel: s.nextYears, canPrev: y.canPrev, canNext: y.canNext, live: y.title };
    }
    const d = this.month();
    const live = d.adTitle ? `${d.title}, ${d.adTitle}` : d.title;
    return { title: d.title, adTitle: d.adTitle, titleLabel: `${live}. ${s.chooseMonth}`, prevLabel: s.previousMonth, nextLabel: s.nextMonth, canPrev: d.canPrev, canNext: d.canNext, live };
  });

  readonly rootClass = computed(() => this.rootClasses(this._inPopup()));
  readonly confirmButtons = computed(() => this._inPopup() && this.opts().showConfirmButtons);
  readonly showFooter = computed(() => {
    const o = this.opts();
    return o.showTodayButton || o.showClearButton || this.confirmButtons();
  });
  readonly yearsHasCurrent = computed(() => this.yearsView().years.some((y) => y.current && !y.disabled));

  // ---------------------------------------------------------------- ControlValueAccessor

  writeValue(value: unknown): void {
    this.lastWritten = value;
    this.applyWritten();
    this.cdr.markForCheck();
  }

  registerOnChange(fn: (value: NpDateValue) => void): void { this.onChange = fn; }
  registerOnTouched(fn: () => void): void { this.onTouched = fn; }
  setDisabledState(isDisabled: boolean): void { this._disabledByForm.set(isDisabled); this.cdr.markForCheck(); }

  protected override onModeChange(): void { this.applyWritten(); }

  private applyWritten(): void {
    const v = this.lastWritten;
    if (this._mode() === 'range') {
      const r = v && typeof v === 'object' && 'start' in v ? (v as { start?: unknown; end?: unknown }) : null;
      this.setRange(toNepaliDate(r ? r.start : null), toNepaliDate(r ? r.end : null));
      this.showDate(this._start());
    } else {
      this._value.set(toNepaliDate(v));
      this.showDate(this._value());
    }
  }

  // ---------------------------------------------------------------- public API

  /** Show a month (clamped to the limits). */
  goToMonth(year: number, month: number): void {
    const o = this.opts();
    let target = { year, month };
    if (!isMonthInLimits(year, month, o)) {
      const y = Math.min(Math.max(year, o.min.year), o.max.year);
      const first = toNepaliDate({ year: y, month, day: 1 });
      const d = first ? clamp(first, o) : o.min;
      target = { year: d.year, month: d.month };
    }
    this.viewMode.set('days');
    this.setView(target.year, target.month);
    this._focus.set(null);
  }

  /** Move keyboard focus to the focused day (or the first item of the month/year grid). */
  focusActiveDay(): void {
    this.cdr.detectChanges();
    const root = this.rootRef.nativeElement;
    const el = root.querySelector<HTMLElement>('.np-day[tabindex="0"]')
      || root.querySelector<HTMLElement>('.np-month[tabindex="0"]:not(:disabled), .np-year[tabindex="0"]:not(:disabled)')
      || root.querySelector<HTMLElement>('button:not(:disabled)');
    if (el) el.focus();
  }

  // ---------------------------------------------------------------- interaction

  markTouched(): void { this.onTouched(); }

  navigate(delta: number): void {
    const o = this.opts();
    if (o.disabled) return;
    const v = this.currentView();
    const mode = this.viewMode();
    if (mode === 'days') {
      const t = shiftMonth(v.year, v.month, delta);
      if (!t || !isMonthInLimits(t.year, t.month, o)) return;
      this.setView(t.year, t.month);
      this._focus.set(null);
    } else if (mode === 'months') {
      const y = v.year + delta;
      if (y < o.min.year || y > o.max.year) return;
      this.setView(y, this.monthInYear(y, v.month));
    } else {
      this.yearPage.update((p) => p + delta * YEAR_PAGE_SIZE);
    }
  }

  onTitle(): void {
    if (this.opts().disabled) return;
    if (this.viewMode() === 'days') this.viewMode.set('months');
    else if (this.viewMode() === 'months') {
      this.yearPage.set(yearPageStart(this.currentView().year));
      this.viewMode.set('years');
    }
    this.focusActiveDay();
  }

  onMonthClick(month: number): void {
    const v = this.currentView();
    this.viewMode.set('days');
    this.setView(v.year, month);
    this._focus.set(null);
    this.focusActiveDay();
  }

  onYearClick(year: number): void {
    const v = this.currentView();
    this.viewMode.set('months');
    this.setView(year, this.monthInYear(year, v.month));
    this.focusActiveDay();
  }

  onDayClick(date: NepaliDate | null): void {
    if (date) this.pick(date);
  }

  /** Choose a day (ignored when disabled, read-only or out of limits). */
  pick(date: NepaliDate): void {
    const o = this.opts();
    if (o.readOnly || o.disabled || isDisabled(date, o)) return;
    const v = this.currentView();
    if (date.year !== v.year || date.month !== v.month) this.setView(date.year, date.month);
    this._focus.set(date);
    if (o.mode === 'range') {
      const r = rangePick(this._start(), this._end(), date);
      this._start.set(r.start);
      this._end.set(r.end);
      this.emitRange();
    } else {
      this._value.set(date);
      this.emitValue();
    }
    this.onTouched();
  }

  onToday(): void {
    const o = this.opts();
    this.viewMode.set('days');
    if (!isDisabled(o.today, o) && !o.readOnly) this.pick(o.today);
    else {
      const c = clamp(o.today, o);
      this.setView(c.year, c.month);
      this._focus.set(c);
    }
    this.focusActiveDay();
  }

  onClear(): void {
    const o = this.opts();
    if (o.readOnly || o.disabled) return;
    if (o.mode === 'range') {
      this._start.set(null);
      this._end.set(null);
      this.emitRange();
    } else {
      this._value.set(null);
      this.emitValue();
    }
    this.cleared.emit();
  }

  onRootKeydown(e: KeyboardEvent): void {
    if (e.key !== 'Escape') return;
    if (this.viewMode() !== 'days') {
      this.viewMode.set('days');
      this.focusActiveDay();
    } else {
      this.escape.emit();
      if (!this._inPopup()) return;
    }
    e.preventDefault();
    e.stopPropagation();
  }

  onGridKeydown(e: KeyboardEvent): void {
    const o = this.opts();
    if (o.disabled) return;
    const target = e.target as HTMLElement | null;
    if (!target || !target.classList.contains('np-day')) return;
    const focus = this.activeFocus();
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      this.pick(focus);
      this.focusActiveDay();
      return;
    }
    const next = keyMove(focus, e.key, e.shiftKey, o);
    if (!next) return;
    e.preventDefault();
    const v = this.currentView();
    this._focus.set(next);
    if (next.year !== v.year || next.month !== v.month) this.setView(next.year, next.month);
    this.focusActiveDay();
  }

  onItemsKeydown(e: KeyboardEvent, cols: number): void {
    const container = e.currentTarget as HTMLElement | null;
    const target = e.target as HTMLElement | null;
    if (!container || !target) return;
    const items = Array.from(container.children) as HTMLElement[];
    const i = gridKeyMove(items.indexOf(target), e.key, cols, items.length);
    if (i === null) return;
    e.preventDefault();
    items[i].focus();
  }

  onOk(): void { this.confirm.emit(); }
  onCancel(): void { this.cancel.emit(); }

  // ---------------------------------------------------------------- helpers

  private emitValue(): void {
    const v = this._value();
    this.onChange(v);
    this.valueChange.emit(v);
    this.dateChange.emit(v);
  }

  private emitRange(): void {
    const range: NpDateRange = { start: this._start(), end: this._end() };
    this.onChange(range);
    this.rangeChange.emit(range);
    this.rangeStartChange.emit(range.start);
    this.rangeEndChange.emit(range.end);
  }

  private setRange(start: NepaliDate | null, end: NepaliDate | null): void {
    const r = orderRange(start, end);
    if (!sameDay(r.start, this._start())) this._start.set(r.start);
    if (!sameDay(r.end, this._end())) this._end.set(r.end);
  }

  private showDate(d: NepaliDate | null): void {
    if (!d) return;
    this._view.set({ year: d.year, month: d.month });
    this._focus.set(d);
  }

  private setView(year: number, month: number): void {
    const old = this.currentView();
    this._view.set({ year, month });
    if (old.year !== year || old.month !== month) this.monthChange.emit({ year, month });
  }

  private monthInYear(year: number, month: number): number {
    const o = this.opts();
    if (isMonthInLimits(year, month, o)) return month;
    const first = toNepaliDate({ year, month, day: 1 });
    return first ? clamp(first, o).month : month;
  }
}
