import { Directive, ElementRef, Input, booleanAttribute, computed, inject, numberAttribute, signal } from '@angular/core';
import type { NepaliDate } from '@ionepal/nepali-date';
import { resolveOptions, themeVariables, toNepaliDate, toWeekdays } from '@ionepal/nepali-date-picker/core';
import type { ResolvedOptions } from '@ionepal/nepali-date-picker/core';
import type {
  NpDateDisabledFn, NpDateInput, NpDayDecoratorFn, NpLanguage, NpMode, NpTheme, NpThemeOptions,
} from './types';

/** Input transform: null/undefined stay null (= language default), anything else as booleanAttribute. */
export function nullableBooleanAttribute(value: unknown): boolean | null {
  return value === null || value === undefined ? null : booleanAttribute(value);
}

let nextId = 0;

/**
 * The settings shared by <np-date-picker> and <np-date-input> (PICKER-SPEC.md §3). Every setting is an @Input
 * backed by a signal; `opts` is the checked, complete set from the shared core (resolveOptions).
 */
@Directive()
export abstract class NpPickerBase {
  protected readonly host: ElementRef<HTMLElement> = inject(ElementRef);
  /** Unique id prefix for ARIA references inside the shadow root. */
  readonly uid = `np-${++nextId}`;

  protected readonly _mode = signal<NpMode>('single');
  protected readonly _language = signal<NpLanguage>('ne');
  protected readonly _devanagariDigits = signal<boolean | null>(null);
  protected readonly _firstDayOfWeek = signal(0);
  protected readonly _weekendDays = signal<readonly number[]>([6]);
  protected readonly _minDate = signal<NepaliDate | null>(null);
  protected readonly _maxDate = signal<NepaliDate | null>(null);
  protected readonly _isDateDisabled = signal<NpDateDisabledFn | null>(null);
  protected readonly _dayDecorator = signal<NpDayDecoratorFn | null>(null);
  protected readonly _showAdDates = signal(false);
  protected readonly _showOtherMonths = signal(true);
  protected readonly _showTodayButton = signal(true);
  protected readonly _showClearButton = signal(false);
  protected readonly _showConfirmButtons = signal(false);
  protected readonly _displayFormat = signal('d MMMM yyyy');
  protected readonly _placeholder = signal<string | null>(null);
  protected readonly _disabledInput = signal(false);
  protected readonly _disabledByForm = signal(false);
  protected readonly _readOnly = signal(false);
  protected readonly _theme = signal<NpTheme>('light');
  protected readonly _today = signal<NepaliDate | null>(null);
  protected readonly _customTheme = signal<NpThemeOptions | null>(null);

  /** 'single' (default) or 'range'. */
  @Input()
  set mode(v: NpMode | null | undefined) {
    this._mode.set(v === 'range' ? 'range' : 'single');
    this.onModeChange();
  }
  get mode(): NpMode { return this._mode(); }

  /** 'en', 'ne' (default) or 'hi'. */
  @Input()
  set language(v: NpLanguage | null | undefined) { this._language.set(v === 'en' || v === 'hi' ? v : 'ne'); }
  get language(): NpLanguage { return this._language(); }

  /** Devanagari digits; null (default) means true for ne/hi, false for en. */
  @Input({ transform: nullableBooleanAttribute })
  set devanagariDigits(v: boolean | null) { this._devanagariDigits.set(v); }
  get devanagariDigits(): boolean | null { return this._devanagariDigits(); }

  /** 0 = Sunday (default) ... 6 = Saturday. */
  @Input({ transform: numberAttribute })
  set firstDayOfWeek(v: number) { this._firstDayOfWeek.set(Number.isInteger(v) && v >= 0 && v <= 6 ? v : 0); }
  get firstDayOfWeek(): number { return this._firstDayOfWeek(); }

  /** Days coloured as holidays, default [6] (Saturday); also "0,6". */
  @Input()
  set weekendDays(v: readonly number[] | string | null | undefined) { this._weekendDays.set(toWeekdays(v ?? null)); }
  get weekendDays(): readonly number[] { return this._weekendDays(); }

  @Input()
  set minDate(v: NpDateInput) { this._minDate.set(toNepaliDate(v)); }
  get minDate(): NepaliDate | null { return this._minDate(); }

  @Input()
  set maxDate(v: NpDateInput) { this._maxDate.set(toNepaliDate(v)); }
  get maxDate(): NepaliDate | null { return this._maxDate(); }

  /** (date) => true for days that cannot be chosen. */
  @Input()
  set isDateDisabled(v: NpDateDisabledFn | null | undefined) { this._isDateDisabled.set(v ?? null); }
  get isDateDisabled(): NpDateDisabledFn | null { return this._isDateDisabled(); }

