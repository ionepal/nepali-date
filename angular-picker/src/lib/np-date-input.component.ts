import {
  ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, EventEmitter, Input, OnDestroy, Output, ViewChild,
  ViewEncapsulation, booleanAttribute, computed, forwardRef, inject, signal,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import {
  AbstractControl, ControlValueAccessor, NG_VALIDATORS, NG_VALUE_ACCESSOR, ValidationErrors, Validator,
} from '@angular/forms';
import type { NepaliDate } from '@ionepal/nepali-date';
import { commitText, formatDate, formatRange, orderRange, popupPlacement, sameDay, toNepaliDate } from '@ionepal/nepali-date-picker/core';
import { NpDatePickerComponent } from './np-date-picker.component';
import { NpPickerBase } from './np-picker-base';
import type { NpDateInput, NpDateRange, NpDateValue, NpMonthChange } from './types';

/**
 * <np-date-input>: text field with a popup Bikram Sambat calendar (no CDK: the popup is positioned with CSS
 * below or above the field). ControlValueAccessor (NepaliDate | null, or { start, end } in range mode) and
 * Validator (errors npDateInvalid / npDateUnavailable while the typed text is not an allowed date).
 */
@Component({
  selector: 'np-date-input',
  standalone: true,
  imports: [NpDatePickerComponent],
  templateUrl: './np-date-input.component.html',
  styleUrls: ['./np-date-picker.css'],
  encapsulation: ViewEncapsulation.ShadowDom,
  changeDetection: ChangeDetectionStrategy.OnPush,
  exportAs: 'npDateInput',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => NpDateInputComponent), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => NpDateInputComponent), multi: true },
  ],
})
export class NpDateInputComponent extends NpPickerBase implements ControlValueAccessor, Validator, OnDestroy {
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly document = inject(DOCUMENT);

  @ViewChild('input', { static: true }) private inputRef!: ElementRef<HTMLInputElement>;
  @ViewChild('field', { static: true }) private fieldRef!: ElementRef<HTMLElement>;
  @ViewChild('popup') private popupRef?: ElementRef<HTMLElement>;
  @ViewChild(NpDatePickerComponent) private picker?: NpDatePickerComponent;

  // committed value
  protected readonly _value = signal<NepaliDate | null>(null);
  protected readonly _start = signal<NepaliDate | null>(null);
  protected readonly _end = signal<NepaliDate | null>(null);
  // selection shown in the open popup
  protected readonly draftValue = signal<NepaliDate | null>(null);
  protected readonly draftStart = signal<NepaliDate | null>(null);
  protected readonly draftEnd = signal<NepaliDate | null>(null);

  readonly isOpen = signal(false);
  readonly error = signal<'invalid' | 'disabled' | null>(null);
  readonly placement = signal<'bottom' | 'top'>('bottom');
  readonly popupLeft = signal(0);
  protected readonly _required = signal(false);
  protected readonly _ariaLabel = signal<string | null>(null);

  private lastWritten: unknown = null;
  private onChange: (value: NpDateValue) => void = () => {};
  private onTouchedFn: () => void = () => {};
  private onValidatorChange: () => void = () => {};
  private listening = false;

  private readonly onDocPointer = (e: Event): void => {
    if (this.isOpen() && !e.composedPath().includes(this.host.nativeElement)) this.close(false);
  };
  private readonly onWindowChange = (): void => { if (this.isOpen()) this.position(); };

  /** Selected date (single mode). */
  @Input()
  set value(v: NpDateInput) { this._value.set(toNepaliDate(v)); this.error.set(null); }
  get value(): NepaliDate | null { return this._value(); }

  @Input()
  set rangeStart(v: NpDateInput) { this.setRange(toNepaliDate(v), this._end()); }
  get rangeStart(): NepaliDate | null { return this._start(); }

  @Input()
  set rangeEnd(v: NpDateInput) { this.setRange(this._start(), toNepaliDate(v)); }
  get rangeEnd(): NepaliDate | null { return this._end(); }

  /** Marks the field as required for assistive technology (use Validators.required for validation). */
  @Input({ transform: booleanAttribute })
  set required(v: boolean) { this._required.set(v); }
  get required(): boolean { return this._required(); }

  /** Accessible name of the field (default: "Choose date" in the picker's language). */
  @Input()
  set ariaLabel(v: string | null | undefined) { this._ariaLabel.set(v || null); }
  get ariaLabel(): string | null { return this._ariaLabel(); }

