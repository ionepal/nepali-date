// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import 'dart:ui' show lerpDouble;

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';

/// Colours, sizes and fonts of the Nepali date pickers.
///
/// Every property is optional. A picker resolves its theme in this order:
/// 1. the `theme` parameter of the widget or dialog,
/// 2. a [NepaliDatePickerThemeData] registered as a [ThemeExtension] in the app's [ThemeData]
///    (`ThemeData(extensions: [NepaliDatePickerThemeData(...)])`),
/// 3. defaults made from the app's [ColorScheme] ([NepaliDatePickerThemeData.fromColorScheme]).
///
/// Use [NepaliDatePickerThemeData.light] or [NepaliDatePickerThemeData.dark] for fixed presets
/// that do not follow the app's colours.
@immutable
class NepaliDatePickerThemeData extends ThemeExtension<NepaliDatePickerThemeData> {
  /// Creates a theme; every property left `null` falls back as described on the class.
  const NepaliDatePickerThemeData({
    this.primaryColor,
    this.onPrimaryColor,
    this.backgroundColor,
    this.surfaceColor,
    this.textColor,
    this.mutedTextColor,
    this.weekendColor,
    this.disabledColor,
    this.rangeColor,
    this.todayBorderColor,
    this.borderColor,
    this.borderRadius,
    this.dayBorderRadius,
    this.cellSize,
    this.fontFamily,
    this.fontSize,
    this.elevation,
    this.shadowColor,
  });

  /// Selected day, range ends, today's ring (unless [todayBorderColor] is set) and buttons.
  final Color? primaryColor;

  /// Text on [primaryColor] (the selected day's number).
  final Color? onPrimaryColor;

  /// Background of the picker and of the dialog.
  final Color? backgroundColor;

  /// Background of the header (title and month buttons).
  final Color? surfaceColor;

  /// Day numbers, title and weekday headers.
  final Color? textColor;

  /// Days of other months and AD day numbers.
  final Color? mutedTextColor;

  /// Day numbers and headers of the weekend days (`weekendDays`, Saturday by default).
  final Color? weekendColor;

  /// Days that cannot be chosen (outside the limits or disabled by `isDateDisabled`).
  final Color? disabledColor;

  /// Background of the days inside a selected range.
  final Color? rangeColor;

  /// Ring around today.
  final Color? todayBorderColor;

  /// Outline of the inline picker and of the dialog.
  final Color? borderColor;

  /// Corner radius of the picker and of the dialog.
  final double? borderRadius;

  /// Corner radius of a day cell's highlight. Default: half of [cellSize] (a circle).
  final double? dayBorderRadius;

  /// Width and height of a day cell, in logical pixels. Default 44 (the minimum touch target);
  /// smaller values are allowed but not recommended on touch screens.
  final double? cellSize;

  /// Font family of all text (default: the app's font; no font is bundled, the system's
  /// Devanagari font is used).
  final String? fontFamily;

  /// Font size of the day numbers (other text is sized relative to it). Default 15.
  final double? fontSize;

  /// Shadow depth of the inline picker (default 0) and of the dialog (default 6).
  final double? elevation;

  /// Shadow colour.
  final Color? shadowColor;

  /// Defaults made from a [ColorScheme]; used when neither a theme parameter nor a theme
  /// extension sets a property.
  factory NepaliDatePickerThemeData.fromColorScheme(ColorScheme scheme) => NepaliDatePickerThemeData(
        primaryColor: scheme.primary,
        onPrimaryColor: scheme.onPrimary,
        backgroundColor: scheme.surface,
        surfaceColor: scheme.surfaceContainerHigh,
        textColor: scheme.onSurface,
        mutedTextColor: scheme.onSurfaceVariant,
        weekendColor: scheme.error,
        disabledColor: scheme.onSurface.withValues(alpha: 0.30),
        rangeColor: scheme.primary.withValues(alpha: 0.16),
        todayBorderColor: scheme.primary,
        borderColor: scheme.outlineVariant,
        borderRadius: 16,
        cellSize: 44,
        fontSize: 15,

        shadowColor: scheme.shadow,
      );

