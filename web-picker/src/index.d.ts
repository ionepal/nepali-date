// Types of @ionepal/nepali-date-picker (the <nepali-date-picker> Web Component).
import { NepaliDate, YMD } from '@ionepal/nepali-date';
import {
  DateInput, DayDecoration, PickerLanguage, PickerMode, PickerTheme, PickerThemeOptions,
} from './core.js';

export * from './core.js';
export { PICKER_CSS } from './styles.js';

export interface NepaliDateChangeDetail {
  value: NepaliDate | null;
  /** yyyy-MM-dd or null */
  iso: string | null;
  /** AD equivalent or null */
  ad: YMD | null;
}
export interface NepaliRangeChangeDetail {
  start: NepaliDate | null;
  end: NepaliDate | null;
  startIso: string | null;
  endIso: string | null;
  /** true when both start and end are set */
  complete: boolean;
}
export interface NepaliMonthChangeDetail { year: number; month: number }

export interface NepaliDatePickerEventMap extends HTMLElementEventMap {
  change: CustomEvent<NepaliDateChangeDetail>;
  rangechange: CustomEvent<NepaliRangeChangeDetail>;
  monthchange: CustomEvent<NepaliMonthChangeDetail>;
  open: CustomEvent<Record<string, never>>;
  close: CustomEvent<Record<string, never>>;
}

export class NepaliDatePickerElement extends HTMLElement {
  static readonly formAssociated: true;
  static readonly observedAttributes: string[];

  /** Selected date (single mode). Accepts a NepaliDate or an ISO text. */
  get value(): NepaliDate | null;
  set value(v: DateInput);
  /** Range mode: start and end (stored in order). */
  get rangeStart(): NepaliDate | null;
  set rangeStart(v: DateInput);
  get rangeEnd(): NepaliDate | null;
  set rangeEnd(v: DateInput);
  /** Submitted form value: yyyy-MM-dd, start/end, or ''. */
  readonly valueAsString: string;

  get mode(): PickerMode; set mode(v: PickerMode | null | undefined);
  get language(): PickerLanguage; set language(v: PickerLanguage | null | undefined);
  /** Getter gives the effective value; set null for the language default. */
  get devanagariDigits(): boolean; set devanagariDigits(v: boolean | null | undefined);
  get firstDayOfWeek(): number; set firstDayOfWeek(v: number | null | undefined);
  get weekendDays(): number[]; set weekendDays(v: readonly number[] | string | null | undefined);
  /** Getter gives the effective limit (library MIN/MAX by default). */
  get minDate(): NepaliDate; set minDate(v: DateInput);
  get maxDate(): NepaliDate; set maxDate(v: DateInput);
  get isDateDisabled(): ((date: NepaliDate) => boolean) | null;
  set isDateDisabled(v: ((date: NepaliDate) => boolean) | null | undefined);
  get dayDecorator(): ((date: NepaliDate) => DayDecoration | null | undefined) | null;
  set dayDecorator(v: ((date: NepaliDate) => DayDecoration | null | undefined) | null | undefined);
  get showAdDates(): boolean; set showAdDates(v: boolean | null | undefined);
  get showOtherMonths(): boolean; set showOtherMonths(v: boolean | null | undefined);
  get showTodayButton(): boolean; set showTodayButton(v: boolean | null | undefined);
  get showClearButton(): boolean; set showClearButton(v: boolean | null | undefined);
  /** Popup mode: Cancel / OK buttons; the value changes only on OK. */
  get showConfirmButtons(): boolean; set showConfirmButtons(v: boolean | null | undefined);
  get displayFormat(): string; set displayFormat(v: string | null | undefined);
  get placeholder(): string; set placeholder(v: string | null | undefined);
  get disabled(): boolean; set disabled(v: boolean | null | undefined);
  get readOnly(): boolean; set readOnly(v: boolean | null | undefined);
  get theme(): PickerTheme; set theme(v: PickerTheme | null | undefined);
  /** The day marked as today (default: today in Nepal). */
  get today(): NepaliDate; set today(v: DateInput);
  /** Input field with a popup calendar instead of an inline calendar. */
  get popup(): boolean; set popup(v: boolean | null | undefined);
  get required(): boolean; set required(v: boolean | null | undefined);
  /** Theme values written as --np-* variables on the picker. */
  get customTheme(): PickerThemeOptions | null; set customTheme(v: PickerThemeOptions | null | undefined);
  name: string;

  /** Popup mode: whether the popup is open. */
  open: boolean;
  /** Month shown. */
  readonly viewMonth: { year: number; month: number };
  readonly form: HTMLFormElement | null;
  readonly validity: ValidityState | undefined;
  readonly validationMessage: string;
  readonly willValidate: boolean;
  readonly labels: NodeList | readonly HTMLLabelElement[];
  checkValidity(): boolean;
  reportValidity(): boolean;
  goToMonth(year: number, month: number): void;
  show(): void;
  hide(returnFocus?: boolean): void;
  toggle(): void;

  addEventListener<K extends keyof NepaliDatePickerEventMap>(type: K, listener: (this: NepaliDatePickerElement, ev: NepaliDatePickerEventMap[K]) => unknown, options?: boolean | AddEventListenerOptions): void;
  addEventListener(type: string, listener: EventListenerOrEventListenerObject, options?: boolean | AddEventListenerOptions): void;
  removeEventListener<K extends keyof NepaliDatePickerEventMap>(type: K, listener: (this: NepaliDatePickerElement, ev: NepaliDatePickerEventMap[K]) => unknown, options?: boolean | EventListenerOptions): void;
  removeEventListener(type: string, listener: EventListenerOrEventListenerObject, options?: boolean | EventListenerOptions): void;
}

/** Registers the element (done on import for 'nepali-date-picker'); another tag name registers a subclass. */
export function defineNepaliDatePicker(tagName?: string): void;

declare global {
  interface HTMLElementTagNameMap {
    'nepali-date-picker': NepaliDatePickerElement;
  }
}
