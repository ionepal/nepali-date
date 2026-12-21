// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

import 'models.dart';
import 'strings.dart';
import 'theme.dart';

enum _View { days, months, years }

/// An always-visible Bikram Sambat calendar: a month view with quick month and year
/// navigation, for one date or a range.
///
/// Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed
/// Jyotis Patro calendar standard built on the Surya Siddhanta.
///
/// ```dart
/// NepaliCalendarPicker(
///   value: selected,
///   language: 'en',
///   onChanged: (date) => setState(() => selected = date),
/// )
/// ```
///
/// The picker keeps its own selection, starting from [value] (or [rangeStart]/[rangeEnd]) and
/// following later changes of those parameters; every change made by the user is reported
/// through [onChanged] or [onRangeChanged].
class NepaliCalendarPicker extends StatefulWidget {
  /// Creates an inline picker. Every parameter is optional.
  const NepaliCalendarPicker({
    super.key,
    this.value,
    this.mode = NepaliPickerMode.single,
    this.rangeStart,
    this.rangeEnd,
    this.language = 'ne',
    this.devanagariDigits,
    this.firstDayOfWeek = 0,
    this.weekendDays = const [6],
    this.minDate,
    this.maxDate,
    this.isDateDisabled,
    this.dayDecorator,
    this.showAdDates = false,
    this.showOtherMonths = true,
    this.showTodayButton = true,
    this.showClearButton = false,
    this.disabled = false,
    this.readOnly = false,
    this.theme,
    this.strings,
    this.currentDate,
    this.onChanged,
    this.onRangeChanged,
    this.onMonthChanged,
    this.footerActions,
    this.decorated = true,
    this.autofocus = false,
  }) : assert(firstDayOfWeek >= 0 && firstDayOfWeek <= 6, 'firstDayOfWeek must be 0 (Sunday) to 6 (Saturday)');

  /// The selected date (single mode).
  final NepaliDate? value;

  /// [NepaliPickerMode.single] (default) or [NepaliPickerMode.range].
  final NepaliPickerMode mode;

  /// The first day of the selected range (range mode).
  final NepaliDate? rangeStart;

  /// The last day of the selected range (range mode); swapped with [rangeStart] if earlier.
  final NepaliDate? rangeEnd;

  /// `en`, `ne` (default) or `hi`: month and weekday names, buttons and accessibility labels.
  final String language;

  /// Devanagari digits in the grid and title. Default: `true` for `ne` and `hi`, `false` for `en`.
  final bool? devanagariDigits;

  /// The first column of the grid: 0 = Sunday (default) … 6 = Saturday.
  final int firstDayOfWeek;

  /// Weekdays coloured as holidays (0 = Sunday … 6 = Saturday). Default: Saturday.
  final List<int> weekendDays;

  /// The earliest date that can be chosen or shown. Default: [NepaliDate.min].
  final NepaliDate? minDate;

  /// The latest date that can be chosen or shown. Default: [NepaliDate.max].
  final NepaliDate? maxDate;

  /// Returns `true` for days that cannot be chosen (for example bank holidays).
  final NepaliDatePredicate? isDateDisabled;

  /// Extra marks for days: holidays, events, notes.
  final NepaliDayDecorator? dayDecorator;

  /// Shows the AD day number in each cell and the AD months in the title.
  final bool showAdDates;

  /// Shows (faded, selectable) the days of the neighbouring months that fill the first and last weeks.
  final bool showOtherMonths;

  /// Shows the Today button in the footer.
  final bool showTodayButton;

  /// Shows the Clear button in the footer.
  final bool showClearButton;

  /// Shows the picker faded; nothing can be changed or navigated.
  final bool disabled;

  /// Months can be browsed but the selection cannot be changed.
  final bool readOnly;

  /// Colours, sizes and fonts; see [NepaliDatePickerThemeData] for how missing values are filled.
  final NepaliDatePickerThemeData? theme;

  /// Replaces the built-in words of [language].
  final NepaliPickerStrings? strings;

  /// The date treated as today. Default: [NepaliDate.today] (today in Nepal).
  final NepaliDate? currentDate;

  /// Called with the new date when the user selects or clears a date (single mode).
  final ValueChanged<NepaliDate?>? onChanged;