  @Output() readonly valueChange = new EventEmitter<NepaliDate | null>();
  @Output() readonly dateChange = new EventEmitter<NepaliDate | null>();
  /** Range mode: emitted when a complete range is chosen, typed or cleared. */
  @Output() readonly rangeChange = new EventEmitter<NpDateRange>();
  @Output() readonly rangeStartChange = new EventEmitter<NepaliDate | null>();
  @Output() readonly rangeEndChange = new EventEmitter<NepaliDate | null>();
  @Output() readonly monthChange = new EventEmitter<NpMonthChange>();
  @Output() readonly opened = new EventEmitter<void>();
  @Output() readonly closed = new EventEmitter<void>();

  readonly rootClass = computed(() => this.rootClasses(true));
  readonly fieldText = computed(() => {
    const o = this.opts();
    return o.mode === 'range' ? formatRange(this._start(), this._end(), o) : formatDate(this._value(), o.displayFormat, o);
  });
  readonly placeholderText = computed(() => {
    const own = this._placeholder();
    if (own !== null) return own;
    const o = this.opts();
    return o.mode === 'range' ? o.strings.placeholderRange : o.strings.placeholder;
  });
  readonly accessibleName = computed(() => {
    const o = this.opts();
    return this._ariaLabel() || (o.mode === 'range' ? o.strings.chooseRange : o.strings.chooseDate);
  });
  readonly dialogLabel = computed(() => {
    const o = this.opts();
    return o.mode === 'range' ? o.strings.chooseRange : o.strings.chooseDate;
  });

  // ---------------------------------------------------------------- ControlValueAccessor / Validator

  writeValue(value: unknown): void {
    this.lastWritten = value;
    this.applyWritten();
    this.cdr.markForCheck();
  }
  registerOnChange(fn: (value: NpDateValue) => void): void { this.onChange = fn; }
  registerOnTouched(fn: () => void): void { this.onTouchedFn = fn; }
  setDisabledState(isDisabled: boolean): void {
    this._disabledByForm.set(isDisabled);
    if (isDisabled) this.close(false);
    this.cdr.markForCheck();
  }
  validate(_control: AbstractControl): ValidationErrors | null {
    const e = this.error();
    if (e === 'invalid') return { npDateInvalid: true };
    if (e === 'disabled') return { npDateUnavailable: true };
    return null;
  }
  registerOnValidatorChange(fn: () => void): void { this.onValidatorChange = fn; }

  protected override onModeChange(): void { this.applyWritten(); }

  private applyWritten(): void {
    const v = this.lastWritten;
    if (this._mode() === 'range') {
      const r = v && typeof v === 'object' && 'start' in v ? (v as { start?: unknown; end?: unknown }) : null;
      this.setRange(toNepaliDate(r ? r.start : null), toNepaliDate(r ? r.end : null));
    } else {
      this._value.set(toNepaliDate(v));
    }
    this.setError(null);
    this.syncInputText();
  }

  // ---------------------------------------------------------------- popup

  /** Open the popup calendar. */
  open(): void {
    const o = this.opts();
    if (this.isOpen() || o.disabled || o.readOnly) return;
    this.draftValue.set(this._value());
    this.draftStart.set(this._start());
    this.draftEnd.set(this._end());
    this.placement.set('bottom');
    this.popupLeft.set(0);
    this.isOpen.set(true);
    this.cdr.detectChanges();
    this.position();
    if (!this.listening) {
      this.document.addEventListener('pointerdown', this.onDocPointer, true);
      const win = this.document.defaultView;
      if (win) {
        win.addEventListener('resize', this.onWindowChange);
        win.addEventListener('scroll', this.onWindowChange, true);
      }
      this.listening = true;
    }
    if (this.picker) this.picker.focusActiveDay();
    this.opened.emit();
  }

  /** Close the popup; focus returns to the field unless returnFocus is false. */
  close(returnFocus = true): void {
    if (!this.isOpen()) return;
    this.isOpen.set(false);
    this.removeListeners();
    this.cdr.markForCheck();
    if (returnFocus) this.inputRef.nativeElement.focus();
    this.closed.emit();
  }

  toggle(): void { if (this.isOpen()) this.close(); else this.open(); }

  ngOnDestroy(): void { this.removeListeners(); }