  /// The built-in light preset (crimson accent, as on ionepal.com).
  factory NepaliDatePickerThemeData.light() => const NepaliDatePickerThemeData(
        primaryColor: Color(0xFFB3261E),
        onPrimaryColor: Color(0xFFFFFFFF),
        backgroundColor: Color(0xFFFFFFFF),
        surfaceColor: Color(0xFFF6F1EE),
        textColor: Color(0xFF1F1B16),
        mutedTextColor: Color(0xFF7A7168),
        weekendColor: Color(0xFFC62828),
        disabledColor: Color(0xFFC8C2BC),
        rangeColor: Color(0x29B3261E),
        todayBorderColor: Color(0xFFB3261E),
        borderColor: Color(0xFFE2DAD3),
        borderRadius: 16,
        cellSize: 44,
        fontSize: 15,

        shadowColor: Color(0xFF000000),
      );

  /// The built-in dark preset.
  factory NepaliDatePickerThemeData.dark() => const NepaliDatePickerThemeData(
        primaryColor: Color(0xFFFFB4AB),
        onPrimaryColor: Color(0xFF561E19),
        backgroundColor: Color(0xFF1E1B19),
        surfaceColor: Color(0xFF2B2725),
        textColor: Color(0xFFEDE0DC),
        mutedTextColor: Color(0xFFA59A95),
        weekendColor: Color(0xFFFF8A80),
        disabledColor: Color(0xFF5A524E),
        rangeColor: Color(0x33FFB4AB),
        todayBorderColor: Color(0xFFFFB4AB),
        borderColor: Color(0xFF433C39),
        borderRadius: 16,
        cellSize: 44,
        fontSize: 15,

        shadowColor: Color(0xFF000000),
      );

  /// The theme a picker uses at [context]: [explicit] over the app's theme extension over the
  /// [ColorScheme] defaults. Every property of the result is non-null except [fontFamily],
  /// [dayBorderRadius] and [elevation] (whose defaults depend on where the picker is shown).
  static NepaliDatePickerThemeData resolve(BuildContext context, [NepaliDatePickerThemeData? explicit]) {
    final theme = Theme.of(context);
    final base = NepaliDatePickerThemeData.fromColorScheme(theme.colorScheme);
    final ext = theme.extension<NepaliDatePickerThemeData>();
    return base.merge(ext).merge(explicit);
  }

  /// A copy where every property set in [other] replaces this one's.
  NepaliDatePickerThemeData merge(NepaliDatePickerThemeData? other) {
    if (other == null) return this;
    return copyWith(
      primaryColor: other.primaryColor,
      onPrimaryColor: other.onPrimaryColor,
      backgroundColor: other.backgroundColor,
      surfaceColor: other.surfaceColor,
      textColor: other.textColor,
      mutedTextColor: other.mutedTextColor,
      weekendColor: other.weekendColor,
      disabledColor: other.disabledColor,
      rangeColor: other.rangeColor,
      todayBorderColor: other.todayBorderColor,
      borderColor: other.borderColor,
      borderRadius: other.borderRadius,
      dayBorderRadius: other.dayBorderRadius,
      cellSize: other.cellSize,
      fontFamily: other.fontFamily,
      fontSize: other.fontSize,
      elevation: other.elevation,
      shadowColor: other.shadowColor,
    );
  }

