// Types of the framework-free picker core ('@ionepal/nepali-date-picker/core').
import { NepaliDate, Lang, YMD } from '@ionepal/nepali-date';

export { NepaliDate };
export type PickerLanguage = Lang;
export type PickerMode = 'single' | 'range';
export type PickerTheme = 'light' | 'dark' | 'auto';
/** A date setting may be given as a NepaliDate, an ISO text (yyyy-MM-dd, Devanagari digits allowed) or {year, month, day}. */
export type DateInput = NepaliDate | string | YMD | null | undefined;

/** What dayDecorator may return for a day (holidays, events). */
export interface DayDecoration {
  /** Small text under the day number. */
  label?: string;
  /** Colour of a small dot on the day. */
  dotColor?: string;
  /** Extra class names (letters, digits, - and _); the Web Component also adds them as ::part() names. */
  cssClass?: string;
  /** Inline styles for the day cell, e.g. { color: 'red' }. */
  style?: Record<string, string>;
  /** Tooltip; also appended to the accessible name. */
  tooltip?: string;
}

/** Theme values (PICKER-SPEC §4); numbers for borderRadius, cellSize and fontSize mean px. */
export interface PickerThemeOptions {
  primaryColor?: string;
  onPrimaryColor?: string;
  backgroundColor?: string;
  surfaceColor?: string;
  textColor?: string;
  mutedTextColor?: string;
  weekendColor?: string;
  disabledColor?: string;
  rangeColor?: string;
  todayBorderColor?: string;
  borderColor?: string;
  borderRadius?: string | number;
  cellSize?: string | number;
  fontFamily?: string;
  fontSize?: string | number;
  shadow?: string;
  /** Same as shadow. */
  elevation?: string;
}

/** Settings of every picker (PICKER-SPEC §3). */
export interface PickerOptions {
  mode?: PickerMode;
  language?: PickerLanguage;
  /** null/undefined: true for ne and hi, false for en. */
  devanagariDigits?: boolean | null;
  firstDayOfWeek?: number;
  weekendDays?: readonly number[] | string;
  minDate?: DateInput;
  maxDate?: DateInput;
  isDateDisabled?: ((date: NepaliDate) => boolean) | null;
  dayDecorator?: ((date: NepaliDate) => DayDecoration | null | undefined) | null;
  showAdDates?: boolean;
  showOtherMonths?: boolean;
  showTodayButton?: boolean;
  showClearButton?: boolean;
  /** Cancel / OK in the popup; the value changes only on OK. */
  showConfirmButtons?: boolean;
  displayFormat?: string;
  placeholder?: string | null;
  disabled?: boolean;
  readOnly?: boolean;
  theme?: PickerTheme;
  /** The day marked as today; default NepaliDate.today() (Nepal time). */
  today?: DateInput;
}

export interface PickerStrings {
  today: string; clear: string; cancel: string; ok: string;
  placeholder: string; placeholderRange: string;
  previousMonth: string; nextMonth: string; previousYear: string; nextYear: string; previousYears: string; nextYears: string;
  chooseMonth: string; chooseYear: string; calendar: string; openCalendar: string; chooseDate: string; chooseRange: string;
  selected: string; rangeStart: string; rangeEnd: string; unavailable: string;
  invalidDate: string; outOfRange: string; required: string; to: string;
}

export interface ResolvedOptions {
  mode: PickerMode;
  language: PickerLanguage;
  devanagariDigits: boolean | null | undefined;
  useDevanagari: boolean;
  firstDayOfWeek: number;
  weekendDays: number[];
  minDate: DateInput;
  maxDate: DateInput;
  min: NepaliDate;
  max: NepaliDate;
  today: NepaliDate;
  isDateDisabled: ((date: NepaliDate) => boolean) | null;
  dayDecorator: ((date: NepaliDate) => DayDecoration | null | undefined) | null;
  showAdDates: boolean;
  showOtherMonths: boolean;
  showTodayButton: boolean;
  showClearButton: boolean;
  showConfirmButtons: boolean;
  displayFormat: string;
  placeholder: string | null;
  disabled: boolean;
  readOnly: boolean;
  theme: PickerTheme;
  strings: PickerStrings;
}

export interface Selection {
  value?: NepaliDate | null;
  rangeStart?: NepaliDate | null;
  rangeEnd?: NepaliDate | null;
  focus?: NepaliDate | null;
}

export interface DayCell {
  date: NepaliDate | null;
  iso: string;
  key: string;
  label: string;
  adLabel: string;
  ariaLabel: string;
  inMonth: boolean;
  hidden: boolean;
  today: boolean;
  selected: boolean;
  rangeStart: boolean;
  rangeEnd: boolean;
  inRange: boolean;
  disabled: boolean;
  weekend: boolean;
  focused: boolean;
  decoration: DayDecoration | null;
  /** ::part() names, e.g. ['day', 'day-selected']. */
  parts: string[];
  /** Class names, e.g. ['np-day', 'np-selected']. */
  classes: string[];
}

