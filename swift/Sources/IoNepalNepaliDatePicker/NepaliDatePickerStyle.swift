// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

#if canImport(SwiftUI) && (os(iOS) || os(macOS))
import SwiftUI
#if canImport(UIKit)
import UIKit
#elseif canImport(AppKit)
import AppKit
#endif
import IoNepalNepaliDate

/// Every visual property of the picker: colours, fonts, sizes and shadow.
///
/// The defaults come from the app's accent colour and the system colours, so they follow light and dark mode
/// by themselves. `.light` and `.dark` are fixed presets. Apply with `.nepaliDatePickerStyle(_:)`:
///
/// ```swift
/// NepaliCalendarView(selection: $date)
///     .nepaliDatePickerStyle(NepaliDatePickerStyle(primaryColor: .red, borderRadius: 16))
/// ```
@available(iOS 14.0, macOS 11.0, *)
public struct NepaliDatePickerStyle {
    /// The selected day, the today ring, the buttons. Default: the accent colour.
    public var primaryColor: Color
    /// Text on `primaryColor`. Default white.
    public var onPrimaryColor: Color
    /// The calendar background.
    public var backgroundColor: Color
    /// The header background.
    public var surfaceColor: Color
    /// Day numbers and the title.
    public var textColor: Color
    /// Days of other months, AD numbers, weekday headers.
    public var mutedTextColor: Color
    /// Weekend days and holidays.
    public var weekendColor: Color
    /// Days that cannot be chosen.
    public var disabledColor: Color
    /// The background of days inside a range. Default: `primaryColor` at 18 %.
    public var rangeColor: Color
    /// The ring around today. Default: `primaryColor`.
    public var todayBorderColor: Color
    /// The outline of the calendar and the field.
    public var borderColor: Color
    /// The corner radius of the calendar, the field and the day highlight (at most half a cell).
    public var borderRadius: CGFloat
    /// The width of the outline (0 = none).
    public var borderWidth: CGFloat
    /// The height of a day cell and the minimum touch target, in points at the default text size
    /// (it grows with Dynamic Type). Default 44.
    public var cellSize: CGFloat
    /// A font family name (e.g. `"Mukta"` if the app bundles it); `nil` = the system font.
    public var fontFamily: String?
    /// The size of the day numbers at the default text size (grows with Dynamic Type). Default 16.
    public var fontSize: CGFloat
    /// Fonts used as they are instead of `fontFamily` / `fontSize` (`nil` = derived).
    public var titleFont: Font?
    public var dayFont: Font?
    public var weekdayFont: Font?
    public var smallFont: Font?
    public var buttonFont: Font?
    /// The shadow radius of the calendar (0 = flat). Default 0.
    public var elevation: CGFloat
    /// The shadow colour.
    public var shadowColor: Color

    /// A style; every colour left `nil` is derived from `accentColor` and the system colours.
    public init(accentColor: Color = Color.accentColor,
                primaryColor: Color? = nil,
                onPrimaryColor: Color? = nil,
                backgroundColor: Color? = nil,
                surfaceColor: Color? = nil,
                textColor: Color? = nil,
                mutedTextColor: Color? = nil,
                weekendColor: Color? = nil,
                disabledColor: Color? = nil,
                rangeColor: Color? = nil,
                todayBorderColor: Color? = nil,
                borderColor: Color? = nil,
                borderRadius: CGFloat = 12,
                borderWidth: CGFloat = 0,
                cellSize: CGFloat = 44,
                fontFamily: String? = nil,
                fontSize: CGFloat = 16,
                titleFont: Font? = nil,
                dayFont: Font? = nil,
                weekdayFont: Font? = nil,
                smallFont: Font? = nil,
                buttonFont: Font? = nil,
                elevation: CGFloat = 0,
                shadowColor: Color? = nil) {
        let primary = primaryColor ?? accentColor
        self.primaryColor = primary
        self.onPrimaryColor = onPrimaryColor ?? Color.white
        self.backgroundColor = backgroundColor ?? NepaliSystemColors.background
        self.surfaceColor = surfaceColor ?? NepaliSystemColors.surface
        self.textColor = textColor ?? NepaliSystemColors.text
        self.mutedTextColor = mutedTextColor ?? NepaliSystemColors.muted
        self.weekendColor = weekendColor ?? NepaliSystemColors.weekend
        self.disabledColor = disabledColor ?? NepaliSystemColors.disabled
        self.rangeColor = rangeColor ?? primary.opacity(0.18)
        self.todayBorderColor = todayBorderColor ?? primary
        self.borderColor = borderColor ?? NepaliSystemColors.border
        self.borderRadius = borderRadius
        self.borderWidth = borderWidth
        self.cellSize = cellSize
        self.fontFamily = fontFamily
        self.fontSize = fontSize
        self.titleFont = titleFont
        self.dayFont = dayFont
        self.weekdayFont = weekdayFont
        self.smallFont = smallFont
        self.buttonFont = buttonFont
        self.elevation = elevation
        self.shadowColor = shadowColor ?? Color.black.opacity(0.18)
    }

    /// The default: accent colour and system colours (light and dark mode).
    public static var automatic: NepaliDatePickerStyle {
        return NepaliDatePickerStyle()
    }

    /// A fixed light theme.
    public static func light(accentColor: Color = Color(red: 0.75, green: 0.11, blue: 0.16)) -> NepaliDatePickerStyle {
        return NepaliDatePickerStyle(
            accentColor: accentColor,
            backgroundColor: Color.white,
            surfaceColor: Color(red: 0.96, green: 0.96, blue: 0.97),
            textColor: Color(red: 0.11, green: 0.11, blue: 0.12),
            mutedTextColor: Color(red: 0.45, green: 0.45, blue: 0.48),
            weekendColor: Color(red: 0.80, green: 0.12, blue: 0.12),
            disabledColor: Color(red: 0.75, green: 0.75, blue: 0.77),
            borderColor: Color(red: 0.85, green: 0.85, blue: 0.87))
    }