  /** (date) => { label?, dotColor?, cssClass?, style?, tooltip? } for holidays and events. */
  @Input()
  set dayDecorator(v: NpDayDecoratorFn | null | undefined) { this._dayDecorator.set(v ?? null); }
  get dayDecorator(): NpDayDecoratorFn | null { return this._dayDecorator(); }

  @Input({ transform: booleanAttribute })
  set showAdDates(v: boolean) { this._showAdDates.set(v); }
  get showAdDates(): boolean { return this._showAdDates(); }

  @Input({ transform: booleanAttribute })
  set showOtherMonths(v: boolean) { this._showOtherMonths.set(v); }
  get showOtherMonths(): boolean { return this._showOtherMonths(); }

  @Input({ transform: booleanAttribute })
  set showTodayButton(v: boolean) { this._showTodayButton.set(v); }
  get showTodayButton(): boolean { return this._showTodayButton(); }

  @Input({ transform: booleanAttribute })
  set showClearButton(v: boolean) { this._showClearButton.set(v); }
  get showClearButton(): boolean { return this._showClearButton(); }

  /** Popup: Cancel / OK buttons; the value changes only on OK. */
  @Input({ transform: booleanAttribute })
  set showConfirmButtons(v: boolean) { this._showConfirmButtons.set(v); }
  get showConfirmButtons(): boolean { return this._showConfirmButtons(); }

  /** Library format pattern for the field, default 'd MMMM yyyy'. */
  @Input()
  set displayFormat(v: string | null | undefined) { this._displayFormat.set(v || 'd MMMM yyyy'); }
  get displayFormat(): string { return this._displayFormat(); }

  @Input()
  set placeholder(v: string | null | undefined) { this._placeholder.set(typeof v === 'string' ? v : null); }
  get placeholder(): string | null { return this._placeholder(); }

  @Input({ transform: booleanAttribute })
  set disabled(v: boolean) { this._disabledInput.set(v); }
  get disabled(): boolean { return this._disabledInput() || this._disabledByForm(); }

  @Input({ transform: booleanAttribute })
  set readOnly(v: boolean) { this._readOnly.set(v); }
  get readOnly(): boolean { return this._readOnly(); }

  /** 'light' (default), 'dark' or 'auto' (follows prefers-color-scheme). */
  @Input()
  set theme(v: NpTheme | null | undefined) { this._theme.set(v === 'dark' || v === 'auto' ? v : 'light'); }
  get theme(): NpTheme { return this._theme(); }

  /** The day marked as today (default: today in Nepal). */
  @Input()
  set today(v: NpDateInput) { this._today.set(toNepaliDate(v)); }
  get today(): NepaliDate | null { return this._today(); }

  /** Theme values, written as --np-* custom properties on the host element. */
  @Input()
  set customTheme(v: NpThemeOptions | null | undefined) {
    const style = this.host.nativeElement.style;
    for (const [name] of themeVariables(this._customTheme())) style.removeProperty(name);
    this._customTheme.set(v ?? null);
    for (const [name, value] of themeVariables(v ?? null)) style.setProperty(name, value);
  }
  get customTheme(): NpThemeOptions | null { return this._customTheme(); }

  /** All settings, checked and complete (shared core). */
  readonly opts = computed<ResolvedOptions>(() => resolveOptions({
    mode: this._mode(),
    language: this._language(),
    devanagariDigits: this._devanagariDigits(),
    firstDayOfWeek: this._firstDayOfWeek(),
    weekendDays: this._weekendDays(),
    minDate: this._minDate(),
    maxDate: this._maxDate(),
    isDateDisabled: this._isDateDisabled(),
    dayDecorator: this._dayDecorator(),
    showAdDates: this._showAdDates(),
    showOtherMonths: this._showOtherMonths(),
    showTodayButton: this._showTodayButton(),
    showClearButton: this._showClearButton(),
    showConfirmButtons: this._showConfirmButtons(),
    displayFormat: this._displayFormat(),
    placeholder: this._placeholder(),
    disabled: this._disabledInput() || this._disabledByForm(),
    readOnly: this._readOnly(),
    theme: this._theme(),
    today: this._today(),
  }));

  /** Classes of the root element (theme preset, states). */
  protected rootClasses(popupMode: boolean): string {
    const o = this.opts();
    const cls = ['np-root', popupMode ? 'np-popup-mode' : 'np-inline-mode'];
    if (o.theme === 'dark') cls.push('np-dark');
    if (o.theme === 'auto') cls.push('np-auto');
    if (o.disabled) cls.push('np-is-disabled');
    if (o.readOnly) cls.push('np-is-readonly');
    return cls.join(' ');
  }

  /** Called when the mode input changes. */
  protected onModeChange(): void { /* overridden */ }
}
