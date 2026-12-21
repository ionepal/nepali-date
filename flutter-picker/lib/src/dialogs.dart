// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import 'dart:math' as math;

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

import 'calendar_picker.dart';
import 'models.dart';
import 'strings.dart';
import 'theme.dart';

/// Shows a Bikram Sambat date picker in a Material dialog (or a bottom sheet with
/// [useBottomSheet]) and returns the chosen date, or `null` if the user cancelled
/// (or cleared the date and pressed OK).
///
/// The settings are those of [NepaliCalendarPicker]; [initialDate] is the date selected when the
/// dialog opens. [onOpen] and [onClose] are called when the dialog opens and closes.
///
/// ```dart
/// final date = await showNepaliDatePicker(context: context, language: 'en');
/// ```
Future<NepaliDate?> showNepaliDatePicker({
  required BuildContext context,
  NepaliDate? initialDate,
  String language = 'ne',
  bool? devanagariDigits,
  int firstDayOfWeek = 0,
  List<int> weekendDays = const [6],
  NepaliDate? minDate,
  NepaliDate? maxDate,
  NepaliDatePredicate? isDateDisabled,
  NepaliDayDecorator? dayDecorator,
  bool showAdDates = false,
  bool showOtherMonths = true,
  bool showTodayButton = true,
  bool showClearButton = false,
  NepaliDatePickerThemeData? theme,
  NepaliPickerStrings? strings,
  NepaliDate? currentDate,
  String? helpText,
  NepaliMonthChanged? onMonthChanged,
  VoidCallback? onOpen,
  VoidCallback? onClose,
  bool useBottomSheet = false,
  bool barrierDismissible = true,
  bool useRootNavigator = true,
}) async {
  final result = await openNepaliPickerDialog(
    context: context,
    mode: NepaliPickerMode.single,
    value: initialDate,
    language: language,
    devanagariDigits: devanagariDigits,
    firstDayOfWeek: firstDayOfWeek,
    weekendDays: weekendDays,
    minDate: minDate,
    maxDate: maxDate,
    isDateDisabled: isDateDisabled,
    dayDecorator: dayDecorator,
    showAdDates: showAdDates,
    showOtherMonths: showOtherMonths,
    showTodayButton: showTodayButton,
    showClearButton: showClearButton,
    theme: theme,
    strings: strings,
    currentDate: currentDate,
    helpText: helpText,
    onMonthChanged: onMonthChanged,
    onOpen: onOpen,
    onClose: onClose,
    useBottomSheet: useBottomSheet,
    barrierDismissible: barrierDismissible,
    useRootNavigator: useRootNavigator,
  );
  return result?.start;
}

/// Shows a Bikram Sambat range picker in a Material dialog (or a bottom sheet with
/// [useBottomSheet]) and returns the chosen range, or `null` if the user cancelled.
///
/// The first tap sets the start, the second the end (the two swap if the second is earlier),
/// a third tap starts a new range. If only a start is chosen when OK is pressed, the range is
/// that one day.
Future<NepaliDateRange?> showNepaliDateRangePicker({
  required BuildContext context,
  NepaliDateRange? initialRange,
  String language = 'ne',
  bool? devanagariDigits,
  int firstDayOfWeek = 0,
  List<int> weekendDays = const [6],
  NepaliDate? minDate,
  NepaliDate? maxDate,
  NepaliDatePredicate? isDateDisabled,
  NepaliDayDecorator? dayDecorator,
  bool showAdDates = false,
  bool showOtherMonths = true,
  bool showTodayButton = true,
  bool showClearButton = false,
  NepaliDatePickerThemeData? theme,
  NepaliPickerStrings? strings,
  NepaliDate? currentDate,
  String? helpText,
  NepaliMonthChanged? onMonthChanged,
  VoidCallback? onOpen,
  VoidCallback? onClose,
  bool useBottomSheet = false,
  bool barrierDismissible = true,
  bool useRootNavigator = true,
}) async {
  final result = await openNepaliPickerDialog(
    context: context,
    mode: NepaliPickerMode.range,
    rangeStart: initialRange?.start,
    rangeEnd: initialRange?.end,
    language: language,
    devanagariDigits: devanagariDigits,
    firstDayOfWeek: firstDayOfWeek,
    weekendDays: weekendDays,
    minDate: minDate,
    maxDate: maxDate,
    isDateDisabled: isDateDisabled,
    dayDecorator: dayDecorator,
    showAdDates: showAdDates,
    showOtherMonths: showOtherMonths,
    showTodayButton: showTodayButton,
    showClearButton: showClearButton,
    theme: theme,
    strings: strings,
    currentDate: currentDate,
    helpText: helpText,
    onMonthChanged: onMonthChanged,
    onOpen: onOpen,
    onClose: onClose,
    useBottomSheet: useBottomSheet,
    barrierDismissible: barrierDismissible,
    useRootNavigator: useRootNavigator,
  );
  final start = result?.start;
  if (start == null) return null;
  return NepaliDateRange(start, result!.end ?? start);
}