    /// A fixed dark theme.
    public static func dark(accentColor: Color = Color(red: 0.98, green: 0.45, blue: 0.45)) -> NepaliDatePickerStyle {
        return NepaliDatePickerStyle(
            accentColor: accentColor,
            onPrimaryColor: Color(red: 0.10, green: 0.10, blue: 0.11),
            backgroundColor: Color(red: 0.11, green: 0.11, blue: 0.12),
            surfaceColor: Color(red: 0.17, green: 0.17, blue: 0.18),
            textColor: Color(red: 0.94, green: 0.94, blue: 0.95),
            mutedTextColor: Color(red: 0.60, green: 0.60, blue: 0.63),
            weekendColor: Color(red: 1.00, green: 0.42, blue: 0.42),
            disabledColor: Color(red: 0.36, green: 0.36, blue: 0.38),
            borderColor: Color(red: 0.26, green: 0.26, blue: 0.28),
            shadowColor: Color.black.opacity(0.5))
    }

    /// The colours of one day cell, as the calendar draws it.
    public func dayAppearance(for day: NepaliCalendarDay) -> NepaliDayAppearance {
        let decorationText = day.decoration?.textColor.map { $0.color }
        let dot = day.decoration?.dotColor.map { $0.color }
        if day.isSelected {
            return NepaliDayAppearance(foreground: onPrimaryColor, secondaryForeground: onPrimaryColor.opacity(0.8),
                                       background: primaryColor, border: nil, dot: dot.map { _ in onPrimaryColor },
                                       fontWeight: .semibold)
        }
        let foreground: Color
        if day.isDisabled {
            foreground = disabledColor
        } else if !day.isInDisplayedMonth {
            foreground = mutedTextColor
        } else if let custom = decorationText {
            foreground = custom
        } else if day.isHoliday {
            foreground = weekendColor
        } else {
            foreground = textColor
        }
        return NepaliDayAppearance(foreground: foreground,
                                   secondaryForeground: day.isDisabled ? disabledColor : mutedTextColor,
                                   background: day.isInRange ? rangeColor : Color.clear,
                                   border: day.isToday ? todayBorderColor : nil,
                                   dot: dot,
                                   fontWeight: day.isToday ? .semibold : .regular)
    }

    /// A font from `fontFamily` (or the system font), scaled by `scale` (Dynamic Type).
    func font(size: CGFloat, weight: Font.Weight, scale: CGFloat) -> Font {
        let scaled = size * scale
        if let family = fontFamily, !family.isEmpty {
            return Font.custom(family, fixedSize: scaled).weight(weight)
        }
        return Font.system(size: scaled, weight: weight)
    }
}

/// The colours of one day cell (from `NepaliDatePickerStyle.dayAppearance(for:)`).
@available(iOS 14.0, macOS 11.0, *)
public struct NepaliDayAppearance: Equatable {
    /// The day number.
    public var foreground: Color
    /// The AD number and the decoration label.
    public var secondaryForeground: Color
    /// The cell background (clear for an ordinary day).
    public var background: Color
    /// The ring (today), if any.
    public var border: Color?
    /// The decoration dot, if any.
    public var dot: Color?
    public var fontWeight: Font.Weight
}

@available(iOS 14.0, macOS 11.0, *)
extension NepaliDecorationColor {
    /// The colour as a SwiftUI `Color` (sRGB).
    public var color: Color {
        return Color(.sRGB, red: red, green: green, blue: blue, opacity: alpha)
    }
}

/// System colours that follow light and dark mode.
@available(iOS 14.0, macOS 11.0, *)
enum NepaliSystemColors {
    #if os(iOS)
    static var background: Color { return Color(UIColor.systemBackground) }
    static var surface: Color { return Color(UIColor.secondarySystemBackground) }
    static var text: Color { return Color(UIColor.label) }
    static var muted: Color { return Color(UIColor.secondaryLabel) }
    static var disabled: Color { return Color(UIColor.tertiaryLabel) }
    static var border: Color { return Color(UIColor.separator) }
    static var weekend: Color { return Color(UIColor.systemRed) }
    #else
    static var background: Color { return Color(NSColor.controlBackgroundColor) }
    static var surface: Color { return Color(NSColor.windowBackgroundColor) }
    static var text: Color { return Color(NSColor.labelColor) }
    static var muted: Color { return Color(NSColor.secondaryLabelColor) }
    static var disabled: Color { return Color(NSColor.tertiaryLabelColor) }
    static var border: Color { return Color(NSColor.separatorColor) }
    static var weekend: Color { return Color(NSColor.systemRed) }
    #endif
}

@available(iOS 14.0, macOS 11.0, *)
private struct NepaliDatePickerStyleKey: EnvironmentKey {
    static var defaultValue: NepaliDatePickerStyle { return NepaliDatePickerStyle() }
}

@available(iOS 14.0, macOS 11.0, *)
extension EnvironmentValues {
    /// The style of the Nepali date pickers in this view hierarchy.
    public var nepaliDatePickerStyle: NepaliDatePickerStyle {
        get { return self[NepaliDatePickerStyleKey.self] }
        set { self[NepaliDatePickerStyleKey.self] = newValue }
    }
}

@available(iOS 14.0, macOS 11.0, *)
extension View {
    /// Sets the style of every Nepali date picker inside this view.
    public func nepaliDatePickerStyle(_ style: NepaliDatePickerStyle) -> some View {
        return environment(\.nepaliDatePickerStyle, style)
    }
}
#endif