  /// Called when the user changes the range (range mode). After the first tap of a new range
  /// the end is `null`.
  final NepaliRangeChanged? onRangeChanged;

  /// Called when another month is shown.
  final NepaliMonthChanged? onMonthChanged;

  /// Extra widgets at the right of the footer (dialogs put Cancel and OK here).
  final List<Widget>? footerActions;

  /// Draws the picker's own background, outline and shadow. Dialogs turn this off.
  final bool decorated;

  /// Focuses the day grid when first shown (for keyboard use).
  final bool autofocus;

  @override
  State<NepaliCalendarPicker> createState() => _NepaliCalendarPickerState();
}

class _NepaliCalendarPickerState extends State<NepaliCalendarPicker> {
  late int _year, _month; // the month shown
  int _menuYear = 2082; // the year shown in the month list
  _View _view = _View.days;
  NepaliDate? _value, _start, _end, _focused;
  final FocusNode _gridFocus = FocusNode(debugLabel: 'NepaliCalendarPicker grid');
  bool _gridHasFocus = false;
  ScrollController? _yearScroll;
  static const double _yearRowHeight = 52;

  NepaliDate get _min => widget.minDate ?? NepaliDate.min;
  NepaliDate get _max => widget.maxDate ?? NepaliDate.max;
  NepaliDate get _today => widget.currentDate ?? NepaliDate.today();
  bool get _range => widget.mode == NepaliPickerMode.range;
  bool get _deva => PickerText.useDevanagari(widget.language, widget.devanagariDigits);
  NepaliPickerStrings get _strings => widget.strings ?? NepaliPickerStrings.of(widget.language);

  static int _monthIndex(int year, int month) => year * 12 + month - 1;

  @override
  void initState() {
    super.initState();
    _value = widget.value;
    _setRange(widget.rangeStart, widget.rangeEnd);
    final anchor = _range ? (_start ?? _end) : _value;
    final shown = _clamp(anchor ?? _today);
    _year = shown.year;
    _month = shown.month;
    _menuYear = _year;
  }

  @override
  void didUpdateWidget(NepaliCalendarPicker old) {
    super.didUpdateWidget(old);
    // Only a value that differs from the picker's own state moves the view (a parent echoing
    // back what onChanged reported must not jump to another month).
    if (widget.value != old.value && widget.value != _value) {
      _value = widget.value;
      if (!_range && _value != null) _show(_value!);
    }
    if (widget.rangeStart != old.rangeStart || widget.rangeEnd != old.rangeEnd) {
      final before = (_start, _end);
      _setRange(widget.rangeStart, widget.rangeEnd);
      if (_range && _start != null && (_start, _end) != before) _show(_start!);
    }
  }

  @override
  void dispose() {
    _gridFocus.dispose();
    _yearScroll?.dispose();
    super.dispose();
  }

  void _setRange(NepaliDate? a, NepaliDate? b) {
    if (a != null && b != null && b.isBefore(a)) {
      _start = b;
      _end = a;
    } else {
      _start = a ?? b;
      _end = a == null ? null : b;
    }
  }

  NepaliDate _clamp(NepaliDate d) => d.isBefore(_min) ? _min : (d.isAfter(_max) ? _max : d);

  bool _selectable(NepaliDate d) =>
      PickerText.inLimits(d, _min, _max) && !(widget.isDateDisabled?.call(d) ?? false);

  bool get _interactive => !widget.disabled && !widget.readOnly;

  /// Shows the month of [d] (within the limits) without notifying.
  void _show(NepaliDate d) {
    final c = _clamp(d);
    _year = c.year;
    _month = c.month;
  }

  void _goToMonth(int year, int month) {
    final idx = _monthIndex(year, month).clamp(_monthIndex(_min.year, _min.month), _monthIndex(_max.year, _max.month));
    final y = idx ~/ 12, m = idx % 12 + 1;
    if (y == _year && m == _month) return;
    setState(() {
      _year = y;
      _month = m;
    });
    widget.onMonthChanged?.call(y, m);
  }

  bool _canShift(int months) {
    final idx = _monthIndex(_year, _month) + months;
    return idx >= _monthIndex(_min.year, _min.month) && idx <= _monthIndex(_max.year, _max.month);
  }