/// The result of [openNepaliPickerDialog]: `null` means cancelled; a record with `start == null`
/// means the selection was cleared. In single mode the date is in `start`.
typedef NepaliPickerDialogResult = ({NepaliDate? start, NepaliDate? end});

/// Opens the picker dialog and tells "cancelled" (`null`) apart from "cleared" (a record of
/// nulls). Used by [showNepaliDatePicker], [showNepaliDateRangePicker] and the date field;
/// apps normally call those instead.
Future<NepaliPickerDialogResult?> openNepaliPickerDialog({
  required BuildContext context,
  required NepaliPickerMode mode,
  NepaliDate? value,
  NepaliDate? rangeStart,
  NepaliDate? rangeEnd,
  String language = 'ne',
  bool? devanagariDigits,
  int firstDayOfWeek = 0,
  List<int> weekendDays = const [6],
  NepaliDate? minDate,
  NepaliDate? maxDate,
  NepaliDatePredicate? isDateDisabled,
  NepaliDayDecorator? dayDecorator,
  bool showAdDates = false,
  bool showOtherMonths = true,
  bool showTodayButton = true,
  bool showClearButton = false,
  NepaliDatePickerThemeData? theme,
  NepaliPickerStrings? strings,
  NepaliDate? currentDate,
  String? helpText,
  NepaliMonthChanged? onMonthChanged,
  VoidCallback? onOpen,
  VoidCallback? onClose,
  bool useBottomSheet = false,
  bool barrierDismissible = true,
  bool useRootNavigator = true,
}) async {
  final content = _NepaliPickerDialogContent(
    mode: mode,
    value: value,
    rangeStart: rangeStart,
    rangeEnd: rangeEnd,
    language: language,
    devanagariDigits: devanagariDigits,
    firstDayOfWeek: firstDayOfWeek,
    weekendDays: weekendDays,
    minDate: minDate,
    maxDate: maxDate,
    isDateDisabled: isDateDisabled,
    dayDecorator: dayDecorator,
    showAdDates: showAdDates,
    showOtherMonths: showOtherMonths,
    showTodayButton: showTodayButton,
    showClearButton: showClearButton,
    theme: theme,
    strings: strings,
    currentDate: currentDate,
    helpText: helpText,
    onMonthChanged: onMonthChanged,
  );
  onOpen?.call();
  NepaliPickerDialogResult? result;
  if (useBottomSheet) {
    final t = NepaliDatePickerThemeData.resolve(context, theme);
    result = await showModalBottomSheet<NepaliPickerDialogResult>(
      context: context,
      isScrollControlled: true,
      isDismissible: barrierDismissible,
      useRootNavigator: useRootNavigator,
      backgroundColor: t.backgroundColor,
      elevation: t.elevation ?? 6,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.vertical(top: Radius.circular(t.borderRadius!))),
      builder: (context) => SafeArea(child: SingleChildScrollView(child: Center(child: content))),
    );
  } else {
    result = await showDialog<NepaliPickerDialogResult>(
      context: context,
      barrierDismissible: barrierDismissible,
      useRootNavigator: useRootNavigator,
      builder: (context) {
        final t = NepaliDatePickerThemeData.resolve(context, theme);
        return Dialog(
          backgroundColor: t.backgroundColor,
          surfaceTintColor: Colors.transparent,
          elevation: t.elevation ?? 6,
          shadowColor: t.shadowColor,
          insetPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 24),
          clipBehavior: Clip.antiAlias,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(t.borderRadius!),
            side: BorderSide(color: t.borderColor!),
          ),
          child: SingleChildScrollView(child: content),
        );
      },
    );
  }
  onClose?.call();
  return result;
}

class _NepaliPickerDialogContent extends StatefulWidget {
  const _NepaliPickerDialogContent({
    required this.mode,
    required this.value,
    required this.rangeStart,
    required this.rangeEnd,
    required this.language,
    required this.devanagariDigits,
    required this.firstDayOfWeek,
    required this.weekendDays,
    required this.minDate,
    required this.maxDate,
    required this.isDateDisabled,
    required this.dayDecorator,
    required this.showAdDates,
    required this.showOtherMonths,
    required this.showTodayButton,
    required this.showClearButton,
    required this.theme,
    required this.strings,
    required this.currentDate,
    required this.helpText,
    required this.onMonthChanged,
  });