  // ---------------------------------------------------------------- events from the field and the calendar

  onTyping(): void { /* the text is applied on change (blur) or Enter */ }

  onInputKeydown(e: KeyboardEvent): void {
    if (e.key === 'ArrowDown' && !this.isOpen()) { e.preventDefault(); this.open(); return; }
    if (e.key === 'Enter') { e.preventDefault(); this.commitTyped(); return; }
    if (e.key === 'Escape' && this.isOpen()) { e.preventDefault(); e.stopPropagation(); this.close(); }
  }

  onBlur(): void { this.onTouchedFn(); }

  /** Apply the typed text (yyyy-MM-dd, yyyy/MM/dd, Devanagari digits, "5 Jestha 2082", ranges "a – b"). */
  commitTyped(): void {
    const o = this.opts();
    if (o.readOnly || o.disabled) return;
    const r = commitText(this.inputRef.nativeElement.value, o);
    if (!r.ok) { this.setError(r.error); return; }
    this.setError(null);
    if (o.mode === 'range') this.commitRange(r.start ?? null, r.end ?? null);
    else this.commitValue(r.value ?? null);
    this.syncInputText();
  }

  onPickedDate(d: NepaliDate | null): void {
    this.draftValue.set(d);
    if (!this.opts().showConfirmButtons) {
      this.commitValue(d);
      this.close();
    }
  }

  onPickedRange(r: NpDateRange): void {
    this.draftStart.set(r.start);
    this.draftEnd.set(r.end);
    if (!this.opts().showConfirmButtons && r.start && r.end) {
      this.commitRange(r.start, r.end);
      this.close();
    }
  }

  onCleared(): void {
    if (this.opts().mode === 'range') this.commitRange(null, null); else this.commitValue(null);
    this.close();
  }

  onConfirm(): void {
    if (this.opts().mode === 'range') this.commitRange(this.draftStart(), this.draftEnd());
    else this.commitValue(this.draftValue());
    this.close();
  }

  // ---------------------------------------------------------------- helpers

  private commitValue(d: NepaliDate | null): void {
    this.setError(null);
    if (sameDay(d, this._value())) { this.syncInputText(); return; }
    this._value.set(d);
    this.syncInputText();
    this.onChange(d);
    this.valueChange.emit(d);
    this.dateChange.emit(d);
  }

  private commitRange(start: NepaliDate | null, end: NepaliDate | null): void {
    this.setError(null);
    const r = orderRange(start, end);
    if (sameDay(r.start, this._start()) && sameDay(r.end, this._end())) { this.syncInputText(); return; }
    this._start.set(r.start);
    this._end.set(r.end);
    this.syncInputText();
    const range: NpDateRange = { start: r.start, end: r.end };
    this.onChange(range);
    this.rangeChange.emit(range);
    this.rangeStartChange.emit(range.start);
    this.rangeEndChange.emit(range.end);
  }

  private setRange(start: NepaliDate | null, end: NepaliDate | null): void {
    const r = orderRange(start, end);
    this._start.set(r.start);
    this._end.set(r.end);
  }

  private setError(e: 'invalid' | 'disabled' | null): void {
    if (this.error() === e) return;
    this.error.set(e);
    this.onValidatorChange();
  }

  /** The [value] binding only writes when the text changes; after a commit the field must show the formatted value. */
  private syncInputText(): void {
    const input = this.inputRef?.nativeElement;
    if (input && input.value !== this.fieldText()) input.value = this.fieldText();
  }

  private position(): void {
    const pop = this.popupRef?.nativeElement;
    const field = this.fieldRef.nativeElement;
    const win = this.document.defaultView;
    if (!pop || !win) return;
    const a = field.getBoundingClientRect();
    const p = pop.getBoundingClientRect();
    const place = popupPlacement(a, { width: p.width, height: p.height }, { width: win.innerWidth, height: win.innerHeight });
    this.placement.set(place.placement);
    this.popupLeft.set(place.left);
    this.cdr.markForCheck();
  }

  private removeListeners(): void {
    if (!this.listening) return;
    this.document.removeEventListener('pointerdown', this.onDocPointer, true);
    const win = this.document.defaultView;
    if (win) {
      win.removeEventListener('resize', this.onWindowChange);
      win.removeEventListener('scroll', this.onWindowChange, true);
    }
    this.listening = false;
  }
}