export interface WeekdayHeader { weekday: number; short: string; long: string; weekend: boolean }

export interface MonthView {
  year: number;
  month: number;
  title: string;
  adTitle: string;
  weekdays: WeekdayHeader[];
  /** Always 6 weeks of 7 days. */
  weeks: DayCell[][];
  canPrev: boolean;
  canNext: boolean;
}

export interface MonthItem { month: number; label: string; disabled: boolean; selected: boolean; current: boolean }
export interface MonthsView { year: number; title: string; months: MonthItem[]; canPrev: boolean; canNext: boolean }
export interface YearItem { year: number; label: string; disabled: boolean; selected: boolean; current: boolean }
export interface YearsView { pageStart: number; title: string; years: YearItem[]; canPrev: boolean; canNext: boolean }

export interface RangePickResult { start: NepaliDate; end: NepaliDate | null; complete: boolean }
export interface DateRange { start: NepaliDate | null; end: NepaliDate | null }
export type CommitResult =
  | { ok: true; value?: NepaliDate | null; start?: NepaliDate | null; end?: NepaliDate | null; error?: undefined }
  | { ok: false; error: 'invalid' | 'disabled' };

export interface Rect { left: number; top: number; bottom: number; width: number; height: number }

export const LANGUAGES: readonly PickerLanguage[];
export const STRINGS: Readonly<Record<PickerLanguage, Readonly<PickerStrings>>>;
export const AD_MONTH_NAMES: Readonly<Record<PickerLanguage, readonly string[]>>;
export const DEFAULTS: Readonly<PickerOptions>;
export const THEME_VARIABLES: Readonly<Record<keyof PickerThemeOptions, string>>;
export const YEAR_PAGE_SIZE: number;

export function toNepaliDate(value: unknown): NepaliDate | null;
export function sameDay(a: NepaliDate | null | undefined, b: NepaliDate | null | undefined): boolean;
export function toBool(value: unknown, fallback: boolean): boolean;
export function toWeekdays(value: unknown, fallback?: readonly number[]): number[];
export function resolveOptions(partial?: PickerOptions): ResolvedOptions;
export function localDigits(text: string | number, o: ResolvedOptions): string;
export function formatDate(date: NepaliDate | null, pattern: string | null | undefined, o: ResolvedOptions): string;
export function formatRange(start: NepaliDate | null, end: NepaliDate | null, o: ResolvedOptions): string;
export function dayName(date: NepaliDate, o: ResolvedOptions): string;
export function monthTitle(year: number, month: number, o: ResolvedOptions): string;
export function adMonthsTitle(year: number, month: number, o: ResolvedOptions): string;
export function isOutOfLimits(date: NepaliDate, o: ResolvedOptions): boolean;
export function isDisabled(date: NepaliDate | null, o: ResolvedOptions): boolean;
export function clamp(date: NepaliDate, o: ResolvedOptions): NepaliDate;
export function shiftMonth(year: number, month: number, delta: number): { year: number; month: number } | null;
export function isMonthInLimits(year: number, month: number, o: ResolvedOptions): boolean;
export function canShiftMonth(year: number, month: number, delta: number, o: ResolvedOptions): boolean;
export function initialView(o: ResolvedOptions, value?: NepaliDate | null): { year: number; month: number };
export function initialFocus(year: number, month: number, o: ResolvedOptions, preferred?: NepaliDate | null): NepaliDate;
export function classTokens(value: unknown): string[];
export function buildWeekdays(o: ResolvedOptions): WeekdayHeader[];
export function buildMonth(year: number, month: number, o: ResolvedOptions, sel?: Selection): MonthView;
export function buildMonths(year: number, o: ResolvedOptions, sel?: Selection, viewMonth?: number): MonthsView;
export function yearPageStart(year: number): number;
export function buildYears(pageStart: number, o: ResolvedOptions, sel?: Selection, viewYear?: number): YearsView;
export function rangePick(start: NepaliDate | null, end: NepaliDate | null, date: NepaliDate): RangePickResult;
export function orderRange(start: NepaliDate | null | undefined, end: NepaliDate | null | undefined): DateRange;
export function formValue(o: ResolvedOptions, value: NepaliDate | null, start: NepaliDate | null, end: NepaliDate | null): string | null;
export function keyMove(date: NepaliDate, key: string, shiftKey: boolean, o: ResolvedOptions): NepaliDate | null;
export function gridKeyMove(index: number, key: string, cols: number, count: number): number | null;
export function parseDate(text: string | null | undefined): NepaliDate | null;
export function parseRange(text: string | null | undefined): DateRange | null;
export function commitText(text: string | null | undefined, o: ResolvedOptions): CommitResult;
export function themeVariables(theme: PickerThemeOptions | null | undefined): [string, string][];
export function popupPlacement(anchor: Rect, popup: { width: number; height: number }, viewport: { width: number; height: number }, gap?: number): { placement: 'bottom' | 'top'; left: number };