  final NepaliPickerMode mode;
  final NepaliDate? value, rangeStart, rangeEnd, minDate, maxDate, currentDate;
  final String language;
  final bool? devanagariDigits;
  final int firstDayOfWeek;
  final List<int> weekendDays;
  final NepaliDatePredicate? isDateDisabled;
  final NepaliDayDecorator? dayDecorator;
  final bool showAdDates, showOtherMonths, showTodayButton, showClearButton;
  final NepaliDatePickerThemeData? theme;
  final NepaliPickerStrings? strings;
  final String? helpText;
  final NepaliMonthChanged? onMonthChanged;

  @override
  State<_NepaliPickerDialogContent> createState() => _NepaliPickerDialogContentState();
}

class _NepaliPickerDialogContentState extends State<_NepaliPickerDialogContent> {
  NepaliDate? _value, _start, _end;

  bool get _range => widget.mode == NepaliPickerMode.range;

  @override
  void initState() {
    super.initState();
    _value = widget.value;
    _start = widget.rangeStart;
    _end = widget.rangeEnd;
    if (_start != null && _end != null && _end!.isBefore(_start!)) {
      final s = _start;
      _start = _end;
      _end = s;
    }
  }

  @override
  Widget build(BuildContext context) {
    final t = NepaliDatePickerThemeData.resolve(context, widget.theme);
    final s = widget.strings ?? NepaliPickerStrings.of(widget.language);
    final deva = PickerText.useDevanagari(widget.language, widget.devanagariDigits);
    String fmt(NepaliDate d) => PickerText.format(d, 'd MMMM yyyy', widget.language, deva);
    final String summary;
    if (_range) {
      summary = _start == null ? '–' : '${fmt(_start!)} – ${_end == null ? '…' : fmt(_end!)}';
    } else {
      summary = _value == null ? '–' : PickerText.format(_value!, 'EEE, d MMMM yyyy', widget.language, deva);
    }
    final base = TextStyle(fontFamily: t.fontFamily, color: t.textColor);
    final width = 7 * t.cellSize! + 16;

    return SizedBox(
      width: math.max(width, 280),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: double.infinity,
            padding: const EdgeInsets.fromLTRB(20, 16, 20, 12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  widget.helpText ?? (_range ? s.selectRange : s.selectDate),
                  style: base.copyWith(fontSize: (t.fontSize ?? 15) - 2, color: t.mutedTextColor),
                ),
                const SizedBox(height: 6),
                Semantics(
                  liveRegion: true,
                  child: Text(
                    summary,
                    key: const ValueKey('nepali-dialog-summary'),
                    style: base.copyWith(fontSize: (t.fontSize ?? 15) + 7, fontWeight: FontWeight.w600),
                  ),
                ),
              ],
            ),
          ),
          Divider(height: 1, color: t.borderColor),
          NepaliCalendarPicker(
            decorated: false,
            autofocus: true,
            mode: widget.mode,
            value: _value,
            rangeStart: _start,
            rangeEnd: _end,
            language: widget.language,
            devanagariDigits: widget.devanagariDigits,
            firstDayOfWeek: widget.firstDayOfWeek,
            weekendDays: widget.weekendDays,
            minDate: widget.minDate,
            maxDate: widget.maxDate,
            isDateDisabled: widget.isDateDisabled,
            dayDecorator: widget.dayDecorator,
            showAdDates: widget.showAdDates,
            showOtherMonths: widget.showOtherMonths,
            showTodayButton: widget.showTodayButton,
            showClearButton: widget.showClearButton,
            theme: widget.theme,
            strings: widget.strings,
            currentDate: widget.currentDate,
            onMonthChanged: widget.onMonthChanged,
            onChanged: (d) => setState(() => _value = d),
            onRangeChanged: (a, b) => setState(() {
              _start = a;
              _end = b;
            }),
            footerActions: [
              TextButton(
                key: const ValueKey('nepali-dialog-cancel'),
                onPressed: () => Navigator.of(context).pop(),
                child: Text(s.cancel),
              ),
              TextButton(
                key: const ValueKey('nepali-dialog-ok'),
                onPressed: () => Navigator.of(context).pop<NepaliPickerDialogResult>(
                  _range ? (start: _start, end: _end) : (start: _value, end: null),
                ),
                child: Text(s.ok),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
