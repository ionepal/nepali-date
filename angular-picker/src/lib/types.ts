import type { NepaliDate } from '@ionepal/nepali-date';
import type {
  DayDecoration,
  PickerLanguage,
  PickerMode,
  PickerTheme,
  PickerThemeOptions,
} from '@ionepal/nepali-date-picker/core';

/** Value of a range picker (form value in range mode). */
export interface NpDateRange {
  start: NepaliDate | null;
  end: NepaliDate | null;
}

/** Form value: a NepaliDate (single mode), an NpDateRange (range mode) or null. */
export type NpDateValue = NepaliDate | NpDateRange | null;

/** Payload of monthChange. */
export interface NpMonthChange {
  year: number;
  month: number;
}

/** A date input may be a NepaliDate, yyyy-MM-dd text or {year, month, day}. */
export type NpDateInput = NepaliDate | string | { year: number; month: number; day: number } | null | undefined;

export type NpDayDecoration = DayDecoration;
export type NpThemeOptions = PickerThemeOptions;
export type NpLanguage = PickerLanguage;
export type NpMode = PickerMode;
export type NpTheme = PickerTheme;
export type NpDateDisabledFn = (date: NepaliDate) => boolean;
export type NpDayDecoratorFn = (date: NepaliDate) => DayDecoration | null | undefined;