  @override
  NepaliDatePickerThemeData copyWith({
    Color? primaryColor,
    Color? onPrimaryColor,
    Color? backgroundColor,
    Color? surfaceColor,
    Color? textColor,
    Color? mutedTextColor,
    Color? weekendColor,
    Color? disabledColor,
    Color? rangeColor,
    Color? todayBorderColor,
    Color? borderColor,
    double? borderRadius,
    double? dayBorderRadius,
    double? cellSize,
    String? fontFamily,
    double? fontSize,
    double? elevation,
    Color? shadowColor,
  }) =>
      NepaliDatePickerThemeData(
        primaryColor: primaryColor ?? this.primaryColor,
        onPrimaryColor: onPrimaryColor ?? this.onPrimaryColor,
        backgroundColor: backgroundColor ?? this.backgroundColor,
        surfaceColor: surfaceColor ?? this.surfaceColor,
        textColor: textColor ?? this.textColor,
        mutedTextColor: mutedTextColor ?? this.mutedTextColor,
        weekendColor: weekendColor ?? this.weekendColor,
        disabledColor: disabledColor ?? this.disabledColor,
        rangeColor: rangeColor ?? this.rangeColor,
        todayBorderColor: todayBorderColor ?? this.todayBorderColor,
        borderColor: borderColor ?? this.borderColor,
        borderRadius: borderRadius ?? this.borderRadius,
        dayBorderRadius: dayBorderRadius ?? this.dayBorderRadius,
        cellSize: cellSize ?? this.cellSize,
        fontFamily: fontFamily ?? this.fontFamily,
        fontSize: fontSize ?? this.fontSize,
        elevation: elevation ?? this.elevation,
        shadowColor: shadowColor ?? this.shadowColor,
      );

  @override
  NepaliDatePickerThemeData lerp(covariant ThemeExtension<NepaliDatePickerThemeData>? other, double t) {
    if (other is! NepaliDatePickerThemeData) return this;
    return NepaliDatePickerThemeData(
      primaryColor: Color.lerp(primaryColor, other.primaryColor, t),
      onPrimaryColor: Color.lerp(onPrimaryColor, other.onPrimaryColor, t),
      backgroundColor: Color.lerp(backgroundColor, other.backgroundColor, t),
      surfaceColor: Color.lerp(surfaceColor, other.surfaceColor, t),
      textColor: Color.lerp(textColor, other.textColor, t),
      mutedTextColor: Color.lerp(mutedTextColor, other.mutedTextColor, t),
      weekendColor: Color.lerp(weekendColor, other.weekendColor, t),
      disabledColor: Color.lerp(disabledColor, other.disabledColor, t),
      rangeColor: Color.lerp(rangeColor, other.rangeColor, t),
      todayBorderColor: Color.lerp(todayBorderColor, other.todayBorderColor, t),
      borderColor: Color.lerp(borderColor, other.borderColor, t),
      borderRadius: lerpDouble(borderRadius, other.borderRadius, t),
      dayBorderRadius: lerpDouble(dayBorderRadius, other.dayBorderRadius, t),
      cellSize: lerpDouble(cellSize, other.cellSize, t),
      fontFamily: t < 0.5 ? fontFamily : other.fontFamily,
      fontSize: lerpDouble(fontSize, other.fontSize, t),
      elevation: lerpDouble(elevation, other.elevation, t),
      shadowColor: Color.lerp(shadowColor, other.shadowColor, t),
    );
  }

  @override
  bool operator ==(Object other) =>
      other is NepaliDatePickerThemeData &&
      other.primaryColor == primaryColor &&
      other.onPrimaryColor == onPrimaryColor &&
      other.backgroundColor == backgroundColor &&
      other.surfaceColor == surfaceColor &&
      other.textColor == textColor &&
      other.mutedTextColor == mutedTextColor &&
      other.weekendColor == weekendColor &&
      other.disabledColor == disabledColor &&
      other.rangeColor == rangeColor &&
      other.todayBorderColor == todayBorderColor &&
      other.borderColor == borderColor &&
      other.borderRadius == borderRadius &&
      other.dayBorderRadius == dayBorderRadius &&
      other.cellSize == cellSize &&
      other.fontFamily == fontFamily &&
      other.fontSize == fontSize &&
      other.elevation == elevation &&
      other.shadowColor == shadowColor;

  @override
  int get hashCode => Object.hash(
        primaryColor,
        onPrimaryColor,
        backgroundColor,
        surfaceColor,
        textColor,
        mutedTextColor,
        weekendColor,
        disabledColor,
        rangeColor,
        todayBorderColor,
        borderColor,
        borderRadius,
        dayBorderRadius,
        cellSize,
        fontFamily,
        fontSize,
        elevation,
        shadowColor,
      );
}