  void _shift(int months) {
    if (!_canShift(months)) return;
    final idx = _monthIndex(_year, _month) + months;
    _goToMonth(idx ~/ 12, idx % 12 + 1);
  }

  void _select(NepaliDate d) {
    if (!_interactive || !_selectable(d)) return;
    if (d.year != _year || d.month != _month) _goToMonth(d.year, d.month);
    setState(() {
      _focused = d;
      if (!_range) {
        _value = d;
      } else if (_start == null || _end != null) {
        _start = d;
        _end = null;
      } else if (d.isBefore(_start!)) {
        _end = _start;
        _start = d;
      } else {
        _end = d;
      }
    });
    if (_range) {
      widget.onRangeChanged?.call(_start, _end);
    } else {
      widget.onChanged?.call(_value);
    }
  }

  void _goToday() {
    final t = _today;
    _goToMonth(t.year, t.month);
    setState(() => _view = _View.days);
    if (_selectable(t)) _select(t);
  }

  void _clear() {
    if (!_interactive) return;
    setState(() {
      _value = null;
      _start = null;
      _end = null;
    });
    if (_range) {
      widget.onRangeChanged?.call(null, null);
    } else {
      widget.onChanged?.call(null);
    }
  }

  // ---- keyboard -------------------------------------------------------------------------

  NepaliDate _defaultFocus() {
    final candidates = [if (_range) _start else _value, _today];
    for (final c in candidates) {
      if (c != null && c.year == _year && c.month == _month) return c;
    }
    return _clamp(NepaliDate(_year, _month, 1));
  }

  KeyEventResult _onKey(FocusNode node, KeyEvent event) {
    if (event is! KeyDownEvent && event is! KeyRepeatEvent) return KeyEventResult.ignored;
    if (widget.disabled) return KeyEventResult.ignored;
    final f = _focused ?? _defaultFocus();
    final key = event.logicalKey;
    final shift = HardwareKeyboard.instance.isShiftPressed;
    NepaliDate? next;
    try {
      if (key == LogicalKeyboardKey.arrowLeft) {
        next = f.minusDays(1);
      } else if (key == LogicalKeyboardKey.arrowRight) {
        next = f.plusDays(1);
      } else if (key == LogicalKeyboardKey.arrowUp) {
        next = f.minusDays(7);
      } else if (key == LogicalKeyboardKey.arrowDown) {
        next = f.plusDays(7);
      } else if (key == LogicalKeyboardKey.pageUp) {
        next = f.minusMonths(shift ? 12 : 1);
      } else if (key == LogicalKeyboardKey.pageDown) {
        next = f.plusMonths(shift ? 12 : 1);
      } else if (key == LogicalKeyboardKey.home) {
        next = f.minusDays((f.weekday - widget.firstDayOfWeek + 7) % 7);
      } else if (key == LogicalKeyboardKey.end) {
        next = f.plusDays(6 - (f.weekday - widget.firstDayOfWeek + 7) % 7);
      } else if (key == LogicalKeyboardKey.enter ||
          key == LogicalKeyboardKey.numpadEnter ||
          key == LogicalKeyboardKey.space) {
        _select(f);
        return KeyEventResult.handled;
      } else {
        return KeyEventResult.ignored;
      }
    } on NepaliDateError {
      next = f;
    }
    final n = _clamp(next);
    setState(() => _focused = n);
    _goToMonth(n.year, n.month);
    return KeyEventResult.handled;
  }

  // ---- build ----------------------------------------------------------------------------

