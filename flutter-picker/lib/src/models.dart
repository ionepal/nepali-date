// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import 'package:flutter/widgets.dart';
import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

/// Whether a picker chooses one date or a range.
enum NepaliPickerMode {
  /// One date (`value`, `onChanged`).
  single,

  /// A start and an end date, end ≥ start (`rangeStart`, `rangeEnd`, `onRangeChanged`).
  range,
}

/// A range of BS dates, both ends included; [end] is never before [start].
@immutable
class NepaliDateRange {
  /// Creates a range; the two ends are swapped if [end] is before [start].
  factory NepaliDateRange(NepaliDate start, NepaliDate end) =>
      end.isBefore(start) ? NepaliDateRange._(end, start) : NepaliDateRange._(start, end);

  const NepaliDateRange._(this.start, this.end);

  /// First day.
  final NepaliDate start;

  /// Last day (≥ [start]).
  final NepaliDate end;

  /// Number of days, both ends included.
  int get lengthInDays => start.daysUntil(end) + 1;

  /// Whether [date] is inside the range (ends included).
  bool contains(NepaliDate date) => !date.isBefore(start) && !date.isAfter(end);

  @override
  bool operator ==(Object other) => other is NepaliDateRange && other.start == start && other.end == end;

  @override
  int get hashCode => Object.hash(start, end);

  @override
  String toString() => 'NepaliDateRange($start – $end)';
}

/// Extra marks for one day, returned by a [NepaliDayDecorator]: holidays, events, notes.
@immutable
class NepaliDayDecoration {
  /// Creates a decoration; every part is optional.
  const NepaliDayDecoration({this.label, this.dotColor, this.textStyle, this.decoration, this.tooltip});

  /// Short text added to the day's accessible name (for example "Dashain").
  final String? label;

  /// A small dot under the day number.
  final Color? dotColor;

  /// Style merged into the day number's style (for example a holiday colour).
  final TextStyle? textStyle;

  /// Background of the cell when it is not selected.
  final BoxDecoration? decoration;

  /// Text shown on long press / hover.
  final String? tooltip;
}

/// Returns `true` for days that cannot be chosen.
typedef NepaliDatePredicate = bool Function(NepaliDate date);

/// Returns extra marks for a day, or `null` for none.
typedef NepaliDayDecorator = NepaliDayDecoration? Function(NepaliDate date);

/// Called when the selected range changes; [end] is `null` after the first tap of a new range.
typedef NepaliRangeChanged = void Function(NepaliDate? start, NepaliDate? end);

/// Called when the picker shows another month.
typedef NepaliMonthChanged = void Function(int year, int month);

/// Digit and text helpers shared by the widgets. Not part of the public API.
abstract final class PickerText {
  /// Whether Devanagari digits are used: [devanagariDigits] if given, else `true` for `ne` and `hi`.
  static bool useDevanagari(String language, bool? devanagariDigits) => devanagariDigits ?? language != 'en';

  /// Writes the digits of [text] in Devanagari or ASCII.
  static String digits(String text, bool devanagari) => devanagari ? toDevanagari(text) : toAsciiDigits(text);

  /// Formats [date] with the library's [NepaliDate.format], then applies the digit choice.
  static String format(NepaliDate date, String pattern, String language, bool devanagari) =>
      digits(date.format(pattern, language), devanagari);

  /// Whether [date] is inside [min]–[max].
  static bool inLimits(NepaliDate date, NepaliDate min, NepaliDate max) => !date.isBefore(min) && !date.isAfter(max);
}
