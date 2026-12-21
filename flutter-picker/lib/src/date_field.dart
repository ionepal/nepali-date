// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

import 'dialogs.dart';
import 'models.dart';
import 'strings.dart';
import 'theme.dart';

/// A text field for a Bikram Sambat date: shows the value with [displayFormat], accepts typed
/// dates (`yyyy-MM-dd`, `yyyy/MM/dd`, `yyyy.MM.dd`, ASCII or Devanagari digits) and opens the
/// picker dialog from its calendar button. It is a [TextFormField] inside, so it takes part in
/// [Form] validation and saving.
///
/// Typed text that is not a date, a date outside [minDate]–[maxDate] or a date refused by
/// [isDateDisabled] makes the field invalid with a message in [language]; after that, the
/// app's own [validator] is asked.
///
/// ```dart
/// NepaliDateField(
///   language: 'en',
///   decoration: const InputDecoration(labelText: 'Date of birth'),
///   validator: (d) => d == null ? 'Required' : null,
///   onChanged: (d) => birthDate = d,
/// )
/// ```
class NepaliDateField extends StatefulWidget {
  /// Creates a date field. Every parameter is optional.
  const NepaliDateField({
    super.key,
    this.value,
    this.onChanged,
    this.validator,
    this.onSaved,
    this.autovalidateMode,
    this.decoration = const InputDecoration(),
    this.style,
    this.displayFormat = 'd MMMM yyyy',
    this.placeholder,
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
    this.allowTyping = true,
    this.theme,
    this.strings,
    this.currentDate,
    this.useBottomSheet = false,
    this.onOpen,
    this.onClose,
    this.focusNode,
  });

  /// The date shown. Later changes of this parameter replace the field's text.
  final NepaliDate? value;

  /// Called with the new date when the user picks one, types a valid one, or clears the field
  /// (`null`; also `null` while the typed text is not yet a valid date).
  final ValueChanged<NepaliDate?>? onChanged;

  /// The app's own check, run after the built-in ones; return an error message or `null`.
  final FormFieldValidator<NepaliDate>? validator;

  /// Called by [FormState.save] with the current date.
  final FormFieldSetter<NepaliDate>? onSaved;

  /// When the field validates itself; see [TextFormField.autovalidateMode].
  final AutovalidateMode? autovalidateMode;

  /// The field's decoration; the hint (if not set) and the calendar button are added.
  final InputDecoration decoration;

  /// Text style of the field.
  final TextStyle? style;

  /// Library format pattern of the shown value (default `d MMMM yyyy`, e.g. "१ वैशाख २०८२").
  final String displayFormat;

  /// Placeholder text; default: a language-specific hint such as `YYYY-MM-DD`.
  final String? placeholder;

  /// `en`, `ne` (default) or `hi`.
  final String language;

  /// Devanagari digits in the field and the picker. Default: `true` for `ne` and `hi`.
  final bool? devanagariDigits;

  /// See [NepaliCalendarPicker.firstDayOfWeek].
  final int firstDayOfWeek;

  /// See [NepaliCalendarPicker.weekendDays].
  final List<int> weekendDays;

  /// The earliest date that can be chosen or typed.
  final NepaliDate? minDate;

  /// The latest date that can be chosen or typed.
  final NepaliDate? maxDate;

  /// Returns `true` for days that cannot be chosen or typed.
  final NepaliDatePredicate? isDateDisabled;

  /// See [NepaliCalendarPicker.dayDecorator].
  final NepaliDayDecorator? dayDecorator;

  /// See [NepaliCalendarPicker.showAdDates].
  final bool showAdDates;

  /// See [NepaliCalendarPicker.showOtherMonths].
  final bool showOtherMonths;

  /// See [NepaliCalendarPicker.showTodayButton].
  final bool showTodayButton;

  /// See [NepaliCalendarPicker.showClearButton].
  final bool showClearButton;

  /// The field is greyed out and cannot be used.
  final bool disabled;

  /// The value is shown but cannot be changed (no typing, no dialog).
  final bool readOnly;

  /// Whether dates can be typed; when `false`, tapping the field opens the dialog.
  final bool allowTyping;

  /// Theme of the dialog's picker.
  final NepaliDatePickerThemeData? theme;

  /// Replaces the built-in words of [language].
  final NepaliPickerStrings? strings;

  /// The date treated as today. Default: today in Nepal.
  final NepaliDate? currentDate;

  /// Opens the picker in a bottom sheet instead of a dialog.
  final bool useBottomSheet;

  /// Called when the picker opens.
  final VoidCallback? onOpen;

  /// Called when the picker closes.
  final VoidCallback? onClose;

  /// Focus node of the text field.
  final FocusNode? focusNode;

  @override
  State<NepaliDateField> createState() => _NepaliDateFieldState();
}

class _NepaliDateFieldState extends State<NepaliDateField> {
  late final TextEditingController _controller;
  FocusNode? _ownFocus;
  NepaliDate? _value;