  @override
  Widget build(BuildContext context) {
    final t = NepaliDatePickerThemeData.resolve(context, widget.theme);
    final cell = t.cellSize!;
    final baseStyle = TextStyle(fontFamily: t.fontFamily, fontSize: t.fontSize, color: t.textColor);
    final bodyHeight = 32 + 6 * cell;

    final footer = _buildFooter(t, baseStyle);
    Widget content = SizedBox(
      width: 7 * cell + 16,
      child: DefaultTextStyle(
        style: baseStyle,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            _buildHeader(t, baseStyle),
            SizedBox(
              height: bodyHeight,
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 8),
                child: switch (_view) {
                  _View.days => _buildDays(t, baseStyle, cell),
                  _View.months => _buildMonths(t, baseStyle),
                  _View.years => _buildYears(t, baseStyle),
                },
              ),
            ),
            if (footer != null) footer,
          ],
        ),
      ),
    );

    if (widget.decorated) {
      content = Material(
        color: t.backgroundColor,
        elevation: t.elevation ?? 0,
        shadowColor: t.shadowColor,
        clipBehavior: Clip.antiAlias,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(t.borderRadius!),
          side: BorderSide(color: t.borderColor!),
        ),
        child: content,
      );
    } else {
      content = Material(type: MaterialType.transparency, child: content);
    }
    if (widget.disabled) {
      content = ExcludeFocus(child: AbsorbPointer(child: Opacity(opacity: 0.5, child: content)));
    }
    return content;
  }

  Widget _buildHeader(NepaliDatePickerThemeData t, TextStyle base) {
    final s = _strings;
    final first = NepaliDate(_year, _month, 1);
    String title;
    String? subtitle;
    String hint;
    bool prevOk, nextOk;
    VoidCallback prev, next;
    String prevTip, nextTip;
    switch (_view) {
      case _View.days:
        title = PickerText.format(first, 'MMMM yyyy', widget.language, _deva);
        if (widget.showAdDates) subtitle = _adTitle(first, s);
        hint = s.selectMonth;
        prevOk = _canShift(-1);
        nextOk = _canShift(1);
        prev = () => _shift(-1);
        next = () => _shift(1);
        prevTip = s.previousMonth;
        nextTip = s.nextMonth;
      case _View.months:
        title = PickerText.digits('$_menuYear', _deva);
        hint = s.selectYear;
        prevOk = _menuYear > _min.year;
        nextOk = _menuYear < _max.year;
        prev = () => setState(() => _menuYear--);
        next = () => setState(() => _menuYear++);
        prevTip = s.previousYear;
        nextTip = s.nextYear;
      case _View.years:
        title = PickerText.digits('${_min.year}–${_max.year}', _deva);
        hint = s.selectMonth;
        prevOk = nextOk = false;
        prev = next = () {};
        prevTip = s.previousYear;
        nextTip = s.nextYear;
    }
    final navVisible = _view != _View.years;
    Widget navButton(IconData icon, bool ok, VoidCallback onTap, String tip, String key) => Visibility(
          visible: navVisible,
          maintainSize: true,
          maintainAnimation: true,
          maintainState: true,
          child: IconButton(
            key: ValueKey(key),
            icon: Icon(icon),
            tooltip: tip,
            color: t.textColor,
            disabledColor: t.disabledColor,
            constraints: const BoxConstraints(minWidth: 44, minHeight: 44),
            onPressed: ok && !widget.disabled ? onTap : null,
          ),
        );

    return Container(
      color: t.surfaceColor,
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 6),
      child: Row(
        children: [
          navButton(Icons.chevron_left, prevOk, prev, prevTip, 'nepali-picker-prev'),
          Expanded(
            child: Semantics(
              button: true,
              hint: hint,
              child: InkWell(
                borderRadius: BorderRadius.circular(8),
                onTap: widget.disabled
                    ? null
                    : () => setState(() {
                          switch (_view) {
                            case _View.days:
                              _menuYear = _year;
                              _view = _View.months;
                            case _View.months:
                              _view = _View.years;
                            case _View.years:
                              _view = _View.days;
                          }
                        }),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(minHeight: 44),
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Row(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Flexible(
                            child: Text(
                              title,
                              key: const ValueKey('nepali-picker-title'),
                              overflow: TextOverflow.ellipsis,
                              style: base.copyWith(fontSize: (t.fontSize ?? 15) + 2, fontWeight: FontWeight.w600),
                            ),
                          ),
                          Icon(
                            _view == _View.days ? Icons.arrow_drop_down : Icons.arrow_drop_up,
                            color: t.textColor,
                            size: 20,
                          ),
                        ],
                      ),
                      if (subtitle != null)
                        Text(
                          subtitle,
                          key: const ValueKey('nepali-picker-ad-title'),
                          style: base.copyWith(fontSize: (t.fontSize ?? 15) - 3, color: t.mutedTextColor),
                        ),
                    ],
                  ),
                ),
              ),
            ),
          ),
          navButton(Icons.chevron_right, nextOk, next, nextTip, 'nepali-picker-next'),
        ],
      ),
    );
  }

  String _adTitle(NepaliDate first, NepaliPickerStrings s) {
    final a = first.toAd(), b = first.lastDayOfMonth().toAd();
    String m(int month) => s.adMonthShortNames[month - 1];
    String text;
    if (a.year == b.year && a.month == b.month) {
      text = '${m(a.month)} ${a.year}';
    } else if (a.year == b.year) {
      text = '${m(a.month)}–${m(b.month)} ${a.year}';
    } else {
      text = '${m(a.month)} ${a.year}–${m(b.month)} ${b.year}';
    }
    return PickerText.digits(text, _deva);
  }

  Widget _buildDays(NepaliDatePickerThemeData t, TextStyle base, double cell) {
    final weekdays = weekdayShortNames[widget.language] ?? weekdayShortNames['en']!;
    final header = SizedBox(
      height: 32,
      child: ExcludeSemantics(
        child: Row(
          children: [
            for (var i = 0; i < 7; i++)
              () {
                final w = (widget.firstDayOfWeek + i) % 7;
                return SizedBox(
                  width: cell,
                  child: Center(
                    child: Text(
                      weekdays[w],
                      key: ValueKey('nepali-weekday-$w'),
                      maxLines: 1,
                      overflow: TextOverflow.clip,
                      style: base.copyWith(
                        fontSize: (t.fontSize ?? 15) - 3,
                        fontWeight: FontWeight.w600,
                        color: widget.weekendDays.contains(w) ? t.weekendColor : t.mutedTextColor,
                      ),
                    ),
                  ),
                );
              }(),
          ],
        ),
      ),
    );

    final first = NepaliDate(_year, _month, 1);
    final startJdn = first.toJdn() - (first.weekday - widget.firstDayOfWeek + 7) % 7;
    final minJdn = NepaliDate.min.toJdn(), maxJdn = NepaliDate.max.toJdn();
    final rows = <Widget>[];
    for (var r = 0; r < 6; r++) {
      final cells = <Widget>[];
      for (var c = 0; c < 7; c++) {
        final jdn = startJdn + r * 7 + c;
        if (jdn < minJdn || jdn > maxJdn) {
          cells.add(SizedBox(width: cell, height: cell));
          continue;
        }
        cells.add(_buildDay(NepaliDate.fromJdn(jdn), t, base, cell));
      }
      rows.add(Row(children: cells));
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        header,
        Focus(
          focusNode: _gridFocus,
          autofocus: widget.autofocus,
          onKeyEvent: _onKey,
          onFocusChange: (has) => setState(() {
            _gridHasFocus = has;
            if (has) _focused ??= _defaultFocus();
          }),
          child: Semantics(
            container: true,
            label: PickerText.format(first, 'MMMM yyyy', widget.language, _deva),
            child: Column(children: rows),
          ),
        ),
      ],
    );
  }

  Widget _buildDay(NepaliDate d, NepaliDatePickerThemeData t, TextStyle base, double cell) {
    final inMonth = d.year == _year && d.month == _month;
    if (!inMonth && !widget.showOtherMonths) return SizedBox(width: cell, height: cell);
    final s = _strings;
    final selectable = _selectable(d);
    final isToday = d == _today;
    final isSelected = _range ? (d == _start || d == _end) : d == _value;
    final hasRange = _range && _start != null && _end != null && _start != _end;
    final inRange = hasRange && !d.isBefore(_start!) && !d.isAfter(_end!);
    final deco = widget.dayDecorator?.call(d);
    final isWeekend = widget.weekendDays.contains(d.weekday);
    final focusRing =
        _gridHasFocus && _focused == d && FocusManager.instance.highlightMode == FocusHighlightMode.traditional;

    Color? color;
    if (isSelected) {
      color = t.onPrimaryColor;
    } else if (!selectable) {
      color = t.disabledColor;
    } else if (!inMonth) {
      color = t.mutedTextColor;
    } else if (isWeekend) {
      color = t.weekendColor;
    } else {
      color = t.textColor;
    }
    var dayStyle = base.copyWith(color: color);
    if (deco?.textStyle != null && !isSelected && selectable) {
      dayStyle = dayStyle.merge(deco!.textStyle);
    }
    if (!inMonth && !isSelected && selectable) dayStyle = dayStyle.copyWith(color: dayStyle.color?.withValues(alpha: 0.6));

    final radius = BorderRadius.circular(t.dayBorderRadius ?? cell / 2);
    BoxDecoration box;
    if (isSelected) {
      box = BoxDecoration(color: t.primaryColor, borderRadius: radius);
    } else {
      box = (deco?.decoration ?? const BoxDecoration()).copyWith(
        borderRadius: deco?.decoration?.borderRadius ?? radius,
        border: isToday ? Border.all(color: t.todayBorderColor!, width: 1.5) : deco?.decoration?.border,
      );
    }
    if (focusRing) {
      box = box.copyWith(
        boxShadow: [BoxShadow(color: t.primaryColor!, spreadRadius: 2)],
      );
    }

    final dayText = PickerText.digits('${d.day}', _deva);
    final children = <Widget>[
      Text(dayText, maxLines: 1, style: dayStyle.copyWith(fontWeight: isToday || isSelected ? FontWeight.w700 : null)),
      if (widget.showAdDates)
        Text(
          PickerText.digits('${d.toAd().day}', _deva),
          maxLines: 1,
          style: base.copyWith(
            fontSize: (t.fontSize ?? 15) - 5,
            height: 1.0,
            color: isSelected ? t.onPrimaryColor!.withValues(alpha: 0.85) : t.mutedTextColor,
          ),
        ),
      if (deco?.dotColor != null)
        Container(
          width: 5,
          height: 5,
          margin: const EdgeInsets.only(top: 1),
          decoration: BoxDecoration(color: isSelected ? t.onPrimaryColor : deco!.dotColor, shape: BoxShape.circle),
        ),
    ];

    Widget band = const SizedBox.shrink();
    if (inRange) {
      final isStart = d == _start, isEnd = d == _end;
      band = Positioned(
        top: 2,
        bottom: 2,
        left: isStart ? cell / 2 : 0,
        right: isEnd ? cell / 2 : 0,
        child: ColoredBox(key: ValueKey('nepali-range-band-$d'), color: t.rangeColor!),
      );
    }

    final labelParts = <String>[
      PickerText.format(d, 'EEEE, d MMMM yyyy', widget.language, _deva),
      if (isToday) s.todaySuffix,
      if (isSelected) s.selectedSuffix,
      if (!selectable) s.unavailableSuffix,
      if (deco?.label != null) deco!.label!,
    ];
    final enabled = selectable && _interactive;

    Widget cellWidget = SizedBox(
      key: ValueKey('nepali-day-$d'),
      width: cell,
      height: cell,
      child: Stack(
        children: [
          band,
          Positioned.fill(
            child: Padding(
              padding: const EdgeInsets.all(2),
              child: InkWell(
                canRequestFocus: false,
                customBorder: RoundedRectangleBorder(borderRadius: radius),
                onTap: enabled
                    ? () {
                        _select(d);
                      }
                    : null,
                child: Container(
                  key: ValueKey('nepali-day-box-$d'),
                  decoration: box,
                  alignment: Alignment.center,
                  child: FittedBox(
                    fit: BoxFit.scaleDown,
                    child: Column(mainAxisSize: MainAxisSize.min, children: children),
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
    if (deco?.tooltip != null) cellWidget = Tooltip(message: deco!.tooltip, child: cellWidget);

    return Semantics(
      label: labelParts.join(', '),
      button: true,
      selected: isSelected,
      enabled: enabled,
      excludeSemantics: true,
      onTap: enabled ? () => _select(d) : null,
      child: cellWidget,
    );
  }

  Widget _buildMonths(NepaliDatePickerThemeData t, TextStyle base) {
    final names = monthNames[widget.language] ?? monthNames['en']!;
    final minIdx = _monthIndex(_min.year, _min.month), maxIdx = _monthIndex(_max.year, _max.month);
    return GridView.count(
      crossAxisCount: 3,
      childAspectRatio: 1.6,
      padding: const EdgeInsets.symmetric(vertical: 12),
      physics: const NeverScrollableScrollPhysics(),
      children: [
        for (var m = 1; m <= 12; m++)
          () {
            final idx = _monthIndex(_menuYear, m);
            final ok = idx >= minIdx && idx <= maxIdx;
            final current = _menuYear == _year && m == _month;
            return Padding(
              padding: const EdgeInsets.all(4),
              child: _choiceChip(
                key: ValueKey('nepali-month-$m'),
                label: names[m - 1],
                selected: current,
                enabled: ok,
                t: t,
                base: base,
                onTap: () {
                  setState(() => _view = _View.days);
                  _goToMonth(_menuYear, m);
                },
              ),
            );
          }(),
      ],
    );
  }

  Widget _buildYears(NepaliDatePickerThemeData t, TextStyle base) {
    final first = _min.year, count = _max.year - _min.year + 1;
    final row = (_menuYear - first) ~/ 4;
    if (_yearScroll == null || !_yearScroll!.hasClients) {
      _yearScroll?.dispose();
      _yearScroll = ScrollController(initialScrollOffset: (row - 2).clamp(0, 1 << 20) * _yearRowHeight);
    }
    return GridView.builder(
      key: const ValueKey('nepali-year-grid'),
      controller: _yearScroll,
      padding: const EdgeInsets.symmetric(vertical: 8),
      gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount: 4, mainAxisExtent: _yearRowHeight),
      itemCount: count,
      itemBuilder: (context, i) {
        final y = first + i;
        return Padding(
          padding: const EdgeInsets.all(4),
          child: _choiceChip(
            key: ValueKey('nepali-year-$y'),
            label: PickerText.digits('$y', _deva),
            selected: y == _menuYear,
            enabled: true,
            t: t,
            base: base,
            onTap: () => setState(() {
              _menuYear = y;
              _view = _View.months;
            }),
          ),
        );
      },
    );
  }

  Widget _choiceChip({
    required Key key,
    required String label,
    required bool selected,
    required bool enabled,
    required NepaliDatePickerThemeData t,
    required TextStyle base,
    required VoidCallback onTap,
  }) {
    final radius = BorderRadius.circular(22);
    return Semantics(
      button: true,
      selected: selected,
      enabled: enabled,
      child: InkWell(
        key: key,
        borderRadius: radius,
        onTap: enabled ? onTap : null,
        child: Container(
          constraints: const BoxConstraints(minHeight: 44),
          alignment: Alignment.center,
          decoration: BoxDecoration(color: selected ? t.primaryColor : null, borderRadius: radius),
          child: FittedBox(
            fit: BoxFit.scaleDown,
            child: Text(
              label,
              style: base.copyWith(
                color: selected ? t.onPrimaryColor : (enabled ? t.textColor : t.disabledColor),
                fontWeight: selected ? FontWeight.w600 : null,
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget? _buildFooter(NepaliDatePickerThemeData t, TextStyle base) {
    final actions = widget.footerActions ?? const <Widget>[];
    final today = _today;
    final showToday = widget.showTodayButton;
    final showClear = widget.showClearButton;
    if (!showToday && !showClear && actions.isEmpty) return null;
    final buttonStyle = TextButton.styleFrom(
      foregroundColor: t.primaryColor,
      disabledForegroundColor: t.disabledColor,
      minimumSize: const Size(44, 44),
      textStyle: base.copyWith(fontWeight: FontWeight.w600),
    );
    return Padding(
      padding: const EdgeInsets.fromLTRB(8, 0, 8, 6),
      child: TextButtonTheme(
        data: TextButtonThemeData(style: buttonStyle),
        child: Wrap(
          alignment: WrapAlignment.spaceBetween,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Wrap(children: [
              if (showToday)
              TextButton(
                key: const ValueKey('nepali-picker-today'),
                onPressed: !widget.disabled && PickerText.inLimits(today, _min, _max) ? _goToday : null,
                child: Text(_strings.today),
              ),
            if (showClear)
              TextButton(
                key: const ValueKey('nepali-picker-clear'),
                onPressed: _interactive ? _clear : null,
                child: Text(_strings.clear),
              ),
            ]),
            if (actions.isNotEmpty) Wrap(children: actions),
          ],
        ),
      ),
    );
  }
}
