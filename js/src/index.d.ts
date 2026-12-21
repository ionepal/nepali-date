// Types for @ionepal/nepali-date. See SPEC.md for the exact behaviour of every function.
export type Lang = 'en' | 'ne' | 'hi';
export interface YMD { year: number; month: number; day: number }
export interface Period { years: number; months: number; days: number }

export const DATA_VERSION: string;
export const FIRST_YEAR: number;
export const LAST_YEAR: number;
/** "Surya-Dhruva 1.0": the calendar standard every date follows. */
export const CALENDAR_RULE: string;
export const MONTH_NAMES: Readonly<Record<Lang, readonly string[]>>;
export const WEEKDAY_NAMES: Readonly<Record<Lang, readonly string[]>>;
export const WEEKDAY_SHORT_NAMES: Readonly<Record<Lang, readonly string[]>>;

export class NepaliDateError extends RangeError {}

export class NepaliDate {
  constructor(year: number, month: number, day: number);
  static of(year: number, month: number, day: number): NepaliDate;
  static isValid(year: number, month: number, day: number): boolean;
  static fromJdn(jdn: number): NepaliDate;
  /** AD as numbers (Gregorian from 1582-10-15, Julian before), or a Date (its UTC calendar day). */
  static fromAd(year: number, month: number, day: number): NepaliDate;
  static fromAd(date: Date): NepaliDate;
  /** Today in Nepal (UTC + 5:45). */
  static today(nowMs?: number): NepaliDate;
  /** yyyy-MM-dd, yyyy/MM/dd or yyyy.MM.dd, ASCII or Devanagari digits. */
  static parse(text: string): NepaliDate;
  static readonly MIN: NepaliDate;
  static readonly MAX: NepaliDate;
  static fiscalYearStart(fiscalYear: number): NepaliDate;
  static fiscalYearEnd(fiscalYear: number): NepaliDate;
  /** Weeks of the month, Sunday first, null outside the month. */
  static monthGrid(year: number, month: number): (NepaliDate | null)[][];

  readonly year: number;
  readonly month: number;
  readonly day: number;
  /** 0 = Sunday ... 6 = Saturday */
  readonly weekday: number;
  readonly dayOfYear: number;
  readonly fiscalYear: number;
  readonly fiscalQuarter: 1 | 2 | 3 | 4;
  lengthOfMonth(): number;
  lengthOfYear(): number;
  toJdn(): number;
  toAd(): YMD;
  /** A Date at 00:00 UTC of the same day. */
  toNative(): Date;
  toString(): string;
  toJSON(): string;
  valueOf(): number;

  plusDays(n: number): NepaliDate;
  minusDays(n: number): NepaliDate;
  plusWeeks(n: number): NepaliDate;
  minusWeeks(n: number): NepaliDate;
  /** The day is clamped to the last day of the new month. */
  plusMonths(n: number): NepaliDate;
  minusMonths(n: number): NepaliDate;
  plusYears(n: number): NepaliDate;
  minusYears(n: number): NepaliDate;
  withDay(day: number): NepaliDate;
  withMonth(month: number): NepaliDate;
  withYear(year: number): NepaliDate;
  firstDayOfMonth(): NepaliDate;
  lastDayOfMonth(): NepaliDate;
  firstDayOfYear(): NepaliDate;
  lastDayOfYear(): NepaliDate;

  compareTo(other: NepaliDate): -1 | 0 | 1;
  equals(other: unknown): boolean;
  isBefore(other: NepaliDate): boolean;
  isAfter(other: NepaliDate): boolean;
  daysUntil(end: NepaliDate): number;
  periodUntil(end: NepaliDate): Period;
  monthsUntil(end: NepaliDate): number;
  yearsUntil(end: NepaliDate): number;

  fiscalYearLabel(lang?: Lang): string;
  monthName(lang?: Lang): string;
  weekdayName(lang?: Lang): string;
  /** Tokens: yyyy yy MMMM MM M dd d EEEE EEE; 'quoted text' copied. */
  format(pattern: string, lang?: Lang): string;
}

export function daysInMonth(year: number, month: number): number;
export function daysInYear(year: number): number;
export function isValidBs(year: number, month: number, day: number): boolean;
export function jdnFromAd(year: number, month: number, day: number): number;
export function adFromJdn(jdn: number): YMD;
export function adToBs(year: number, month: number, day: number): YMD;
export function bsToAd(year: number, month: number, day: number): YMD;
export function weekdayOfJdn(jdn: number): number;
export function toDevanagari(text: string): string;
export function toAsciiDigits(text: string): string;
export default NepaliDate;