  FocusNode get _focus => widget.focusNode ?? (_ownFocus ??= FocusNode(debugLabel: 'NepaliDateField'));
  NepaliPickerStrings get _strings => widget.strings ?? NepaliPickerStrings.of(widget.language);
  bool get _deva => PickerText.useDevanagari(widget.language, widget.devanagariDigits);
  NepaliDate get _min => widget.minDate ?? NepaliDate.min;
  NepaliDate get _max => widget.maxDate ?? NepaliDate.max;

  String _display(NepaliDate? d) =>
      d == null ? '' : PickerText.format(d, widget.displayFormat, widget.language, _deva);

  @override
  void initState() {
    super.initState();
    _value = widget.value;
    _controller = TextEditingController(text: _display(_value));
    _focus.addListener(_onFocusChange);
  }

  @override
  void didUpdateWidget(NepaliDateField old) {
    super.didUpdateWidget(old);
    if (old.focusNode != widget.focusNode) {
      (old.focusNode ?? _ownFocus)?.removeListener(_onFocusChange);
      _focus.addListener(_onFocusChange);
    }
    if (widget.value != old.value && widget.value != _value) {
      _value = widget.value;
      _controller.text = _display(_value);
    } else if (widget.displayFormat != old.displayFormat ||
        widget.language != old.language ||
        widget.devanagariDigits != old.devanagariDigits) {
      if (_value != null) _controller.text = _display(_value);
    }
  }

  @override
  void dispose() {
    _focus.removeListener(_onFocusChange);
    _ownFocus?.dispose();
    _controller.dispose();
    super.dispose();
  }

  void _onFocusChange() {
    // Leaving the field rewrites a valid typed date in the display format.
    if (!_focus.hasFocus) _reformat();
  }

  void _reformat() {
    if (_value == null) return;
    final shown = _display(_value);
    if (_controller.text != shown) _controller.text = shown;
  }

  /// The date the text means, or `null` (empty or not a date). Does not check the limits.
  NepaliDate? _parse(String text) {
    final t = text.trim();
    if (t.isEmpty) return null;
    if (_value != null && t == _display(_value).trim()) return _value;
    return NepaliDate.tryParse(t);
  }

  bool _acceptable(NepaliDate d) =>
      PickerText.inLimits(d, _min, _max) && !(widget.isDateDisabled?.call(d) ?? false);

  void _setValue(NepaliDate? d) {
    if (d == _value) return;
    setState(() => _value = d);
    widget.onChanged?.call(d);
  }

  void _onText(String text) {
    final d = _parse(text);
    _setValue(d != null && _acceptable(d) ? d : null);
  }

  String? _validate(String? text) {
    final t = (text ?? '').trim();
    if (t.isEmpty) return widget.validator?.call(null);
    final d = _parse(t);
    if (d == null) return _strings.invalidDate;
    if (!PickerText.inLimits(d, _min, _max)) return _strings.outOfRange;
    if (widget.isDateDisabled?.call(d) ?? false) return _strings.unavailableDate;
    return widget.validator?.call(d);
  }

  Future<void> _open() async {
    if (widget.disabled || widget.readOnly) return;
    final typed = _parse(_controller.text);
    final result = await openNepaliPickerDialog(
      context: context,
      mode: NepaliPickerMode.single,
      value: _value ?? (typed != null && _acceptable(typed) ? typed : null),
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
      onOpen: widget.onOpen,
      onClose: widget.onClose,
      useBottomSheet: widget.useBottomSheet,
    );
    if (result == null || !mounted) return; // cancelled
    _controller.text = _display(result.start);
    _setValue(result.start);
  }

  @override
  Widget build(BuildContext context) {
    final s = _strings;
    final canOpen = !widget.disabled && !widget.readOnly;
    final decoration = widget.decoration.copyWith(
      hintText: widget.decoration.hintText ?? widget.placeholder ?? s.placeholder,
      suffixIcon: widget.decoration.suffixIcon ??
          IconButton(
            key: const ValueKey('nepali-field-open'),
            icon: const Icon(Icons.calendar_month_outlined),
            tooltip: s.openCalendar,
            constraints: const BoxConstraints(minWidth: 44, minHeight: 44),
            onPressed: canOpen ? _open : null,
          ),
    );
    return TextFormField(
      controller: _controller,
      focusNode: _focus,
      enabled: !widget.disabled,
      readOnly: widget.readOnly || !widget.allowTyping,
      onTap: !widget.allowTyping && canOpen ? _open : null,
      keyboardType: TextInputType.datetime,
      style: widget.style,
      decoration: decoration,
      autovalidateMode: widget.autovalidateMode,
      validator: _validate,
      onChanged: _onText,
      onFieldSubmitted: (_) => _reformat(),
      onSaved: (_) => widget.onSaved?.call(_value),
    );
  }
}
